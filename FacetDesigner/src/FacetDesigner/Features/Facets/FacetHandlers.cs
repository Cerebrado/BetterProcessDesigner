using FacetDesigner.Domain;

namespace FacetDesigner.Features.Facets;

/// <param name="Revision">The revision being edited, or null to create the Facet.</param>
/// <param name="SysName">Required to create. Null keeps an existing Facet's.</param>
public sealed record SaveFacet(Guid Id, int? Revision, Texts Name, string? SysName = null);

/// <summary>Changes only the translations, which a System Facet allows too.</summary>
public sealed record TranslateFacet(Guid Id, int Revision, Texts Name);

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

        var (name, error) = Rules.Translations(request.Name, design, "name", Rules.MaxNameLength);
        if (error is not null) return new(null, error);

        var sysName = current?.SysName;
        if (current is null || request.SysName is not null)
        {
            (sysName, error) = Rules.Name(request.SysName);
            if (error is not null) return new(null, error);
            if (design.Facets.Exists(f => f.Id != request.Id && Rules.SameName(f.SysName, sysName!)))
                return new(null, "A Facet with this SysName already exists.");
        }

        var facet = current is null
            ? new Facet(request.Id, 1, sysName!, name!, false, false, false, [], [], [], [])
            : current with { SysName = sysName!, Name = name!, Revision = current.Revision + 1 };

        return new(design with
        {
            Facets = current is null ? design.Facets.Add(facet) : design.Facets.Replace(current, facet),
        }, null);
    }

    public static Result<Design> Apply(Design design, TranslateFacet request)
    {
        var current = design.Facets.Find(f => f.Id == request.Id);
        if (Rules.CheckTranslation(current, request.Revision) is { } conflict) return new(null, conflict);

        var (name, error) = Rules.Translations(request.Name, design, "name", Rules.MaxNameLength);
        if (error is not null) return new(null, error);

        var facet = current! with { Name = name!, Revision = current.Revision + 1 };
        return new(design with { Facets = design.Facets.Replace(current, facet) }, null);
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
            return new(null, $"{current!.SysName} can't be deleted, because it is used by {users}.");

        return new(design with { Facets = design.Facets.Remove(current!) }, null);
    }
}
