using System.Collections.Immutable;
using FacetDesigner.Domain;

namespace FacetDesigner.Features.Attributes;

/// <param name="Revision">The revision being edited, or null to create the attribute.</param>
/// <param name="GroupName">The SysName of an existing group or of a new one. Required.</param>
/// <param name="GroupId">The existing group the user saw under that name, or null when the name is new.</param>
public sealed record SaveAttribute(
    Guid FacetId,
    Guid Id,
    int? Revision,
    string? GroupName,
    Texts Name,
    Texts Description,
    DataType DataType,
    AttributeSource? Source,
    bool MultiCulture,
    bool Readonly,
    bool Searchable,
    Guid? GroupId = null,
    string? SysName = null);

/// <summary>Changes only the translations, which a System attribute allows too.</summary>
public sealed record TranslateAttribute(Guid FacetId, Guid Id, int Revision, Texts Name, Texts Description);

public sealed record DeleteAttribute(Guid FacetId, Guid Id, int Revision);

public static class AttributeHandlers
{
    public static Result<Design> Apply(Design design, SaveAttribute request)
    {
        if (design.Facets.Find(f => f.Id == request.FacetId) is not { } facet) return new(null, Rules.Gone);
        var current = facet.Attributes.Find(a => a.Id == request.Id);
        if ((current is not null || request.Revision is not null) && Rules.CheckChange(current, request.Revision) is { } conflict)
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
            if (facet.Attributes.Exists(a => a.Id != request.Id && Rules.SameName(a.SysName, sysName!)))
                return new(null, "This Facet already has an attribute with this SysName.");
        }

        var (source, sourceError) = Source(design, request);
        if (sourceError is not null) return new(null, sourceError);

        if (string.IsNullOrWhiteSpace(request.GroupName)) return new(null, "Choose or type a group.");
        var (groupName, groupError) = Rules.Name(request.GroupName);
        if (groupError is not null) return new(null, groupError);

        var groups = facet.Groups;
        var group = request.GroupId is { } id
            ? groups.Find(g => g.Id == id)
            : groups.Find(g => Rules.SameName(g.SysName, groupName!));
        if (group is null && request.GroupId is not null)
            return new(null, $"Someone else deleted the group {groupName}. Choose another group.");
        if (group is null)
        {
            group = new AttributeGroup(Guid.CreateVersion7(), 1, groupName!, Texts.Empty);
            groups = groups.Add(group);
        }

        var attribute = new FacetAttribute(
            request.Id,
            (current?.Revision ?? 0) + 1,
            group.Id,
            sysName!,
            name!,
            description!,
            request.DataType,
            source,
            request.MultiCulture && DataTypes.CanBeMultiCulture(request.DataType),
            request.Readonly,
            request.Searchable);

        return new(design with
        {
            Facets = design.Facets.Replace(facet, facet with
            {
                Groups = groups,
                Attributes = current is null
                    ? facet.Attributes.Add(attribute)
                    : current.GroupId == group.Id
                        ? facet.Attributes.Replace(current, attribute)
                        : facet.Attributes.Remove(current).Add(attribute),
            }),
        }, null);
    }

    public static Result<Design> Apply(Design design, TranslateAttribute request)
    {
        var facet = design.Facets.Find(f => f.Id == request.FacetId);
        var current = facet?.Attributes.Find(a => a.Id == request.Id);
        if (Rules.CheckTranslation(current, request.Revision) is { } conflict) return new(null, conflict);

        var (name, nameError) = Rules.Translations(request.Name, design, "name", Rules.MaxNameLength);
        if (nameError is not null) return new(null, nameError);
        var (description, descriptionError) = Rules.Translations(request.Description, design, "description", Rules.MaxDescriptionLength);
        if (descriptionError is not null) return new(null, descriptionError);

        var attribute = current! with { Name = name!, Description = description!, Revision = current.Revision + 1 };
        return new(design with
        {
            Facets = design.Facets.Replace(facet!, facet! with { Attributes = facet.Attributes.Replace(current, attribute) }),
        }, null);
    }

    public static Result<Design> Apply(Design design, DeleteAttribute request)
    {
        var facet = design.Facets.Find(f => f.Id == request.FacetId);
        var current = facet?.Attributes.Find(a => a.Id == request.Id);
        if (Rules.CheckChange(current, request.Revision) is { } conflict) return new(null, conflict);

        return new(design with
        {
            Facets = design.Facets.Replace(facet!, facet! with { Attributes = facet.Attributes.Remove(current!) }),
        }, null);
    }

    // Keeps only what the type uses, so changing the type clears the rest.
    private static Result<AttributeSource> Source(Design design, SaveAttribute request)
    {
        var kind = DataTypes.SourceOf(request.DataType);
        switch (kind)
        {
            case SourceKind.None:
                return new(null, null);

            case SourceKind.Facet:
                return design.Facets.Exists(f => f.Id == request.Source?.FacetId)
                    ? new(new AttributeSource(request.Source!.FacetId, null), null)
                    : new(null, "Choose a Facet.");

            default:
                var (values, error) = Values(request.Source?.Values ?? [], nested: kind == SourceKind.Tree);
                if (error is not null) return new(null, error);
                return values!.IsEmpty
                    ? new(null, "Add at least one value.")
                    : new(new AttributeSource(null, values), null);
        }
    }

    private static Result<ImmutableList<SourceValue>> Values(ImmutableList<SourceValue> input, bool nested)
    {
        var values = ImmutableList<SourceValue>.Empty;
        foreach (var item in input)
        {
            var (children, error) = nested ? Values(item.Children, nested) : new([], null);
            if (error is not null) return new(null, error);

            var value = item.Value.Trim();
            if (value.Length == 0)
            {
                if (children!.IsEmpty) continue;
                return new(null, "Enter a value for every branch.");
            }

            if (values.Exists(v => Rules.SameName(v.Value, value)))
                return new(null, $"The value {value} is in the list twice.");
            values = values.Add(new SourceValue(value, children!));
        }

        return new(values, null);
    }
}
