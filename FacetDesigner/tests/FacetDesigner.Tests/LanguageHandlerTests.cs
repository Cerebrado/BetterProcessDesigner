using FacetDesigner.Features.Languages;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class LanguageHandlerTests
{
    private static readonly Design EnglishAndSpanish = Design.Empty() with { Languages = ["en", "es"] };

    private static Texts Es(string text) => Texts.Empty.Add("es", text);

    private static FacetAttribute Attribute(Texts name, Texts description) =>
        new(Guid.CreateVersion7(), 1, Guid.Empty, name, description, DataType.Integer, null, false, false, false);

    private static HierarchyLevel Level(Texts name, Texts description) =>
        new(Guid.CreateVersion7(), 1, name, description, null, null);

    [Fact]
    public void Every_language_has_its_own_culture_number_that_reads_back()
    {
        var numbers = LanguageCatalog.Codes.Select(LanguageCatalog.CultureOf).ToList();

        Assert.Equal(numbers.Count, numbers.Distinct().Count());
        Assert.Equal(LanguageCatalog.Codes, numbers.Select(n => LanguageCatalog.LanguageOf(n)!));
        Assert.Equal((1033, 3082, 1031, 1036), (LanguageCatalog.CultureOf("en"), LanguageCatalog.CultureOf("es"),
            LanguageCatalog.CultureOf("de"), LanguageCatalog.CultureOf("fr")));
        Assert.Equal("es", LanguageCatalog.LanguageOf(1034)); // any region of a language is that language
        Assert.Null(LanguageCatalog.LanguageOf(4096));
        Assert.Null(LanguageCatalog.LanguageOf(-1));
    }

    [Fact]
    public void Required_text_must_exist_in_English() =>
        Assert.Equal("Enter the name in English.", Rules.RequiredTexts(Es("Nombre"), EnglishAndSpanish, "name").Error);

    [Fact]
    public void Blank_translations_and_unknown_languages_are_dropped()
    {
        var input = En(" Name ").Add("es", "  ").Add("fr", "Nom");

        var (texts, error) = Rules.RequiredTexts(input, EnglishAndSpanish, "name");

        Assert.Null(error);
        Assert.Equal([KeyValuePair.Create("en", "Name")], texts!);
    }

    [Fact]
    public void Length_limit_applies_to_every_language() =>
        Assert.Equal("Use 100 characters or fewer for the name.",
            Rules.RequiredTexts(En("Name").Add("es", new string('a', 101)), EnglishAndSpanish, "name", 100).Error);

    [Fact]
    public void Add_puts_the_language_last() =>
        Assert.Equal(["en", "es", "fr"], LanguageHandlers.Apply(EnglishAndSpanish, new AddLanguage("FR")).Value!.Languages);

    [Theory]
    [InlineData("zz", "Unknown language.")]
    [InlineData("", "Unknown language.")]
    [InlineData(null, "Unknown language.")]
    [InlineData("EN", "This language is already in the list.")]
    public void Unknown_and_duplicate_languages_are_refused(string? code, string error) =>
        Assert.Equal(error, LanguageHandlers.Apply(EnglishAndSpanish, new AddLanguage(code)).Error);

    [Fact]
    public void English_cannot_be_removed() =>
        Assert.Equal("English can't be removed.",
            LanguageHandlers.Apply(EnglishAndSpanish, new RemoveLanguage("en")).Error);

    [Fact]
    public void Removing_a_language_removes_its_texts()
    {
        var both = En("A").Add("es", "A");
        var design = EnglishAndSpanish.With(Facet("P") with
        {
            Name = both,
            Groups = [new(Guid.CreateVersion7(), 1, both)],
            Shapes = [new Shape(Guid.CreateVersion7(), 1, both, ShapeType.Start, null, null, null)],
            Attributes = [Attribute(both, both), Attribute(both, both), Attribute(both, both)],
            Levels = [Level(both, both), Level(both, both), Level(both, both)],
        });
        Assert.Equal(15, LanguageHandlers.CountTexts(design, "es"));

        var after = LanguageHandlers.Apply(design, new RemoveLanguage("es")).Value!;

        Assert.Equal(["en"], after.Languages);
        Assert.Equal(0, LanguageHandlers.CountTexts(after, "es"));
        Assert.Equal(15, LanguageHandlers.CountTexts(after, "en"));
    }
}
