using Bunit;
using FacetDesigner.Components.Pages;
using FacetDesigner.Features.Languages;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class GridTests : UiTest
{
    private static Facet Full(string name) => Facet(name) with
    {
        HasHierarchy = true,
        HasDiagram = true,
        Levels = [Level("Area"), Level("Team")],
        Shapes = [Shape("Begin"), Shape("Stop")],
    };

    private static HierarchyLevel Level(string name) =>
        new(Guid.CreateVersion7(), 1, name, En(name), Texts.Empty, null, null);

    private static Shape Shape(string name) =>
        new(Guid.CreateVersion7(), 1, name, En(name), ShapeType.Start, null, null, null);

    private AngleSharp.Dom.IElement Row(string text) =>
        Screen.FindAll("#page tbody tr").First(r => r.QuerySelector("td")!.ParentElement!.TextContent.Contains(text));

    private bool IsSelected(string text) => Row(text).GetAttribute("aria-selected") == "true";

    [Fact]
    public async Task Clicking_any_cell_of_a_facet_row_selects_it()
    {
        await Given(Facet("Alpha"), Facet("Beta"));
        Open<Home>();

        Row("Beta").QuerySelectorAll("td")[3].Click();

        Eventually(() => Assert.True(IsSelected("Beta")));
        Assert.Empty(Screen.FindAll(".mud-dialog"));
    }

    [Theory]
    [InlineData("Edit Beta")]
    [InlineData("Delete Beta")]
    public async Task Using_a_button_in_a_row_selects_it(string button)
    {
        await Given(Facet("Alpha"), Facet("Beta"));
        Open<Home>();

        Click(button);
        ClickInDialog("Cancel");

        DialogCloses();
        Eventually(() => Assert.True(IsSelected("Beta")));
    }

    [Fact]
    public async Task Using_a_switch_in_a_row_selects_it()
    {
        await Given(Facet("Alpha"), Facet("Beta"));
        Open<Home>();

        Switch("Diagram of Beta").Click();

        Eventually(() => Assert.True(IsSelected("Beta")));
    }

    [Fact]
    public async Task Clicking_a_SysName_selects_the_row_and_opens_its_translations()
    {
        await Given(Facet("Alpha"), Facet("Beta"));
        Open<Home>();

        Click("Beta");

        Assert.Single(Dialog.QuerySelectorAll("fieldset.translations"));
        Eventually(() => Assert.True(IsSelected("Beta")));
    }

    [Fact]
    public async Task The_count_is_text_and_not_a_link()
    {
        await Given(Facet("Alpha"));
        Open<Home>();

        var count = Screen.Find("#page .translations-count");

        Assert.Equal("(1/1)", count.TextContent.Trim());
        Assert.Equal("SPAN", count.TagName);
    }

    [Theory]
    [InlineData("Hierarchy", "Team")]
    [InlineData("Shapes", "Stop")]
    public async Task Level_and_shape_rows_can_be_selected(string tab, string row)
    {
        await Given(Full("Alpha"));
        Open<Home>();
        Screen.FindAll("#page .mud-tab").Single(t => t.TextContent.Trim() == tab).Click();

        Row(row).QuerySelectorAll("td")[0].Click();

        Eventually(() => Assert.True(IsSelected(row)));
        Assert.Single(Screen.FindAll("#page .mud-tabs tbody tr[aria-selected=true]"));
    }

    [Fact]
    public async Task Attribute_rows_can_be_selected()
    {
        var other = Facet("Other");
        await Given(Facet("Alpha").Holding(other.Uses("First"), other.Uses("Second")), other);
        Open<Home>();

        Row("Second").QuerySelectorAll("td")[2].Click();

        Eventually(() => Assert.True(IsSelected("Second")));
        Assert.False(IsSelected("First"));
    }

    [Fact]
    public async Task An_empty_description_shows_a_dash_that_opens_its_translations()
    {
        var other = Facet("Other");
        await Given(Facet("Alpha").Holding(other.Uses("First") with { Description = Texts.Empty }), other);
        Open<Home>();

        Click("—");

        Assert.Equal("Description", Dialog.QuerySelector("fieldset.translations legend")!.TextContent.Trim());
    }

    [Fact]
    public async Task Every_language_can_be_removed_and_popups_then_say_to_add_one()
    {
        await Given(Facet("Alpha"));
        Open<Settings>();

        Click("Remove English");
        ClickInDialog("Remove");
        Eventually(() => Assert.Empty(Store.Current.Languages));

        Open<Home>();
        Assert.Equal("(0/0)", Screen.Find("#page .translations-count").TextContent.Trim());
        Click("Alpha");
        Assert.Contains("Add a language in Settings", Dialog.TextContent);
    }
}
