using Bunit;
using FacetDesigner.Components.Pages;
using FacetDesigner.Features.Attributes;
using FacetDesigner.Features.Hierarchy;
using FacetDesigner.Features.Shapes;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class OrderScreenTests : UiTest
{
    private string Rows(string cell) =>
        string.Join(",", Screen.FindAll($"#page td.{cell} button").Select(b => b.TextContent.Trim()));

    /// <summary>Drags the second row of a list onto the first.</summary>
    private void DragSecondOntoFirst(string cell)
    {
        Screen.FindAll($"#page td.{cell}")[1].Closest("tr")!.DragStart();
        Screen.FindAll($"#page td.{cell}")[0].Closest("tr")!.Drop();
    }

    private async Task<Facet> GivenOne()
    {
        var facet = Facet("Zed");
        var zulu = Group("Zulu");
        var other = Facet("Other");
        facet = facet with
        {
            Groups = [zulu, Group("Alpha")],
            Attributes = [other.Uses("Year") with { GroupId = zulu.Id }, other.Uses("Area") with { GroupId = zulu.Id }],
            Levels =
            [
                new(Guid.CreateVersion7(), 1, "Top", En("Top"), Texts.Empty, null, null),
                new(Guid.CreateVersion7(), 1, "Low", En("Low"), Texts.Empty, null, null),
            ],
            Shapes =
            [
                new(Guid.CreateVersion7(), 1, "Start", En("Start"), ShapeType.Task, null, null, null),
                new(Guid.CreateVersion7(), 1, "End", En("End"), ShapeType.Task, null, null, null),
            ],
        };
        await Given(facet, other);
        return facet;
    }

    [Fact]
    public async Task Facets_show_in_their_order_and_can_be_dragged()
    {
        await GivenOne();
        Open<Home>();
        string FacetRows() => string.Join(",",
            Screen.FindAll("#page .facet-grid td:first-child button").Select(b => b.TextContent.Trim()));
        Assert.Equal("Zed,Other", FacetRows());

        Screen.FindAll("#page .facet-grid tbody tr")[1].DragStart();
        Screen.FindAll("#page .facet-grid tbody tr")[0].Drop();

        Eventually(() => Assert.Equal("Other,Zed", FacetRows()));
    }

    [Fact]
    public async Task Groups_and_attributes_can_be_dragged()
    {
        var facet = await GivenOne();
        Open<AttributesTab>(p => p.Add(t => t.FacetId, facet.Id));
        Assert.Equal("Zulu,Alpha", Rows("group-name"));
        Assert.Equal("Year,Area", Rows("item-name"));

        DragSecondOntoFirst("item-name");
        Eventually(() => Assert.Equal("Area,Year", Rows("item-name")));

        DragSecondOntoFirst("group-name");
        Eventually(() => Assert.Equal("Alpha,Zulu", Rows("group-name")));
    }

    [Fact]
    public async Task Levels_can_be_dragged()
    {
        var facet = await GivenOne();
        Open<HierarchyTab>(p => p.Add(t => t.FacetId, facet.Id));

        DragSecondOntoFirst("item-name");

        Eventually(() => Assert.Equal("Low,Top", Rows("item-name")));
    }

    [Fact]
    public async Task Shapes_show_in_their_order_and_can_be_dragged()
    {
        var facet = await GivenOne();
        Open<ShapesTab>(p => p.Add(t => t.FacetId, facet.Id));
        Assert.Equal("Start,End", Rows("item-name"));

        DragSecondOntoFirst("item-name");

        Eventually(() => Assert.Equal("End,Start", Rows("item-name")));
    }
}
