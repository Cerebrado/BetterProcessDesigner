// Text in several languages: language code → text.
global using Texts = System.Collections.Immutable.ImmutableSortedDictionary<string, string>;

using System.Globalization;

namespace BetterProcessDesigner.Common;

public static class LanguageCatalog
{
    /// <summary>The language every translated text must have.</summary>
    public const string English = "en";

    // What Windows gives a language that has no culture number of its own.
    private const int NoCulture = 4096;

    /// <summary>Two-letter codes of all known languages that have a culture number.</summary>
    public static IReadOnlyList<string> Codes { get; } =
    [
        .. CultureInfo.GetCultures(CultureTypes.NeutralCultures)
            .Select(c => c.Name)
            .Where(name => name.Length == 2)
            .Distinct()
            .Where(HasOwnCulture)
            .OrderBy(NameOf, StringComparer.Ordinal),
    ];

    // Some languages have no number, or share one with a language that reads it back.
    private static bool HasOwnCulture(string code) =>
        CultureOf(code) is var culture && culture != NoCulture
        && CultureInfo.GetCultureInfo(culture).TwoLetterISOLanguageName == code;

    /// <summary>The Windows culture number (LCID) of a language's default region, such as 1033 for "en".</summary>
    public static int CultureOf(string code) => CultureInfo.CreateSpecificCulture(code).LCID;

    /// <summary>The language of a culture number, of any region, or null when it isn't a known one.</summary>
    public static string? LanguageOf(int culture)
    {
        if (culture is <= 0 or NoCulture) return null;
        try
        {
            var code = CultureInfo.GetCultureInfo(culture).TwoLetterISOLanguageName;
            return Codes.Contains(code) ? code : null;
        }
        catch (ArgumentException) // CultureNotFoundException
        {
            return null;
        }
    }

    /// <summary>The English name, such as "Spanish" for "es".</summary>
    public static string NameOf(string code) => CultureInfo.GetCultureInfo(code).EnglishName;

    public static string InEnglish(this Texts texts) => texts.GetValueOrDefault(English) ?? "";
}
