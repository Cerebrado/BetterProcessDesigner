using FacetDesigner.Domain;

namespace FacetDesigner.Features.Facets;

/// <param name="Revision">The revision being edited, or null to create the Facet.</param>
public sealed record SaveFacet(Guid Id, int? Revision, Texts Name);

public enum FacetSwitch
{
    Hierarchy,
    Diagram,
    Versionable,
}

/// <summary>Turns one switch on or off. It has no revision, because it can't undo another change.</summary>
public sealed record SwitchFacet(Guid Id, FacetSwitch Switch, bool On);

public sealed record DeleteFacet(Guid Id, int Revision);

public static class FacetHandlers
{
    public static Result<Design> Apply(Design design, SaveFacet request)
    {
        var current = design.Facets.Find(f => f.Id == request.Id);
        if ((current is not null || request.Revision is not null) && Rules.CheckChange(current, request.Revision) is { } conflict)
            return new(null, conflict);

        var (name, error) = Rules.RequiredTexts(request.Name, design, "name", Rules.MaxNameLength);
        if (error is not null) return new(null, error);
        if (design.Facets.Exists(f => f.Id != request.Id && Rules.SameName(f.Name.InEnglish(), name!.InEnglish())))
            return new(null, "A Facet with this name already exists.");

        var facet = current is null
            ? new Facet(request.Id, 1, name!, false, false, false, [], [], [], [])
            : current with { Name = name!, Revision = current.Revision + 1 };

        return new(design with
        {
            Facets = current is null ? design.Facets.Add(facet) : design.Facets.Replace(current, facet),
        }, null);
    }

    public static Result<Design> Apply(Design design, SwitchFacet request)
    {
        var current = design.Facets.Find(f => f.Id == request.Id);
        if (Rules.CheckChange(current, null) is { } refusal) return new(null, refusal);

        var facet = request.Switch switch
        {
            FacetSwitch.Hierarchy => current! with { HasHierarchy = request.On },
            FacetSwitch.Diagram => current! with { HasDiagram = request.On },
            _ => current! with { Versionable = request.On },
        };
        facet = facet with { Revision = facet.Revision + 1 };
        return new(design with { Facets = design.Facets.Replace(current, facet) }, null);
    }

    public static Result<Design> Apply(Design design, DeleteFacet request)
    {
        var current = design.Facets.Find(f => f.Id == request.Id);
        if (Rules.CheckChange(current, request.Revision) is { } conflict) return new(null, conflict);

        var users = Rules.AttributeNames(design, (f, a) => f.Id != request.Id && a.Source?.FacetId == request.Id);
        if (users.Length > 0)
            return new(null, $"{current!.Name.InEnglish()} can't be deleted, because it is used by {users}.");

        return new(design with { Facets = design.Facets.Remove(current!) }, null);
    }
}
