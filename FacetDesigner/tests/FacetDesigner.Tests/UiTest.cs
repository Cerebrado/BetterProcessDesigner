using AngleSharp.Dom;
using Bunit;
using FacetDesigner.Features.Versions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace FacetDesigner.Tests;

/// <summary>Base for screen tests: real components on a real store in a temporary folder.</summary>
public abstract class UiTest : IAsyncLifetime
{
    protected TempFolder Folder { get; } = new();
    protected BunitContext Context { get; } = new();
    protected DesignStore Store { get; }
    protected VersionStore Versions { get; }
    protected IRenderedComponent<Host> Screen { get; private set; } = null!;

    protected UiTest()
    {
        Store = new DesignStore(Folder.Path);
        Versions = new VersionStore(Store, TimeProvider.System);
        Context.JSInterop.Mode = JSRuntimeMode.Loose;
        Context.Services.AddMudServices();
        Context.Services.AddSingleton(Store);
        Context.Services.AddSingleton(Versions);
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        Folder.Dispose();
        GC.SuppressFinalize(this);
    }

    protected async Task Given(params Facet[] facets) =>
        Assert.Null(await Store.ApplyAsync(d => TestData.Ok(d.With(facets))));

    /// <summary>Opens a screen, closing the previous one.</summary>
    protected void Open<T>(Action<ComponentParameterCollectionBuilder<T>>? parameters = null) where T : IComponent
    {
        Context.DisposeComponentsAsync().GetAwaiter().GetResult();
        Screen = Context.Render<Host>(p => p.AddChildContent<T>(parameters));
    }

    protected string Page => Screen.Find("#page").TextContent;

    protected IElement Dialog => Screen.WaitForElement(".mud-dialog");

    /// <summary>Clicks a button on the page, by its text or aria-label.</summary>
    protected void Click(string name) => Button(Screen.Find("#page"), name).Click();

    /// <summary>Selects the row of a name by clicking outside the name, which would open its translations.</summary>
    protected void SelectRow(string name) => Screen.FindAll("#page tbody tr button")
        .First(b => b.TextContent.Trim() == name).Closest("tr")!.QuerySelector("td.actions")!.Click();

    /// <summary>Clicks a button in the open popup.</summary>
    protected void ClickInDialog(string name) => Button(Dialog, name).Click();

    protected static IElement Button(IElement parent, string name) =>
        parent.QuerySelectorAll("button, a").FirstOrDefault(b =>
            b.GetAttribute("aria-label") == name || b.TextContent.Trim() == name)
        ?? throw new InvalidOperationException($"No button '{name}' in: {parent.TextContent}");

    /// <summary>Finds a popup's input by its label. A translated field gives its English text.</summary>
    protected IElement Field(string label)
    {
        if (Translation(label, "English") is { } english) return english;
        var element = Dialog.QuerySelectorAll("label").FirstOrDefault(l => l.TextContent.Trim().TrimEnd('*', ' ') == label)
            ?? throw new InvalidOperationException($"No field '{label}' in: {Dialog.InnerHtml}");
        return element.QuerySelector("input")
            ?? Dialog.QuerySelector($"[id='{element.GetAttribute("for")}']")
            ?? throw new InvalidOperationException($"No input for '{label}' in: {Dialog.InnerHtml}");
    }

    protected IElement? Translation(string field, string language) =>
        Dialog.QuerySelector($"[aria-label='{field} in {language}']");

    /// <summary>A switch in the page's grid, such as "Diagram of Processes".</summary>
    protected IElement Switch(string name) => Screen.Find($"#page input[aria-label='{name}']");

    /// <summary>Clicks the (1/3) link of a text in the page's grid.</summary>
    protected void ClickTranslations(string field, string english) =>
        Screen.Find($"#page button[aria-label^='{field} translations of {english} (']").Click();

    /// <summary>What the only search field on the screen offers for a text.</summary>
    protected async Task<string[]> Search(string text) =>
        [.. await Screen.FindComponent<MudAutocomplete<string>>().Instance.SearchFunc!(text, Xunit.TestContext.Current.CancellationToken)! ?? []];

    /// <summary>Whether the open popup shows the icon for a name that doesn't exist yet.</summary>
    protected bool ShowsNewName =>
        Dialog.QuerySelectorAll("svg title").Any(t => t.TextContent.Contains("is new", StringComparison.Ordinal));

    protected void Eventually(Action assertion) => Screen.WaitForAssertion(assertion, TimeSpan.FromSeconds(5));

    protected void DialogCloses() => Eventually(() => Assert.Empty(Screen.FindAll(".mud-dialog")));

    protected string[] Tabs => [.. Screen.FindAll("#page .mud-tab").Select(t => t.TextContent.Trim())];

    protected string ActiveTab => Screen.Find("#page .mud-tab-active").TextContent.Trim();

    protected string? Selected => Screen.FindAll("#page tr[aria-selected=true] button").FirstOrDefault()?.TextContent.Trim();
}
