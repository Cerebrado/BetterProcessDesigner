using FacetDesigner.Domain;

namespace FacetDesigner.Features.AttributeGroups;

public sealed record AddGroup(Guid FacetId, Guid Id, Texts Name);

public sealed record RenameGroup(Guid FacetId, Guid Id, int Revision, Texts Name);

/// <summary>Deletes the group together with its attributes.</summary>
public sealed record DeleteGroup(Guid FacetId, Guid Id, int Revision);

public static class GroupHandlers
{
    public static Result<Design> Apply(Design design, AddGroup request)
    {
        if (design.Facets.Find(f => f.Id == request.FacetId) is not { } facet) return new(null, Rules.Gone);

        var (name, error) = UniqueName(design, facet, request.Id, request.Name);
        return error is not null
            ? new(null, error)
            : Replace(design, facet, facet with { Groups = facet.Groups.Add(new AttributeGroup(request.Id, 1, name!)) });
    }

    public static Result<Design> Apply(Design design, RenameGroup request)
    {
        var facet = design.Facets.Find(f => f.Id == request.FacetId);
        var current = facet?.Groups.Find(g => g.Id == request.Id);
        if (Rules.CheckChange(current, request.Revision) is { } conflict) return new(null, conflict);

        var (name, error) = UniqueName(design, facet!, request.Id, request.Name);
        if (error is not null) return new(null, error);

        var group = current! with { Name = name!, Revision = current.Revision + 1 };
        return Replace(design, facet!, facet! with { Groups = facet.Groups.Replace(current, group) });
    }

    public static Result<Design> Apply(Design design, DeleteGroup request)
    {
        var facet = design.Facets.Find(f => f.Id == request.FacetId);
        var current = facet?.Groups.Find(g => g.Id == request.Id);
        if (Rules.CheckChange(current, request.Revision) is { } conflict) return new(null, conflict);

        var locked = string.Join(", ",
            facet!.Attributes.Where(a => a.GroupId == request.Id && a.System).Select(a => a.Name.InEnglish()));
        if (locked.Length > 0)
            return new(null, $"{current!.Name.InEnglish()} can't be deleted, because it holds {locked}, which comes with the Designer.");

        return Replace(design, facet, facet with
        {
            Groups = facet.Groups.Remove(current!),
            Attributes = facet.Attributes.RemoveAll(a => a.GroupId == request.Id),
        });
    }

    private static Result<Design> Replace(Design design, Facet before, Facet after) =>
        new(design with { Facets = design.Facets.Replace(before, after) }, null);

    private static Result<Texts> UniqueName(Design design, Facet facet, Guid id, Texts input)
    {
        var (name, error) = Rules.RequiredTexts(input, design, "name", Rules.MaxNameLength);
        return error is null && facet.Groups.Exists(g => g.Id != id && Rules.SameName(g.Name.InEnglish(), name!.InEnglish()))
            ? new(null, "This Facet already has a group with this name.")
            : new(name, error);
    }
}
