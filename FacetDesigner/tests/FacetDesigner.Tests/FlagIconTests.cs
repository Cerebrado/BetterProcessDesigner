using Bunit;
using FacetDesigner.Features.Attributes;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class FlagIconTests : UiTest
{
    private async Task OpenAttributes()
    {
        var other = Facet("Other");
        var facet = Facet("Alpha").Holding(other.Uses("First"));
        await Given(facet, other);
        Open<AttributesTab>(p => p.Add(t => t.FacetId, facet.Id));
    }

    [Theory]
    [InlineData("MultiCulture")]
    [InlineData("Readonly")]
    [InlineData("Searchable")]
    public async Task Flag_header_is_an_icon_that_keeps_its_name(string name)
    {
        await OpenAttributes();

        var header = Screen.Find($"#page th[title='{name}']");

        Assert.Equal(name, header.GetAttribute("aria-label"));
        Assert.NotNull(header.QuerySelector("svg"));
        Assert.Equal("", header.TextContent.Trim());
    }

    [Fact]
    public async Task Popup_shows_the_same_icons_beside_the_switches()
    {
        await OpenAttributes();
        Click("New attribute");

        Assert.Equal(3, Dialog.QuerySelectorAll(".flag-switch > svg").Length);
        Assert.Contains("Readonly", Dialog.TextContent);
    }
}
