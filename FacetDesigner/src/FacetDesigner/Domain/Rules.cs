namespace FacetDesigner.Domain;

/// <summary>Rules shared by every slice.</summary>
public static class Rules
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 1000;

    public const string Gone = "This no longer exists. Someone else deleted it.";

    public static Result<string> Name(string? input)
    {
        var name = input?.Trim();
        if (string.IsNullOrEmpty(name)) return new(null, "Enter a SysName.");
        if (name.Length > MaxNameLength) return new(null, $"Use {MaxNameLength} characters or fewer.");
        return new(name, null);
    }

    private const string Changed = "Someone else changed this. Close the popup to see their change.";

    /// <summary>Checks that an item still exists, isn't a System item, and is unchanged since the popup opened.</summary>
    /// <param name="expected">The revision the user saw, or null when a newer one doesn't matter.</param>
    public static string? CheckChange(IItem? current, int? expected) =>
        current is null ? Gone
        : current.System ? "This comes with the Designer, so it can't be changed."
        : expected is not null && current.Revision != expected ? Changed
        : null;

    /// <summary>Like <see cref="CheckChange"/>, but System items are allowed: they can be translated.</summary>
    public static string? CheckTranslation(IItem? current, int expected) =>
        current is null ? Gone : current.Revision != expected ? Changed : null;

    public static bool SameName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Names the attributes that match, such as "Processes.Systems, Projects.Owner".</summary>
    public static string AttributeNames(Design design, Func<Facet, FacetAttribute, bool> matches) =>
        string.Join(", ",
            from facet in design.Facets
            from attribute in facet.Attributes
            where matches(facet, attribute)
            select $"{facet.SysName}.{attribute.SysName}");

    /// <summary>Trims the texts, drops blank ones and unknown languages. No language is required.</summary>
    /// <param name="label">What the text is, such as "name", for the message.</param>
    public static Result<Texts> Translations(Texts input, Design design, string label, int maxLength = int.MaxValue)
    {
        var texts = Texts.Empty.AddRange(
            from text in input
            where design.Languages.Contains(text.Key) && !string.IsNullOrWhiteSpace(text.Value)
            select KeyValuePair.Create(text.Key, text.Value.Trim()));

        if (texts.Values.Any(t => t.Length > maxLength))
            return new(null, $"Use {maxLength} characters or fewer for the {label}.");
        return new(texts, null);
    }
}
