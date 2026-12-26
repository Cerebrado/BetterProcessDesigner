using Bunit;
using FacetDesigner.Components.Layout;
using FacetDesigner.Features.Versions;
using Microsoft.AspNetCore.Components.Routing;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class UnsavedWarningTests : UiTest
{
    private bool Warns => Screen.FindComponent<NavigationLock>().Instance.ConfirmExternalNavigation;

    [Fact]
    public async Task Warns_only_while_there_are_unsaved_edits()
    {
        Open<UnsavedWarning>();
        Assert.False(Warns);

        await Given(Facet("Processes"));
        Eventually(() => Assert.True(Warns));

        await Versions.SaveAsync(Store.Current.Revision);
        Eventually(() => Assert.False(Warns));
    }

    [Fact]
    public void Every_page_has_the_warning() =>
        Assert.Single(Context.Render<MainLayout>().FindComponents<UnsavedWarning>());

    [Fact]
    public async Task An_initial_design_that_was_not_touched_gives_no_warning()
    {
        using var folder = new TempFolder();
        File.WriteAllText(folder.File("InitialDesign.json"),
            DesignExporter.Export(Design.Empty().With(Facet("Processes")), ExampleDesign.Version));
        var store = new DesignStore(folder.Path);
        var versions = new VersionStore(store, TimeProvider.System);
        Assert.False(versions.HasUnsavedEdits);
        Assert.True(versions.HasUnsavedChanges); // there is still no version, so Save stays enabled

        await store.ApplyAsync(d => Ok(d.With(Facet("Other"))));

        Assert.True(versions.HasUnsavedEdits);
    }
}
