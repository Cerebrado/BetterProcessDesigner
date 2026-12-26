using FacetDesigner.Features.AttributeGroups;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class GroupHandlerTests
{
    private readonly AttributeGroup _general = Group("General");
    private readonly AttributeGroup _unused = Group("Unused");
    private readonly Facet _facet;
    private readonly Facet _other;
    private readonly Design _design;

    public GroupHandlerTests()
    {
        var facet = Facet("Processes");
        _facet = facet with { Groups = [_general, _unused], Attributes = [facet.Uses("Parent") with { GroupId = _general.Id }] };
        _other = Facet("Applications") with { Groups = [Group("General")] };
        _design = Design.Empty().With(_facet, _other);
    }

    private Facet Changed(Result<Design> result)
    {
        Assert.Null(result.Error);
        return result.Value!.Facets[0];
    }

    [Fact]
    public void Add_puts_the_group_in_that_facet_only()
    {
        var id = Guid.CreateVersion7();

        var result = GroupHandlers.Apply(_design, new AddGroup(_facet.Id, id, En(" Costs "), " Costs "));

        var added = Changed(result).Groups[2];
        Assert.Equal((id, 1, "Costs"), (added.Id, added.Revision, added.Name["en"]));
        Assert.Single(result.Value!.Facets[1].Groups);
    }

    [Theory]
    [InlineData("general", "This Facet already has a group with this SysName.")]
    [InlineData(" ", "Enter a SysName.")]
    public void Name_is_required_and_unique_within_the_facet(string name, string error) =>
        Assert.Equal(error, GroupHandlers.Apply(_design, new AddGroup(_facet.Id, Guid.CreateVersion7(), En(name), name)).Error);

    [Fact]
    public void Rename_leaves_the_other_facet_alone()
    {
        var result = GroupHandlers.Apply(_design,
            new RenameGroup(_facet.Id, _general.Id, 1, En("Basics").Add("es", "Basicos")));

        var renamed = Changed(result).Groups[0];
        Assert.Equal((2, "Basics"), (renamed.Revision, renamed.Name["en"]));
        Assert.False(renamed.Name.ContainsKey("es")); // Spanish isn't in the design's languages
        Assert.Equal("General", result.Value!.Facets[1].Groups[0].Name["en"]);
    }

    [Fact]
    public void Delete_takes_the_group_and_its_attributes()
    {
        var facet = Changed(GroupHandlers.Apply(_design, new DeleteGroup(_facet.Id, _general.Id, 1)));

        Assert.Equal([_unused], facet.Groups);
        Assert.Empty(facet.Attributes);
    }

    [Fact]
    public void Group_with_a_system_attribute_cannot_be_deleted()
    {
        var design = Design.Empty().With(_facet with { Attributes = [_facet.Attributes[0] with { System = true }] });

        Assert.Equal("General can't be deleted, because it holds Parent, which comes with the Designer.",
            GroupHandlers.Apply(design, new DeleteGroup(_facet.Id, _general.Id, 1)).Error);
    }

    [Fact]
    public void Old_revision_and_deleted_items_are_refused()
    {
        Assert.StartsWith("Someone else changed this.",
            GroupHandlers.Apply(_design, new RenameGroup(_facet.Id, _general.Id, 9, En("X"))).Error);
        Assert.StartsWith("Someone else changed this.",
            GroupHandlers.Apply(_design, new DeleteGroup(_facet.Id, _unused.Id, 9)).Error);
        Assert.StartsWith("This no longer exists.",
            GroupHandlers.Apply(_design, new DeleteGroup(_other.Id, _unused.Id, 1)).Error);
        Assert.StartsWith("This no longer exists.",
            GroupHandlers.Apply(_design, new AddGroup(Guid.CreateVersion7(), Guid.CreateVersion7(), En("X"), "X")).Error);
    }
}
