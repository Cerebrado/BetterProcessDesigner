using System.Text.Json.Nodes;
using FacetDesigner.Features.Versions;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class DesignExporterTests
{
    private static JsonNode Export(Design design) => JsonNode.Parse(DesignExporter.Export(design, ExampleDesign.Version))!;

    [Fact]
    public void Export_matches_the_example_in_the_spec()
    {
        var json = DesignExporter.Export(ExampleDesign.Create(), ExampleDesign.Version);

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(ExampleDesign.Json), JsonNode.Parse(json)), json);
    }

    [Fact]
    public void Each_group_holds_its_own_attributes()
    {
        var (general, history) = (Group("General"), Group("History"));
        var facet = Facet("Processes");
        facet = facet with
        {
            Groups = [general, history],
            Attributes = [facet.Uses("A") with { GroupId = history.Id }, facet.Uses("B") with { GroupId = general.Id }],
        };

        var groups = Export(Design.Empty().With(facet))["Facets"]![0]!["AttributeGroups"]!.AsArray();

        Assert.Equal(["B", "A"], groups.Select(g => (string)Assert.Single(g!["Attributes"]!.AsArray())!["Name"]!["1033"]!));
    }

    [Fact]
    public void Rows_of_a_switched_off_tab_are_left_out()
    {
        var facet = Facet("Processes") with
        {
            Levels = [new HierarchyLevel(Guid.CreateVersion7(), 1, "Area", En("Area"), En("Top"), null, null)],
            Shapes = [new Shape(Guid.CreateVersion7(), 1, "Start", En("Start"), ShapeType.Start, null, null, null)],
        };

        var exported = Export(Design.Empty().With(facet))["Facets"]![0]!;

        Assert.Empty(exported["Shapes"]!.AsArray());
        Assert.Empty(exported["Hierarchies"]!.AsArray());
    }

    [Fact]
    public void Cascading_values_are_nested()
    {
        var region = new FacetAttribute(Guid.CreateVersion7(), 1, Guid.Empty, "Region", En("Region"), En("Where"), DataType.CascadingValues,
            new AttributeSource(null, [new("Europe", [new("Spain", [])])]), false, false, false);

        var source = Export(Design.Empty().With(Facet("P").Holding(region)))
            ["Facets"]![0]!["AttributeGroups"]![0]!["Attributes"]![0]!["Source"];

        Assert.Equal(
            """{"Values":[{"Value":"Europe","Children":[{"Value":"Spain","Children":[]}]}]}""",
            source!.ToJsonString());
    }

    [Fact]
    public void Accents_and_html_are_readable() =>
        Assert.Contains("\"Órdenes <b>\"", DesignExporter.Export(Design.Empty().With(Facet("Órdenes <b>")), ExampleDesign.Version));
}
