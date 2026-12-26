using Bunit;
using FacetDesigner.Components.Pages;
using MudBlazor;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class LanguageScreenTests : UiTest
{
    private Task AddSpanish() => Store.ApplyAsync(d => Ok(d with { Languages = ["en", "es"] }));

    [Fact]
    public async Task Removing_a_language_says_how_many_texts_go()
    {
        await AddSpanish();
        var both = En("A").Add("es", "A");
        await Given(Facet("P") with
        {
            Attributes = [new(Guid.CreateVersion7(), 1, Guid.Empty, both, both, DataType.Integer, null, false, false, false)],
        });
        Open<Settings>();

        Click("Remove Spanish");
        Assert.Contains("Remove Spanish? 2 texts will be deleted.", Dialog.TextContent);
        ClickInDialog("Remove");

        Eventually(() => Assert.DoesNotContain("Spanish", Page));
        Assert.Equal(["en"], Store.Current.Languages);
    }

    [Fact]
    public async Task English_cannot_be_removed_and_nothing_is_a_default()
    {
        await AddSpanish();
        Open<Settings>();

        Assert.Throws<InvalidOperationException>(() => Button(Screen.Find("#page"), "Remove English"));
        Assert.Contains("Always included", Page);
        Assert.DoesNotContain("default", Page);
    }

    [Fact]
    public async Task Settings_shows_a_language_added_elsewhere()
    {
        Open<Settings>();

        await AddSpanish();

        Eventually(() => Assert.Contains("Spanish", Page));
    }

    [Fact]
    public async Task Picker_is_empty_again_after_adding_a_language()
    {
        Open<Settings>();
        var picker = Screen.FindComponent<MudAutocomplete<string>>();

        await Screen.InvokeAsync(() => picker.Instance.SelectOptionAsync("es"));

        Eventually(() => Assert.Contains("Spanish", Page));
        Eventually(() => Assert.True(string.IsNullOrEmpty(picker.Find("input").GetAttribute("value"))));
    }

    [Fact]
    public async Task Language_search_puts_names_starting_with_the_text_first()
    {
        Open<Settings>();

        var codes = await Search("ar");

        Assert.Equal("ar", codes.First()); // Arabic, before Amharic
        Assert.Contains("am", codes);
    }
}
