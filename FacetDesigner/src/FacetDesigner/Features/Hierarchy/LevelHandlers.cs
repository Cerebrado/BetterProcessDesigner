using FacetDesigner.Components.Shared;
using FacetDesigner.Domain;

namespace FacetDesigner.Features.Hierarchy;

/// <param name="Revision">The revision being edited, or null to create the level.</param>
/// <param name="Level">The new position, starting at 1. Null keeps the position, or puts a new level last.</param>
public sealed record SaveLevel(
    Guid FacetId, Guid Id, int? Revision, int? Level, Texts Name, Texts Description, string? Icon, string? Color,
    string? SysName = null);

public sealed record DeleteLevel(Guid FacetId, Guid Id, int Revision);

public static class LevelHandlers
{
    public static Result<Design> Apply(Design design, SaveLevel request)
    {
        if (design.Facets.Find(f => f.Id == request.FacetId) is not { } facet) return new(null, Rules.Gone);
        var index = facet.Levels.FindIndex(l => l.Id == request.Id);
        var current = index < 0 ? null : facet.Levels[index];
        if (request.Revision is { } revision && Rules.CheckChange(current, revision) is { } conflict)
            return new(null, conflict);

        var (name, nameError) = Rules.Translations(request.Name, design, "name", Rules.MaxNameLength);
        if (nameError is not null) return new(null, nameError);
        var (description, descriptionError) = Rules.Translations(request.Description, design, "description", Rules.MaxDescriptionLength);
        if (descriptionError is not null) return new(null, descriptionError);

        var sysName = current?.SysName;
        if (current is null || request.SysName is not null)
        {
            (sysName, var sysNameError) = Rules.Name(request.SysName);
            if (sysNameError is not null) return new(null, sysNameError);
            if (facet.Levels.Exists(l => l.Id != request.Id && Rules.SameName(l.SysName, sysName!)))
                return new(null, "This Facet already has a level with this SysName.");
        }
        if (IconCatalog.Check(request.Icon, request.Color) is { } iconError) return new(null, iconError);

        var level = new HierarchyLevel(
            request.Id, (current?.Revision ?? 0) + 1, sysName!, name!, description!, request.Icon, request.Color);
        var others = current is null ? facet.Levels : facet.Levels.RemoveAt(index);
        var position = request.Level is { } wanted ? Math.Clamp(wanted - 1, 0, others.Count)
            : current is null ? others.Count
            : index;

        return new(design with
        {
            Facets = design.Facets.Replace(facet, facet with { Levels = others.Insert(position, level) }),
        }, null);
    }

    public static Result<Design> Apply(Design design, DeleteLevel request)
    {
        var facet = design.Facets.Find(f => f.Id == request.FacetId);
        var current = facet?.Levels.Find(l => l.Id == request.Id);
        if (Rules.CheckChange(current, request.Revision) is { } conflict) return new(null, conflict);

        return new(design with
        {
            Facets = design.Facets.Replace(facet!, facet! with { Levels = facet.Levels.Remove(current!) }),
        }, null);
    }
}
