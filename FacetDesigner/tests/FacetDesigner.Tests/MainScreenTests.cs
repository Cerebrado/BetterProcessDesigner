using MudBlazor;
using Bunit;
using FacetDesigner.Components.Pages;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class MainScreenTests : UiTest
{
    [Fact]
    public void Empty_design_says_to_create_a_facet()
    {
        Open<Home>();

        Assert.Contains("Create a Facet to get started.", Page);
        Assert.Empty(Tabs);
    }

    [Fact]
    public async Task First_facet_by_name_is_selected_on_open()
    {
        await Given(Facet("Processes"), Facet("applications"));

        Open<Home>();

        Assert.Equal("applications", Selected);
    }

    [Fact]
    public async Task New_facet_appears_in_the_grid_and_is_selected()
    {
        await Given(Facet("Applications"));
        Open<Home>();

        Click("New Facet");
        Field("SysName").Change("Processes");
        ClickInDialog("Save");

        DialogCloses();
        Eventually(() => Assert.Equal("Processes", Selected));
        Assert.Equal(2, Store.Current.Facets.Count);
    }

    [Fact]
    public async Task Duplicate_name_keeps_the_popup_open_with_the_error()
    {
        await Given(Facet("Processes"));
        Open<Home>();

        Click("New Facet");
        Field("SysName").Change("processes");
        ClickInDialog("Save");

        Eventually(() => Assert.Contains("A Facet with this SysName already exists.", Dialog.TextContent));
        Assert.Single(Store.Current.Facets);
    }

    [Fact]
    public async Task Only_attributes_tab_when_switches_are_off()
    {
        await Given(Facet("Processes"));

        Open<Home>();

        Assert.Equal(["Attributes"], Tabs);
    }

    [Fact]
    public async Task Turning_diagram_on_shows_the_shapes_tab()
    {
        await Given(Facet("Processes"));
        Open<Home>();

        Switch("Diagram of Processes").Change(true);

        Eventually(() => Assert.Equal(["Attributes", "Shapes"], Tabs));
    }

    [Fact]
    public async Task Selecting_a_facet_without_diagram_leaves_the_shapes_tab()
    {
        await Given(Facet("A") with { HasDiagram = true, HasHierarchy = true }, Facet("B"));
        Open<Home>();
        Assert.Equal(["Attributes", "Hierarchy", "Shapes"], Tabs);
        Screen.FindAll("#page .mud-tab")[2].Click();
        Eventually(() => Assert.Equal("Shapes", ActiveTab));

        SelectRow("B");

        Eventually(() => Assert.Equal(["Attributes"], Tabs));
        Assert.Equal("Attributes", ActiveTab);
    }

    [Fact]
    public async Task Cancelling_a_delete_changes_nothing()
    {
        await Given(Facet("Processes"));
        Open<Home>();

        Click("Delete Processes");
        Assert.Contains("Delete Processes? This can't be undone.", Dialog.TextContent);
        ClickInDialog("Cancel");

        DialogCloses();
        Assert.Single(Store.Current.Facets);
    }

    [Fact]
    public async Task Deleting_the_selected_facet_selects_the_first_remaining()
    {
        await Given(Facet("A"), Facet("B"), Facet("C"));
        Open<Home>();
        SelectRow("C");

        Click("Delete C");
        ClickInDialog("Delete");

        Eventually(() => Assert.Equal("A", Selected));
        Assert.Equal(2, Store.Current.Facets.Count);
    }

    [Fact]
    public async Task Refused_delete_says_why()
    {
        var applications = Facet("Applications");
        await Given(applications, Facet("Processes") with { Attributes = [applications.Uses("Systems")] });
        Open<Home>();

        Click("Delete Applications");
        ClickInDialog("Delete");

        Eventually(() => Assert.Contains("it is used by Processes.Systems", Screen.Markup));
        Assert.Equal(2, Store.Current.Facets.Count);
    }

    [Fact]
    public async Task Selected_facet_deleted_elsewhere_selects_the_first_remaining()
    {
        await Given(Facet("A"), Facet("B"));
        Open<Home>();
        SelectRow("B");

        await Store.ApplyAsync(d => Ok(d with { Facets = d.Facets.RemoveAt(1) }));

        Eventually(() => Assert.Equal("A", Selected));
    }

    [Fact]
    public void Popup_shows_no_error_before_saving()
    {
        Open<Home>();

        Click("New Facet");
        Field("SysName").Blur();

        Assert.Empty(Dialog.QuerySelectorAll(".mud-input-error"));
        ClickInDialog("Save");
        Eventually(() => Assert.Contains("Enter a SysName.", Dialog.TextContent));
    }

    [Fact]
    public async Task Facet_popups_have_only_the_SysName_and_its_translations()
    {
        await Given(Facet("Processes"));
        Open<Home>();

        foreach (var button in new[] { "New Facet", "Edit Processes" })
        {
            Click(button);
            Assert.Single(Dialog.QuerySelectorAll("fieldset.translations"));
            Assert.Empty(Dialog.QuerySelectorAll("input[type=checkbox]"));
            ClickInDialog("Cancel");
            DialogCloses();
        }
    }

    [Fact]
    public async Task Refused_switch_goes_back()
    {
        await Given(Facet("Processes") with { System = true });
        Open<Home>();
        var toggle = Screen.FindComponents<MudSwitch<bool>>()
            .Single(c => c.Markup.Contains("Versionable of Processes")).Instance;

        // A System Facet's switches are disabled, so the request is made directly.
        var change = Screen.InvokeAsync(() => toggle.ValueChanged.InvokeAsync(true));
        Eventually(() => Assert.Contains("can't be changed", Dialog.TextContent));
        ClickInDialog("OK");
        await change;

        DialogCloses();
        Eventually(() => Assert.False(Switch("Versionable of Processes").HasAttribute("checked")));
        Assert.False(Store.Current.Facets[0].Versionable);
    }

    [Fact]
    public async Task Switches_that_are_on_are_green()
    {
        await Given(Facet("Processes") with { Versionable = true });
        Open<Home>();

        Assert.Contains("mud-success-text", Switch("Versionable of Processes").Closest(".mud-switch-base")!.ClassName);
    }

    [Fact]
    public async Task System_facet_has_no_actions_and_can_be_translated()
    {
        await Given(Facet("Processes") with { System = true }, Facet("Mine"));
        Open<Home>();

        Assert.True(Switch("Versionable of Processes").HasAttribute("disabled"));
        Assert.False(Switch("Versionable of Mine").HasAttribute("disabled"));
        Assert.Empty(Actions("Processes").Children);
        Assert.NotEmpty(Actions("Mine").Children);

        ClickTranslations("SysName", "Processes");
        Assert.False(Translation("SysName", "English")!.HasAttribute("readonly"));

        AngleSharp.Dom.IElement Actions(string facet) =>
            Screen.FindAll("tr").Single(r => r.TextContent.Contains(facet)).QuerySelector("td.actions")!;
    }

    [Fact]
    public async Task Facet_name_can_be_translated_from_the_grid()
    {
        await Given(Facet("Processes") with { Versionable = true });
        await Store.ApplyAsync(d => Ok(d with { Languages = ["en", "es"] }));
        Open<Home>();
        Assert.Contains("(1/2)", Page);

        ClickTranslations("SysName", "Processes");
        Translation("SysName", "Spanish")!.Change("Procesos");
        ClickInDialog("Save");

        DialogCloses();
        Eventually(() => Assert.Contains("(2/2)", Page));
        Assert.Equal(En("Processes").Add("es", "Procesos"), Store.Current.Facets[0].Name);
        Assert.True(Store.Current.Facets[0].Versionable);
    }
}
