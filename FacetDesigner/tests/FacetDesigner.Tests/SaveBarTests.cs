using Bunit;
using FacetDesigner.Components.Pages;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class SaveBarTests : UiTest
{
    private bool SaveDisabled => Button(Screen.Find("#page"), "Save").HasAttribute("disabled");

    [Fact]
    public async Task Save_is_disabled_without_changes()
    {
        Open<Home>();
        Assert.True(SaveDisabled);
        Assert.Contains("Not saved yet", Page);

        await Given(Facet("Processes"));

        Eventually(() => Assert.False(SaveDisabled));
    }

    [Fact]
    public async Task Shows_version_and_unsaved_changes()
    {
        await Given(Facet("Processes"));
        await Versions.SaveAsync(Store.Current.Revision);
        Open<Home>();
        var version = Versions.Latest!;
        Assert.Contains($"Version {version}", Page);
        Assert.DoesNotContain("unsaved changes", Page);
        Assert.True(SaveDisabled);

        await Given(Facet("Applications"));

        Eventually(() => Assert.Contains($"Version {version}, unsaved changes", Page));
    }

    [Fact]
    public async Task Saving_asks_first()
    {
        await Given(Facet("Processes"));
        await Versions.SaveAsync(Store.Current.Revision);
        await Given(Facet("Applications"));
        Open<Home>();

        Click("Save");
        Assert.Contains("Save the design as a new version?", Dialog.TextContent);
        var first = Versions.Latest;
        ClickInDialog("Save");

        Eventually(() => Assert.NotEqual(first, Versions.Latest));
        Eventually(() => Assert.DoesNotContain("unsaved changes", Page));
    }

    [Fact]
    public async Task Other_screens_see_a_new_version()
    {
        await Given(Facet("Processes"));
        Open<Home>();

        await Versions.SaveAsync(Store.Current.Revision);

        Eventually(() => Assert.Contains($"Version {Versions.Latest}", Page));
    }
}
