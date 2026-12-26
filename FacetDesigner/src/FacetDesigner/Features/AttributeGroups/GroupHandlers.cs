using FacetDesigner.Domain;

namespace FacetDesigner.Features.AttributeGroups;

public sealed record AddGroup(Guid FacetId, Guid Id, Texts Name, string? SysName = null);

/// <summary>Changes only the translations, which a System group allows too.</summary>
public sealed record TranslateGroup(Guid FacetId, Guid Id, int Revision, Texts Name);

public sealed record RenameGroup(Guid FacetId, Guid Id, int Revision, Texts Name, string? SysName = null);

/// <summary>Deletes the group together with its attributes.</summary>
public sealed record DeleteGroup(Guid FacetId, Guid Id, int Revision);

public static class GroupHandlers
{
    public static Result<Design> Apply(Design design, AddGroup request)
    {
        if (design.Facets.Find(f => f.Id == request.FacetId) is not { } facet) return new(null, Rules.Gone);

        var (name, error) = Rules.Translations(request.Name, design, "name", Rules.MaxNameLength);
        if (error is not null) return new(null, error);
        var (sysName, sysNameError) = Rules.Name(request.SysName);
        if (sysNameError is not null) return new(null, sysNameError);
        if (facet.Groups.Exists(g => Rules.SameName(g.SysName, sysName!)))
            return new(null, "This Facet already has a group with this SysName.");

        var group = new AttributeGroup(request.Id, 1, sysName!, name!);
        return Replace(design, facet, facet with { Groups = facet.Groups.Add(group) });
    }

    public static Result<Design> Apply(Design design, TranslateGroup request)
    {
        var facet = design.Facets.Find(f => f.Id == request.FacetId);
        var current = facet?.Groups.Find(g => g.Id == request.Id);
        if (Rules.CheckTranslation(current, request.Revision) is { } conflict) return new(null, conflict);
        return Translated(design, facet!, current!, request.Name);
    }

    public static Result<Design> Apply(Design design, RenameGroup request)
    {
        var facet = design.Facets.Find(f => f.Id == request.FacetId);
        var current = facet?.Groups.Find(g => g.Id == request.Id);
        if (Rules.CheckChange(current, request.Revision) is { } conflict) return new(null, conflict);

        var renamed = current!;
        if (request.SysName is not null)
        {
            var (sysName, error) = Rules.Name(request.SysName);
            if (error is not null) return new(null, error);
            if (facet!.Groups.Exists(g => g.Id != request.Id && Rules.SameName(g.SysName, sysName!)))
                return new(null, "This Facet already has a group with this SysName.");
            renamed = current! with { SysName = sysName! };
        }

        return Translated(design, facet!, current!, request.Name, renamed);
    }

    public static Result<Design> Apply(Design design, DeleteGroup request)
    {
        var facet = design.Facets.Find(f => f.Id == request.FacetId);
        var current = facet?.Groups.Find(g => g.Id == request.Id);
        if (Rules.CheckChange(current, request.Revision) is { } conflict) return new(null, conflict);

        var locked = string.Join(", ",
            facet!.Attributes.Where(a => a.GroupId == request.Id && a.System).Select(a => a.SysName));
        if (locked.Length > 0)
            return new(null, $"{current!.SysName} can't be deleted, because it holds {locked}, which comes with the Designer.");

        return Replace(design, facet, facet with
        {
            Groups = facet.Groups.Remove(current!),
            Attributes = facet.Attributes.RemoveAll(a => a.GroupId == request.Id),
        });
    }

    private static Result<Design> Replace(Design design, Facet before, Facet after) =>
        new(design with { Facets = design.Facets.Replace(before, after) }, null);

    private static Result<Design> Translated(
        Design design, Facet facet, AttributeGroup current, Texts input, AttributeGroup? renamed = null)
    {
        var (name, error) = Rules.Translations(input, design, "name", Rules.MaxNameLength);
        if (error is not null) return new(null, error);

        var group = (renamed ?? current) with { Name = name!, Revision = current.Revision + 1 };
        return Replace(design, facet, facet with { Groups = facet.Groups.Replace(current, group) });
    }
}
