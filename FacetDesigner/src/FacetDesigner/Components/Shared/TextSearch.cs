namespace FacetDesigner.Components.Shared;

/// <summary>Finds items for a search field. Enter picks the first one, so the closest name comes first.</summary>
public static class TextSearch
{
    public static IEnumerable<T> Find<T>(IEnumerable<T> items, string? text, Func<T, string> nameOf)
    {
        var search = text?.Trim() ?? "";
        return items
            .Where(i => nameOf(i).Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(i => Rank(nameOf(i), search));
    }

    private static int Rank(string name, string search) =>
        name.Equals(search, StringComparison.OrdinalIgnoreCase) ? 0
        : name.StartsWith(search, StringComparison.OrdinalIgnoreCase) ? 1
        : 2;
}
