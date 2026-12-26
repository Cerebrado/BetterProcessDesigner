using Bunit;
using FacetDesigner.Components.Layout;
using FacetDesigner.Components.Pages;
using FacetDesigner.Features.Versions;
using Microsoft.AspNetCore.Components;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class DraftTests : UiTest
{
    private string[] Files => [.. Directory.GetFiles(Folder.Path, "design-*.json").Select(f => Path.GetFileName(f)).Order()];

    private async Task Save(bool draft)
    {
        Versions.Draft = draft;
        Assert.Null(await Versions.SaveAsync(Store.Current.Revision));
        await Task.Delay(5, Xunit.TestContext.Current.CancellationToken); // the next file gets another time
    }

    [Fact]
    public async Task Draft_is_saved_with_the_suffix_and_the_same_content()
    {
        await Given(Facet("Processes"));

        await Save(draft: true);

        var file = Assert.Single(Files);
        Assert.Equal($"design-{Versions.Latest}-draft.json", file);
        Assert.Equal(DesignExporter.Export(Store.Current, Versions.Latest!), File.ReadAllText(Folder.File(file)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Saving_over_a_draft_deletes_it(bool nextIsDraft)
    {
        await Given(Facet("Processes"));
        await Save(draft: true);
        await Given(Facet("Applications"));

        await Save(nextIsDraft);

        Assert.Equal(Versions.FileName, Assert.Single(Files));
        Assert.Equal(nextIsDraft, Files[0].EndsWith("-draft.json"));
    }

    [Fact]
    public async Task Saving_a_draft_keeps_the_final_version()
    {
        await Given(Facet("Processes"));
        await Save(draft: false);
        await Given(Facet("Applications"));

        await Save(draft: true);

        Assert.Equal(2, Files.Length);
    }

    [Fact]
    public async Task A_latest_draft_is_loaded_with_the_switch_on()
    {
        await Given(Facet("Processes"));
        await Save(draft: false);
        await Given(Facet("Applications"));
        await Save(draft: true);

        var reopened = new VersionStore(new DesignStore(Folder.Path), TimeProvider.System);

        Assert.True(reopened.Draft);
        Assert.Equal(Versions.FileName, reopened.FileName);
        Assert.False(reopened.HasUnsavedChanges);

        reopened.Draft = false;

        Assert.True(reopened.HasUnsavedChanges);
        Assert.True(reopened.HasUnsavedEdits);
    }

    [Fact]
    public async Task App_bar_shows_the_file_and_whether_changes_are_saved()
    {
        Open<SaveBar>();
        Assert.Contains("No file yet", Page);
        Assert.DoesNotContain("Unsaved changes", Page);

        await Given(Facet("Processes"));
        Eventually(() => Assert.Contains("Unsaved changes", Page));

        Screen.Find("#page input[aria-label='Draft']").Change(true);
        Click("Save");
        Assert.Contains("Save the design as a new draft?", Dialog.TextContent);
        ClickInDialog("Save");

        Eventually(() => Assert.Contains($"design-{Versions.Latest}-draft.json", Page));
        Assert.DoesNotContain("Unsaved changes", Page);
    }

    [Fact]
    public void Initial_design_is_named_and_not_marked_unsaved()
    {
        File.WriteAllText(Folder.File("InitialDesign.json"), ExampleDesign.Json);
        var store = new DesignStore(Folder.Path);

        var versions = new VersionStore(store, TimeProvider.System);

        Assert.Equal("InitialDesign.json", versions.FileName);
        Assert.False(versions.HasUnsavedEdits);
    }

    [Fact]
    public async Task Save_is_in_the_app_bar_and_not_on_the_Facets_screen()
    {
        Open<Home>();
        Assert.Throws<InvalidOperationException>(() => Button(Screen.Find("#page"), "Save"));

        // The layout brings its own popup providers, so it is rendered without the test host.
        await Context.DisposeComponentsAsync();
        var layout = Context.Render<MainLayout>(p => p.Add(l => l.Body, (RenderFragment)(_ => { })));
        Assert.NotNull(layout.Find("header input[aria-label='Draft']"));
    }
}
