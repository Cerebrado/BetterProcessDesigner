using Bunit;
using FacetDesigner.Features.Hierarchy;
using MudBlazor;
using MudBlazor.Extensions;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class HierarchyTabTests : UiTest
{
    private async Task OpenTab()
    {
        HierarchyLevel Level(string name, string? icon, string? color) =>
            new(Guid.CreateVersion7(), 1, name, En(name), En("About " + name), icon, color);
        var facet = Facet("Processes") with
        {
            HasHierarchy = true,
            Levels = [Level("Zone", "Person", "#1976D2"), Level("Area", null, null)],
        };
        await Given(facet);
        Open<HierarchyTab>(p => p.Add(t => t.FacetId, facet.Id));
    }

    [Fact]
    public async Task Levels_are_listed_in_order_with_their_number()
    {
        await OpenTab();

        Assert.Equal(["1", "2"], Screen.FindAll("#page td.item-level").Select(c => c.TextContent.Trim()));
        Assert.Equal(["Zone", "Area"], Screen.FindAll("#page td.item-name").Select(c => c.TextContent.Split('(')[0].Trim()));
    }

    [Fact]
    public async Task Grid_shows_the_icon_in_its_color()
    {
        await OpenTab();

        var cells = Screen.FindAll("#page td.item-icon");
        Assert.Contains("#1976D2", cells[0].InnerHtml);
        Assert.Empty(cells[1].QuerySelectorAll("svg"));
    }

    [Fact]
    public async Task Level_can_be_moved_in_the_edit_popup_only()
    {
        await OpenTab();
        Click("New level");
        _ = Dialog;
        Assert.Empty(Screen.FindComponents<MudSelect<int>>());
        ClickInDialog("Cancel");
        DialogCloses();

        Click("Edit Area");
        _ = Dialog;
        var select = Screen.FindComponents<MudSelect<int>>().Single();
        Assert.Equal(2, select.Instance.GetState(x => x.Value));
        await Screen.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(1));
        ClickInDialog("Save");

        Eventually(() => Assert.Equal(["Area", "Zone"], Screen.FindAll("#page td.item-name").Select(c => c.TextContent.Split('(')[0].Trim())));
    }

    [Fact]
    public async Task Level_can_be_translated_from_the_grid()
    {
        await OpenTab();
        await Store.ApplyAsync(d => Ok(d with { Languages = ["en", "es"] }));
        Eventually(() => Assert.Contains("(1/2)", Page));

        ClickTranslations("SysName", "Zone");
        Translation("SysName", "Spanish")!.Change("Zona");
        ClickInDialog("Save");

        DialogCloses();
        var level = Store.Current.Facets[0].Levels[0];
        Assert.Equal(En("Zone").Add("es", "Zona"), level.Name);
        Assert.Equal(En("About Zone"), level.Description);
        Assert.Equal(("Person", "#1976D2"), (level.Icon, level.Color));
    }
}
