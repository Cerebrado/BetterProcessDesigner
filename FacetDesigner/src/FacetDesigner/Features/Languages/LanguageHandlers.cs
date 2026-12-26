using FacetDesigner.Domain;

namespace FacetDesigner.Features.Languages;

public sealed record AddLanguage(string? Code);

public sealed record RemoveLanguage(string Code);

public static class LanguageHandlers
{
    public static Result<Design> Apply(Design design, AddLanguage request)
    {
        var code = request.Code?.ToLowerInvariant();
        if (code is null || !LanguageCatalog.Codes.Contains(code)) return new(null, "Unknown language.");
        if (design.Languages.Contains(code)) return new(null, "This language is already in the list.");
        return new(design with { Languages = design.Languages.Add(code) }, null);
    }

    public static Result<Design> Apply(Design design, RemoveLanguage request)
    {
        if (request.Code == LanguageCatalog.English) return new(null, "English can't be removed.");

        return new(design with
        {
            Languages = design.Languages.Remove(request.Code),
            Facets =
            [
                .. design.Facets.Select(f => f with
                {
                    Name = f.Name.Remove(request.Code),
                    Groups = [.. f.Groups.Select(g => g with { Name = g.Name.Remove(request.Code) })],
                    Shapes = [.. f.Shapes.Select(s => s with { Name = s.Name.Remove(request.Code) })],
                    Attributes = [.. f.Attributes.Select(a => a with
                    {
                        Name = a.Name.Remove(request.Code),
                        Description = a.Description.Remove(request.Code),
                    })],
                    Levels = [.. f.Levels.Select(l => l with
                    {
                        Name = l.Name.Remove(request.Code),
                        Description = l.Description.Remove(request.Code),
                    })],
                }),
            ],
        }, null);
    }

    /// <summary>How many names and descriptions exist in a language.</summary>
    public static int CountTexts(Design design, string code) =>
        TextsOf(design).Count(t => t.ContainsKey(code));

    private static IEnumerable<Texts> TextsOf(Design design) => design.Facets.SelectMany(f => (IEnumerable<Texts>)
    [
        f.Name,
        .. f.Groups.Select(g => g.Name),
        .. f.Attributes.SelectMany(a => new[] { a.Name, a.Description }),
        .. f.Levels.SelectMany(l => new[] { l.Name, l.Description }),
        .. f.Shapes.Select(s => s.Name),
    ]);
}
