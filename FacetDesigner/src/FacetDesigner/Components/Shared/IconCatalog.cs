using System.Reflection;
using System.Text.RegularExpressions;
using MudBlazor;

namespace FacetDesigner.Components.Shared;

/// <summary>MudBlazor's Material icons by name, such as "AccountTree".</summary>
public static partial class IconCatalog
{
    private static readonly Dictionary<string, string> Icons = typeof(Icons.Material.Filled)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral && f.FieldType == typeof(string))
        .ToDictionary(f => f.Name, f => (string)f.GetRawConstantValue()!);

    public static IReadOnlyList<string> Names { get; } = [.. Icons.Keys.Order(StringComparer.Ordinal)];

    public static string? Svg(string? name) => name is null ? null : Icons.GetValueOrDefault(name);

    /// <summary>Returns null, or a message for the user. Both values are optional.</summary>
    public static string? Check(string? icon, string? color) =>
        icon is not null && !Icons.ContainsKey(icon) ? "Unknown icon."
        : color is not null && !HexColor().IsMatch(color) ? "Use a color like #1976D2."
        : null;

    [GeneratedRegex(@"\A#[0-9A-Fa-f]{6}\z")]
    private static partial Regex HexColor();
}
