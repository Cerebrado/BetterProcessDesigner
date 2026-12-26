using System.Collections.Immutable;
using FacetDesigner.Domain;

namespace FacetDesigner.Features.Ordering;

/// <summary>A row dropped on another takes its place. System items can be moved too.</summary>
public sealed record MoveFacet(Guid Id, Guid TargetId);

public sealed record MoveGroup(Guid FacetId, Guid Id, Guid TargetId);

public sealed record MoveAttribute(Guid FacetId, Guid Id, Guid TargetId);

public sealed record MoveLevel(Guid FacetId, Guid Id, Guid TargetId);

public sealed record MoveShape(Guid FacetId, Guid Id, Guid TargetId);

/// <summary>
/// An item's Order is its position in its list, so deleting or moving one renumbers the rest by itself.
/// </summary>
public static class OrderHandlers
{
    public static Result<Design> Apply(Design design, MoveFacet request) =>
        Move(design.Facets, request.Id, request.TargetId) is { } facets
            ? new(design with { Facets = facets }, null)
            : new(null, Rules.Gone);

    public static Result<Design> Apply(Design design, MoveGroup request) => InFacet(design, request.FacetId, facet =>
        Move(facet.Groups, request.Id, request.TargetId) is { } groups ? facet with { Groups = groups } : null);

    public static Result<Design> Apply(Design design, MoveAttribute request)
    {
        var attributes = design.Facets.Find(f => f.Id == request.FacetId)?.Attributes;
        var moved = attributes?.Find(a => a.Id == request.Id);
        var target = attributes?.Find(a => a.Id == request.TargetId);
        if (moved is not null && target is not null && moved.GroupId != target.GroupId)
            return new(null, "Attributes can only be reordered within their group.");

        return InFacet(design, request.FacetId, facet =>
            Move(facet.Attributes, request.Id, request.TargetId) is { } list ? facet with { Attributes = list } : null);
    }

    public static Result<Design> Apply(Design design, MoveLevel request) => InFacet(design, request.FacetId, facet =>
        Move(facet.Levels, request.Id, request.TargetId) is { } levels ? facet with { Levels = levels } : null);

    public static Result<Design> Apply(Design design, MoveShape request) => InFacet(design, request.FacetId, facet =>
        Move(facet.Shapes, request.Id, request.TargetId) is { } shapes ? facet with { Shapes = shapes } : null);

    private static Result<Design> InFacet(Design design, Guid facetId, Func<Facet, Facet?> change) =>
        design.Facets.Find(f => f.Id == facetId) is { } facet && change(facet) is { } changed
            ? new(design with { Facets = design.Facets.Replace(facet, changed) }, null)
            : new(null, Rules.Gone);

    // Null when either item is no longer there.
    private static ImmutableList<T>? Move<T>(ImmutableList<T> items, Guid id, Guid targetId) where T : class, IItem
    {
        var from = items.FindIndex(i => i.Id == id);
        var to = items.FindIndex(i => i.Id == targetId);
        return from < 0 || to < 0 ? null : items.RemoveAt(from).Insert(to, items[from]);
    }
}
