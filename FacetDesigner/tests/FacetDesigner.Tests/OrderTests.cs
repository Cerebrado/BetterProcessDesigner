using System.Text.Json.Nodes;
using FacetDesigner.Features.Attributes;
using FacetDesigner.Features.Facets;
using FacetDesigner.Features.Ordering;
using FacetDesigner.Features.Versions;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public sealed class OrderTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private static string Names(IEnumerable<IItem> items) => string.Join(",", items.Select(i => i.SysName));

    /// <summary>"SysName=Order" for each item of a JSON array.</summary>
    private static string Orders(JsonNode array) =>
        string.Join(",", array.AsArray().Select(i => $"{(string)i!["SysName"]!}={(int)i["Order"]!}"));

    private static Facet Full()
    {
        var facet = Facet("Alpha");
        var first = Group("First");
        var second = Group("Second");
        var uses = Facet("Other").Uses("A");
        return facet with
        {
            Groups = [first, second],
            Attributes =
            [
                uses with { GroupId = first.Id },
                uses with { Id = Guid.CreateVersion7(), SysName = "B", GroupId = second.Id },
                uses with { Id = Guid.CreateVersion7(), SysName = "C", GroupId = first.Id },
            ],
            HasHierarchy = true,
            HasDiagram = true,
            Levels = [Level("Top"), Level("Low")],
            Shapes = [Shape("Start"), Shape("End")],
        };
    }

    private static HierarchyLevel Level(string name) =>
        new(Guid.CreateVersion7(), 1, name, En(name), Texts.Empty, null, null);

    private static Shape Shape(string name) =>
        new(Guid.CreateVersion7(), 1, name, En(name), ShapeType.Task, null, null, null);

    [Fact]
    public void Every_object_is_written_with_its_position_within_its_parent()
    {
        var file = JsonNode.Parse(DesignExporter.Export(Design.Empty().With(Full(), Facet("Beta")), "v"))!;

        var facet = file["Facets"]![0]!;
        Assert.Equal("Alpha=1,Beta=2", Orders(file["Facets"]!));
        Assert.Equal("First=1,Second=2", Orders(facet["AttributeGroups"]!));
        Assert.Equal("A=1,C=2", Orders(facet["AttributeGroups"]![0]!["Attributes"]!));
        Assert.Equal("B=1", Orders(facet["AttributeGroups"]![1]!["Attributes"]!));
        Assert.Equal("Top=1,Low=2", Orders(facet["Hierarchies"]!));
        Assert.Equal("Start=1,End=2", Orders(facet["Shapes"]!));
    }

    [Fact]
    public void Deleting_renumbers_the_ones_below()
    {
        var design = Design.Empty().With(Facet("A"), Facet("B"), Facet("C"));

        var deleted = FacetHandlers.Apply(design, new DeleteFacet(design.Facets[0].Id, 1)).Value!;

        Assert.Equal("B=1,C=2", Orders(JsonNode.Parse(DesignExporter.Export(deleted, "v"))!["Facets"]!));
    }

    [Fact]
    public void A_file_is_read_in_the_order_of_its_Order_fields()
    {
        var file = JsonNode.Parse(DesignExporter.Export(Design.Empty().With(Full(), Facet("Beta")), "v"))!;
        var facet = file["Facets"]![0]!;
        foreach (var list in new[]
        {
            file["Facets"]!, facet["AttributeGroups"]!, facet["AttributeGroups"]![0]!["Attributes"]!,
            facet["Hierarchies"]!, facet["Shapes"]!,
        })
        {
            list[0]!["Order"] = 2;
            list[1]!["Order"] = 1;
        }
        File.WriteAllText(_folder.File("InitialDesign.json"), file.ToJsonString());

        var design = new DesignStore(_folder.Path).Current;

        Assert.Equal("Beta,Alpha", Names(design.Facets));
        var read = design.Facets[1];
        Assert.Equal("Second,First", Names(read.Groups));
        Assert.Equal("C,A", Names(read.Attributes.Where(a => a.GroupId == read.Groups[1].Id)));
        Assert.Equal("Low,Top", Names(read.Levels));
        Assert.Equal("End,Start", Names(read.Shapes));
    }

    [Theory]
    [InlineData(0, 2, "B,C,A")]
    [InlineData(2, 0, "C,A,B")]
    public void A_dropped_Facet_takes_the_place_of_the_one_it_is_dropped_on(int from, int to, string expected)
    {
        var design = Design.Empty().With(Facet("A"), Facet("B"), Facet("C") with { System = true });

        var moved = OrderHandlers.Apply(design, new MoveFacet(design.Facets[from].Id, design.Facets[to].Id)).Value!;

        Assert.Equal(expected, Names(moved.Facets));
    }

    [Fact]
    public void Items_of_a_Facet_can_be_moved()
    {
        var f = Full();
        var design = Design.Empty().With(f);

        design = OrderHandlers.Apply(design, new MoveGroup(f.Id, f.Groups[1].Id, f.Groups[0].Id)).Value!;
        design = OrderHandlers.Apply(design, new MoveAttribute(f.Id, f.Attributes[2].Id, f.Attributes[0].Id)).Value!;
        design = OrderHandlers.Apply(design, new MoveLevel(f.Id, f.Levels[1].Id, f.Levels[0].Id)).Value!;
        design = OrderHandlers.Apply(design, new MoveShape(f.Id, f.Shapes[1].Id, f.Shapes[0].Id)).Value!;

        var moved = design.Facets[0];
        Assert.Equal("Second,First", Names(moved.Groups));
        Assert.Equal("C,A", Names(moved.Attributes.Where(a => a.GroupId == f.Groups[0].Id)));
        Assert.Equal("Low,Top", Names(moved.Levels));
        Assert.Equal("End,Start", Names(moved.Shapes));
    }

    [Fact]
    public void Moving_is_refused_for_a_deleted_item_or_another_group()
    {
        var f = Full();
        var design = Design.Empty().With(f);

        Assert.Equal(Rules.Gone, OrderHandlers.Apply(design, new MoveFacet(Guid.NewGuid(), f.Id)).Error);
        Assert.Equal(Rules.Gone, OrderHandlers.Apply(design, new MoveShape(f.Id, f.Shapes[0].Id, Guid.NewGuid())).Error);
        Assert.Equal("Attributes can only be reordered within their group.",
            OrderHandlers.Apply(design, new MoveAttribute(f.Id, f.Attributes[0].Id, f.Attributes[1].Id)).Error);
    }

    [Fact]
    public void An_attribute_that_changes_group_goes_to_the_end_of_it()
    {
        var other = Facet("Other");
        var f = Full();
        var a = f.Attributes[0];
        var design = Design.Empty().With(f, other);

        var saved = AttributeHandlers.Apply(design, new SaveAttribute(f.Id, a.Id, 1, "Second", a.Name, a.Description,
            DataType.SingleLineText, null, false, false, false)).Value!;

        Assert.Equal("B,A", Names(saved.Facets[0].Attributes.Where(x => x.GroupId == f.Groups[1].Id)));
    }
}
