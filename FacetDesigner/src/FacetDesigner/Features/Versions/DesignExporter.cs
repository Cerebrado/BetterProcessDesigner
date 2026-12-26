using System.Collections.Immutable;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using FacetDesigner.Domain;

namespace FacetDesigner.Features.Versions;

/// <summary>Writes a design in the format that other services read. Spec 004 has a complete example.</summary>
public static class DesignExporter
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // keeps accents readable
    };

    public static string Export(Design design, string version) => new JsonObject
    {
        ["Version"] = version,
        ["Cultures"] = new JsonArray([.. design.Languages.Select(l => (JsonNode)LanguageCatalog.CultureOf(l))]),
        ["Facets"] = Array(design.Facets, Facet),
    }.ToJsonString(Json);

    // Rows of a switched-off tab stay in memory but are not part of the design.
    private static JsonNode Facet(Facet facet) => new JsonObject
    {
        ["Id"] = facet.Id,
        ["SysName"] = facet.SysName,
        ["System"] = facet.System,
        ["Name"] = Translated(facet.Name),
        ["Hierarchy"] = facet.HasHierarchy,
        ["Diagram"] = facet.HasDiagram,
        ["Versionable"] = facet.Versionable,
        ["Hierarchies"] = facet.HasHierarchy ? new JsonArray([.. facet.Levels.Select(Level)]) : [],
        ["Shapes"] = facet.HasDiagram ? Array(facet.Shapes, Shape) : [],
        ["AttributeGroups"] = Array(facet.Groups, group => new JsonObject
        {
            ["Id"] = group.Id,
            ["SysName"] = group.SysName,
            ["System"] = group.System,
            ["Name"] = Translated(group.Name),
            ["Attributes"] = Array([.. facet.Attributes.Where(a => a.GroupId == group.Id)], Attribute),
        }),
    };

    private static JsonNode Attribute(FacetAttribute attribute) => new JsonObject
    {
        ["Id"] = attribute.Id,
        ["SysName"] = attribute.SysName,
        ["System"] = attribute.System,
        ["Name"] = Translated(attribute.Name),
        ["Description"] = Translated(attribute.Description),
        ["DataType"] = attribute.DataType.ToString(),
        ["Source"] = Source(attribute),
        ["MultiCulture"] = attribute.MultiCulture,
        ["Readonly"] = attribute.Readonly,
        ["Searchable"] = attribute.Searchable,
    };

    private static JsonNode? Source(FacetAttribute attribute) => DataTypes.SourceOf(attribute.DataType) switch
    {
        SourceKind.Facet => new JsonObject { ["FacetId"] = attribute.Source?.FacetId },
        SourceKind.Values => new JsonObject { ["Values"] = Array(attribute.Source?.Values ?? [], v => v.Value) },
        SourceKind.Tree => new JsonObject { ["Values"] = Array(attribute.Source?.Values ?? [], Branch) },
        _ => null,
    };

    private static JsonNode Branch(SourceValue value) => new JsonObject
    {
        ["Value"] = value.Value,
        ["Children"] = Array(value.Children, Branch),
    };

    private static JsonNode Level(HierarchyLevel level, int index) => new JsonObject
    {
        ["Id"] = level.Id,
        ["SysName"] = level.SysName,
        ["Level"] = index + 1,
        ["Name"] = Translated(level.Name),
        ["Description"] = Translated(level.Description),
        ["Icon"] = level.Icon,
        ["Color"] = level.Color,
    };

    private static JsonNode Shape(Shape shape) => new JsonObject
    {
        ["Id"] = shape.Id,
        ["SysName"] = shape.SysName,
        ["Name"] = Translated(shape.Name),
        ["Type"] = shape.Type.ToString(),
        ["SubType"] = shape.SubType?.ToString(),
        ["Icon"] = shape.Icon,
        ["Color"] = shape.Color,
    };

    private static JsonObject Translated(Texts texts) => new(texts.Select(t => KeyValuePair.Create(
        LanguageCatalog.CultureOf(t.Key).ToString(CultureInfo.InvariantCulture), (JsonNode?)t.Value)));

    private static JsonArray Array<T>(ImmutableList<T> items, Func<T, JsonNode> convert) => new([.. items.Select(convert)]);
}
