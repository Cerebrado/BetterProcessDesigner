using Bunit;
using MudBlazor;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

/// <summary>The controls of BetterProcessDesigner.Common on their own, without a design.</summary>
public class CommonControlTests : UiTest
{
    private static readonly string[] Three = ["en", "es", "de"];

    private Texts _saved = Texts.Empty;
    private string? _error;

    private void OpenFieldset(Texts value, bool readOnly = false) => Open<TranslationsFieldset>(p => p
        .Add(f => f.Title, "Name").Add(f => f.Languages, Three).Add(f => f.ReadOnly, readOnly)
        .Add(f => f.Value, value).Add(f => f.ValueChanged, v => _saved = v));

    private void OpenText(Texts value, bool readOnly = false) => Open<TranslatedText>(p => p
        .Add(f => f.Label, "Name").Add(f => f.Languages, Three).Add(f => f.ReadOnly, readOnly).Add(f => f.Value, value)
        .Add(f => f.OnSave, texts =>
        {
            if (_error is null) _saved = texts;
            return Task.FromResult(_error);
        }));

    [Fact]
    public void Fieldset_has_a_title_and_a_row_for_each_language()
    {
        OpenFieldset(En("Systems").Add("es", "Sistemas"));

        Assert.Equal("Name", Screen.Find("#page fieldset legend").TextContent.Trim());
        Assert.Equal(["Language", "Text"], Screen.FindAll("#page thead th").Select(h => h.TextContent.Trim()));
        Assert.Equal(["English", "Spanish", "German"], Screen.FindAll("#page tbody th").Select(h => h.TextContent.Trim()));
        Assert.Equal(["Systems", "Sistemas", ""], Screen.FindAll("#page tbody input").Select(i => i.GetAttribute("value") ?? ""));
    }

    [Fact]
    public void Fieldset_changes_one_language()
    {
        OpenFieldset(En("Systems"));

        Screen.FindAll("#page tbody input")[1].Change("Sistemas");

        Assert.Equal(En("Systems").Add("es", "Sistemas"), _saved);
    }

    [Fact]
    public void Read_only_fieldset_cannot_be_typed_in()
    {
        OpenFieldset(En("Systems"), readOnly: true);

        Assert.All(Screen.FindAll("#page tbody input"), i => Assert.True(i.HasAttribute("readonly")));
    }

    [Fact]
    public void Grid_text_shows_how_many_languages_have_a_text()
    {
        OpenText(En("Systems").Add("es", " ").Add("fr", "Systèmes")); // blank, and a language that isn't in the list

        Assert.Contains("Systems", Page);
        Assert.Equal("(1/3)", Screen.Find("#page .translations-count").TextContent.Trim());
    }

    [Fact]
    public void Link_opens_a_popup_that_saves_only_this_field()
    {
        OpenText(En("Systems"));

        Screen.Find("#page button").Click();
        Assert.Single(Dialog.QuerySelectorAll("fieldset.translations"));
        Dialog.QuerySelectorAll("tbody input")[2].Change("Systeme");
        ClickInDialog("Save");

        DialogCloses();
        Assert.Equal(En("Systems").Add("de", "Systeme"), _saved);
    }

    [Fact]
    public void Popup_stays_open_with_the_message_when_saving_is_refused()
    {
        _error = "No.";
        OpenText(En("Systems"));

        Screen.Find("#page button").Click();
        ClickInDialog("Save");

        Eventually(() => Assert.Contains("No.", Dialog.TextContent));
        Assert.Empty(_saved);
    }

    [Fact]
    public void Read_only_popup_has_no_save()
    {
        OpenText(En("Systems"), readOnly: true);

        Screen.Find("#page button").Click();

        Assert.All(Dialog.QuerySelectorAll("tbody input"), i => Assert.True(i.HasAttribute("readonly")));
        Assert.Throws<InvalidOperationException>(() => Button(Dialog, "Save"));
        ClickInDialog("Close");
        DialogCloses();
    }

    [Theory]
    [InlineData("Gener", true)]
    [InlineData("general", false)]
    [InlineData(" General ", false)]
    [InlineData(" ", false)]
    [InlineData(null, false)]
    public void New_name_icon_shows_only_for_a_name_that_does_not_exist(string? name, bool shown)
    {
        Open<NewNameIcon>(p => p.Add(i => i.Name, name).Add(i => i.Existing, ["General"]));

        Assert.Equal(shown, Screen.FindAll("#page svg").Count == 1);
    }
}
