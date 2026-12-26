using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using FacetDesigner.Domain;

namespace FacetDesigner.Storage;

/// <param name="Version">Null when no version was read.</param>
/// <param name="FileName">Null when there was no file to read.</param>
public sealed record LoadedDesign(Design Design, string? Version, bool Draft, string? FileName);

/// <summary>The design files of a folder: the versions, and the design to start with. Spec 004 has the format.</summary>
public static partial class DesignFiles
{
    public const string Initial = "InitialDesign.json";

    /// <summary>A version is named by the moment it was saved, in UTC. The names sort in that order.</summary>
    public const string VersionFormat = "yyyy.MM.dd-HH.mm.ss.fff";

    private static readonly JsonSerializerOptions Json = new()
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, // a misspelt field would be lost silently
        Converters = { new JsonStringEnumConverter() },
    };

    public static string NameOf(string version, bool draft = false) => $"design-{version}{(draft ? "-draft" : "")}.json";

    /// <summary>The newest version of a folder, draft or not.</summary>
    public static (string Version, string File, bool Draft)? Latest(string folder) => Directory.EnumerateFiles(folder, "design-*.json")
        .Select(file => (File: file, Match: VersionFile().Match(Path.GetFileName(file))))
        .Where(f => f.Match.Success)
        .Select(f => ((string Version, string File, bool Draft)?)(f.Match.Groups[1].Value, f.File, f.Match.Groups[2].Success))
        .OrderByDescending(f => f!.Value.Version, StringComparer.Ordinal)
        .FirstOrDefault();

    /// <summary>
    /// The latest version, or the initial design when there is none, or an empty design when there is neither.
    /// </summary>
    public static LoadedDesign Load(string folder)
    {
        var latest = Latest(folder);
        var file = latest?.File ?? Path.Combine(folder, Initial);
        return File.Exists(file)
            ? new(Read(file), latest?.Version, latest?.Draft ?? false, Path.GetFileName(file))
            : new(Design.Empty(), null, false, null);
    }

    private static Design Read(string file)
    {
        try
        {
            var design = JsonSerializer.Deserialize<FileDesign>(File.ReadAllText(file), Json)
                ?? throw new JsonException("The file is empty.");

            var languages = design.Cultures.Select(Language).Distinct().ToImmutableList();
            return new Design(0, languages, [.. design.Facets.OrderBy(f => f.Order).Select(f => ToFacet(f, languages))]);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or NullReferenceException or ArgumentException or FormatException)
        {
            throw new InvalidDataException($"The design in {file} can't be read. Repair the file, then start again. {e.Message}", e);
        }
    }

    private static string SysName(string name) =>
        string.IsNullOrWhiteSpace(name) ? throw new FormatException("A SysName is empty.") : name;

    private static string Language(int culture) =>
        LanguageCatalog.LanguageOf(culture) ?? throw new FormatException($"{culture} is not a known culture number.");

    private static Texts Translated(Dictionary<string, string> texts, ImmutableList<string> languages) => Texts.Empty.AddRange(
        texts.Select(t =>
        {
            var language = Language(int.Parse(t.Key, CultureInfo.InvariantCulture));
            return languages.Contains(language)
                ? KeyValuePair.Create(language, t.Value)
                : throw new FormatException($"The culture {t.Key} is used but is not in Cultures.");
        }));

    private static Facet ToFacet(FileFacet facet, ImmutableList<string> languages) => new(
        facet.Id, 1, SysName(facet.SysName), Translated(facet.Name, languages), facet.Hierarchy, facet.Diagram, facet.Versionable,
        [.. facet.AttributeGroups.OrderBy(g => g.Order).Select(g => new AttributeGroup(g.Id, 1, SysName(g.SysName), Translated(g.Name, languages), g.System))],
        [.. facet.AttributeGroups.OrderBy(g => g.Order).SelectMany(g => g.Attributes.OrderBy(a => a.Order).Select(a => new FacetAttribute(
            a.Id, 1, g.Id, SysName(a.SysName), Translated(a.Name, languages), Translated(a.Description, languages), a.DataType,
            ToSource(a.Source), a.MultiCulture, a.Readonly, a.Searchable, a.System)))],
        [.. facet.Hierarchies.OrderBy(l => l.Order).Select(l => new HierarchyLevel(
            l.Id, 1, SysName(l.SysName), Translated(l.Name, languages), Translated(l.Description, languages), l.Icon, l.Color))],
        [.. facet.Shapes.OrderBy(s => s.Order).Select(s => new Shape(s.Id, 1, SysName(s.SysName), Translated(s.Name, languages), s.Type, s.SubType, s.Icon, s.Color))],
        facet.System);

    private static AttributeSource? ToSource(FileSource? source) => source is null
        ? null
        : new(source.FacetId, source.Values is null ? null : [.. source.Values.Select(ToValue)]);

    // A list holds plain texts, a tree holds objects with children.
    private static SourceValue ToValue(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.String) return new(value.GetString()!, []);
        var branch = value.Deserialize<FileBranch>(Json) ?? throw new JsonException("A value is null.");
        return new(branch.Value, [.. branch.Children.Select(ToValue)]);
    }

    [GeneratedRegex(@"^design-(\d{4}\.\d{2}\.\d{2}-\d{2}\.\d{2}\.\d{2}\.\d{3})(-draft)?\.json$", RegexOptions.IgnoreCase)]
    private static partial Regex VersionFile();

    private sealed record FileDesign(List<int> Cultures, List<FileFacet> Facets, string? Version = null);

    private sealed record FileFacet(
        Guid Id, string SysName, int Order, bool System, Dictionary<string, string> Name, bool Hierarchy, bool Diagram, bool Versionable,
        List<FileLevel> Hierarchies, List<FileShape> Shapes, List<FileGroup> AttributeGroups);

    private sealed record FileGroup(
        Guid Id, string SysName, int Order, bool System, Dictionary<string, string> Name, List<FileAttribute> Attributes);

    private sealed record FileAttribute(
        Guid Id, string SysName, int Order, bool System, Dictionary<string, string> Name, Dictionary<string, string> Description, DataType DataType,
        FileSource? Source, bool MultiCulture, bool Readonly, bool Searchable);

    private sealed record FileSource(Guid? FacetId = null, List<JsonElement>? Values = null);

    private sealed record FileBranch(string Value, List<JsonElement> Children);

    private sealed record FileLevel(
        Guid Id, string SysName, int Order, int Level, Dictionary<string, string> Name, Dictionary<string, string> Description, string? Icon, string? Color);

    private sealed record FileShape(
        Guid Id, string SysName, int Order, Dictionary<string, string> Name, ShapeType Type, ShapeSubType? SubType, string? Icon, string? Color);
}
