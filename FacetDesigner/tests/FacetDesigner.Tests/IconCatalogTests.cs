using FacetDesigner.Components.Shared;

namespace FacetDesigner.Tests;

public class IconCatalogTests
{
    [Fact]
    public void Catalog_finds_icons_by_name()
    {
        Assert.Contains("AccountTree", IconCatalog.Names);
        Assert.StartsWith("<", IconCatalog.Svg("AccountTree"));
        Assert.Null(IconCatalog.Svg("Nope"));
        Assert.Null(IconCatalog.Svg(null));
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData("AccountTree", "#1976D2", null)]
    [InlineData("AccountTree", "#1976d2", null)]
    [InlineData("Nope", null, "Unknown icon.")]
    [InlineData(null, "red", "Use a color like #1976D2.")]
    [InlineData(null, "#12", "Use a color like #1976D2.")]
    [InlineData(null, "#1976D2FF", "Use a color like #1976D2.")]
    public void Icon_and_color_are_checked(string? icon, string? color, string? error) =>
        Assert.Equal(error, IconCatalog.Check(icon, color));
}
