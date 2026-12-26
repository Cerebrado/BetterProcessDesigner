using System.Collections.Immutable;
using FacetDesigner.Features.Attributes;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class AttributeHandlerTests
{
    private readonly Facet _processes = Facet("Processes");
    private readonly Facet _applications = Facet("Applications");
    private readonly Design _design;

    public AttributeHandlerTests() => _design = Design.Empty().With(_processes, _applications);

    private SaveAttribute New(string name, DataType type = DataType.SingleLineText, AttributeSource? source = null) =>
        new(_processes.Id, Guid.CreateVersion7(), null, "General", En(name), En("About " + name), type, source, false, false, false);

    private static SaveAttribute Edit(Facet facet, FacetAttribute a) =>
        new(facet.Id, a.Id, a.Revision, "General", a.Name, a.Description, a.DataType, a.Source, a.MultiCulture, a.Readonly, a.Searchable);

    private static AttributeSource Values(params SourceValue[] values) => new(null, [.. values]);

    private static SourceValue V(string value, params SourceValue[] children) => new(value, [.. children]);

    private static Design Must(Result<Design> result)
    {
        Assert.Null(result.Error);
        return result.Value!;
    }

    [Fact]
    public void Create_adds_an_attribute()
    {
        var request = New(" Purpose ") with { MultiCulture = true, Readonly = true, Searchable = true };

        var facet = Must(AttributeHandlers.Apply(_design, request)).Facets[0];

        var attribute = Assert.Single(facet.Attributes);
        Assert.Equal((request.Id, 1, "Purpose", true, true, true), (attribute.Id, attribute.Revision,
            attribute.Name["en"], attribute.MultiCulture, attribute.Readonly, attribute.Searchable));
        Assert.Equal(_processes.Revision, facet.Revision);
    }

    [Fact]
    public void Name_and_description_are_required()
    {
        Assert.Equal("Enter the name in English.",
            AttributeHandlers.Apply(_design, New("A") with { Name = Texts.Empty }).Error);
        Assert.Equal("Enter the description in English.",
            AttributeHandlers.Apply(_design, New("A") with { Description = Texts.Empty }).Error);
    }

    [Fact]
    public void Duplicate_name_in_the_same_facet_is_refused()
    {
        var design = Must(AttributeHandlers.Apply(_design, New("Purpose")));

        Assert.Equal("This Facet already has an attribute with this name.", AttributeHandlers.Apply(design, New("purpose")).Error);
    }

    [Fact]
    public void Same_name_in_another_facet_is_allowed()
    {
        var design = Must(AttributeHandlers.Apply(_design, New("Purpose")));

        Must(AttributeHandlers.Apply(design, New("Purpose") with { FacetId = _applications.Id }));
    }

    [Theory]
    [InlineData(DataType.SingleSelectionValue, "Add at least one value.")]
    [InlineData(DataType.MultiSelectionValues, "Add at least one value.")]
    [InlineData(DataType.CascadingValues, "Add at least one value.")]
    [InlineData(DataType.SingleSelectionEntity, "Choose a Facet.")]
    [InlineData(DataType.MultiSelectionEntity, "Choose a Facet.")]
    public void Selection_without_source_is_refused(DataType type, string error)
    {
        Assert.Equal(error, AttributeHandlers.Apply(_design, New("A", type)).Error);
        Assert.Equal(error, AttributeHandlers.Apply(_design, New("A", type, Values(V(" ")))).Error);
        Assert.Equal(error, AttributeHandlers.Apply(_design, New("A", type, new(Guid.CreateVersion7(), null))).Error);
    }

    [Fact]
    public void Duplicate_values_are_refused_within_a_branch_only()
    {
        var allowed = Values(V("Europe", V("Other")), V("Asia", V("Other")));
        var refused = Values(V("Europe", V("Other"), V(" other ")));

        Must(AttributeHandlers.Apply(_design, New("Region", DataType.CascadingValues, allowed)));
        Assert.Equal("The value other is in the list twice.",
            AttributeHandlers.Apply(_design, New("Region", DataType.CascadingValues, refused)).Error);
    }

    [Fact]
    public void Blank_values_are_dropped_unless_they_have_children()
    {
        var design = Must(AttributeHandlers.Apply(_design,
            New("Priority", DataType.SingleSelectionValue, Values(V(" Low "), V("")))));
        Assert.Equal("Low", Assert.Single(design.Facets[0].Attributes[0].Source!.Values!).Value);

        Assert.Equal("Enter a value for every branch.", AttributeHandlers.Apply(_design,
            New("Region", DataType.CascadingValues, Values(V("", V("Spain"))))).Error);
    }

    [Fact]
    public void Changing_type_clears_source_and_multiculture()
    {
        var design = Must(AttributeHandlers.Apply(_design, New("Priority", DataType.SingleSelectionValue, Values(V("Low")))));
        var before = design.Facets[0].Attributes[0];

        var after = Must(AttributeHandlers.Apply(design,
            Edit(_processes, before) with { DataType = DataType.Integer, MultiCulture = true })).Facets[0].Attributes[0];

        Assert.Equal((before.Id, 2, null, false), (after.Id, after.Revision, after.Source, after.MultiCulture));
    }

    [Fact]
    public void Facet_source_can_be_the_facet_itself()
    {
        var design = Must(AttributeHandlers.Apply(_design,
            New("Parent", DataType.SingleSelectionEntity, new(_processes.Id, ImmutableList<SourceValue>.Empty))));

        Assert.Equal(new AttributeSource(_processes.Id, null), design.Facets[0].Attributes[0].Source);
    }

    [Fact]
    public void Delete_removes_only_that_attribute()
    {
        var design = Must(AttributeHandlers.Apply(Must(AttributeHandlers.Apply(_design, New("A"))), New("B")));
        var first = design.Facets[0].Attributes[0];

        var after = Must(AttributeHandlers.Apply(design, new DeleteAttribute(_processes.Id, first.Id, 1)));

        Assert.Equal("B", Assert.Single(after.Facets[0].Attributes).Name["en"]);
    }

    [Fact]
    public void Old_revision_and_deleted_items_are_refused()
    {
        var design = Must(AttributeHandlers.Apply(_design, New("A")));
        var attribute = design.Facets[0].Attributes[0];
        var changed = Must(AttributeHandlers.Apply(design, Edit(_processes, attribute)));

        Assert.StartsWith("Someone else changed this.", AttributeHandlers.Apply(changed, Edit(_processes, attribute)).Error);
        Assert.StartsWith("Someone else changed this.",
            AttributeHandlers.Apply(changed, new DeleteAttribute(_processes.Id, attribute.Id, 1)).Error);
        Assert.StartsWith("This no longer exists.", AttributeHandlers.Apply(_design, Edit(_processes, attribute)).Error);
        Assert.StartsWith("This no longer exists.", AttributeHandlers.Apply(_design.With(_applications), New("B")).Error);
    }

    [Fact]
    public void New_group_name_creates_the_group_in_that_facet()
    {
        var design = Must(AttributeHandlers.Apply(_design, New("A") with { GroupName = " General " }));

        var group = Assert.Single(design.Facets[0].Groups);
        Assert.Equal("General", group.Name["en"]);
        Assert.Empty(design.Facets[1].Groups);
        Assert.Equal(group.Id, design.Facets[0].Attributes[0].GroupId);
    }

    [Fact]
    public void Existing_group_of_the_facet_is_reused_ignoring_case()
    {
        var design = Must(AttributeHandlers.Apply(_design, New("A") with { GroupName = "General" }));

        design = Must(AttributeHandlers.Apply(design, New("B") with { GroupName = "general" }));
        design = Must(AttributeHandlers.Apply(design, New("C") with { GroupName = "General", FacetId = _applications.Id }));

        var group = Assert.Single(design.Facets[0].Groups);
        Assert.All(design.Facets[0].Attributes, a => Assert.Equal(group.Id, a.GroupId));
        Assert.NotEqual(group.Id, Assert.Single(design.Facets[1].Groups).Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Group_is_required(string? group) =>
        Assert.Equal("Choose or type a group.", AttributeHandlers.Apply(_design, New("A") with { GroupName = group }).Error);

    [Fact]
    public void Every_data_type_has_its_own_readable_label()
    {
        var labels = Enum.GetValues<DataType>().Select(DataTypes.Label).ToList();

        Assert.Equal(labels.Count, labels.Distinct().Count());
        Assert.Equal(("Single line text", "Whole number", "HTML"),
            (DataTypes.Label(DataType.SingleLineText), DataTypes.Label(DataType.Integer), DataTypes.Label(DataType.Html)));
    }

    [Theory]
    [InlineData(DataType.SingleLineText, true)]
    [InlineData(DataType.MultiLineText, true)]
    [InlineData(DataType.Html, true)]
    [InlineData(DataType.Email, false)]
    [InlineData(DataType.Link, false)]
    [InlineData(DataType.Password, false)]
    public void Only_text_types_can_be_multiculture(DataType type, bool allowed) =>
        Assert.Equal(allowed, Must(AttributeHandlers.Apply(_design,
            New("A", type) with { MultiCulture = true })).Facets[0].Attributes[0].MultiCulture);
}
