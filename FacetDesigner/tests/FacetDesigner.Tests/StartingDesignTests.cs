using FacetDesigner.Features.Versions;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public sealed class StartingDesignTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private Design Start() => new DesignStore(_folder.Path).Current;

    private void Write(string file, string json) => File.WriteAllText(_folder.File(file), json);

    private static string Named(string name) =>
        DesignExporter.Export(Design.Empty().With(Facet(name)), ExampleDesign.Version);

    [Fact]
    public void Initial_design_is_loaded_when_there_is_no_version()
    {
        Write("InitialDesign.json", ExampleDesign.Json);

        var design = Start();

        Assert.Equal(["en", "es"], design.Languages);
        Assert.Equal(
            DesignExporter.Export(ExampleDesign.Create(), ExampleDesign.Version),
            DesignExporter.Export(design, ExampleDesign.Version));
    }

    [Fact]
    public void Loaded_items_can_be_edited()
    {
        Write("InitialDesign.json", ExampleDesign.Json);

        var facet = Assert.Single(Start().Facets);

        Assert.Equal((1, 1, 1), (facet.Revision, facet.Groups[0].Revision, facet.Attributes[0].Revision));
        Assert.Equal(facet.Groups[0].Id, facet.Attributes[0].GroupId);
    }

    [Fact]
    public void Latest_version_is_used_instead_of_the_initial_design()
    {
        Write("InitialDesign.json", Named("Initial"));
        Write("design-2026.12.26-09.00.00.000.json", Named("Older"));
        Write("design-2026.12.26-10.00.00.000.json", Named("Newer"));

        Assert.Equal("Newer", Assert.Single(Start().Facets).Name["en"]);
    }

    [Fact]
    public void English_is_not_added_when_the_file_lacks_it()
    {
        Write("InitialDesign.json", """{ "Cultures": [3082], "Facets": [] }""");

        Assert.Equal(["es"], Start().Languages);
    }

    [Fact]
    public void A_design_without_languages_can_be_read()
    {
        Write("InitialDesign.json", """{ "Cultures": [], "Facets": [] }""");

        Assert.Empty(Start().Languages);
    }

    [Theory]
    [InlineData("{oops")]
    [InlineData("""{ "Cultures": [4096], "Facets": [] }""")]
    [InlineData("""{ "Cultures": [1033], "Facets": [ { "Id": "0193f1c2-0000-7000-8000-000000000021" } ] }""")]
    [InlineData("""{ "Cultures": [1033], "Facets": [], "WF": true }""")]
    public void Unreadable_initial_design_stops_startup_with_its_name(string json)
    {
        Write("InitialDesign.json", json);

        var error = Assert.Throws<InvalidDataException>(() => Start());

        Assert.Contains("InitialDesign.json", error.Message);
    }
}
