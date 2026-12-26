using FacetDesigner.Components.Shared;
using FacetDesigner.Domain;

namespace FacetDesigner.Features.Shapes;

/// <param name="Revision">The revision being edited, or null to create the shape.</param>
public sealed record SaveShape(
    Guid FacetId, Guid Id, int? Revision, Texts Name, ShapeType? Type, ShapeSubType? SubType, string? Icon, string? Color,
    string? SysName = null);

public sealed record DeleteShape(Guid FacetId, Guid Id, int Revision);

public static class ShapeHandlers
{
    public static Result<Design> Apply(Design design, SaveShape request)
    {
        if (design.Facets.Find(f => f.Id == request.FacetId) is not { } facet) return new(null, Rules.Gone);
        var current = facet.Shapes.Find(s => s.Id == request.Id);
        if (request.Revision is { } revision && Rules.CheckChange(current, revision) is { } conflict)
            return new(null, conflict);

        var (name, error) = Rules.Translations(request.Name, design, "name", Rules.MaxNameLength);
        if (error is not null) return new(null, error);
        var sysName = current?.SysName;
        if (current is null || request.SysName is not null)
        {
            (sysName, var sysNameError) = Rules.Name(request.SysName);
            if (sysNameError is not null) return new(null, sysNameError);
            if (facet.Shapes.Exists(s => s.Id != request.Id && Rules.SameName(s.SysName, sysName!)))
                return new(null, "This Facet already has a shape with this SysName.");
        }

        if (request.Type is not { } type) return new(null, "Choose a type.");
        var subTypes = ShapeTypes.SubTypesOf(type);
        ShapeSubType? subType = subTypes.Count == 0 ? null : request.SubType;
        if (subTypes.Count > 0 && (subType is null || !subTypes.Contains(subType.Value)))
            return new(null, "Choose a subtype.");

        if (IconCatalog.Check(request.Icon, request.Color) is { } iconError) return new(null, iconError);

        var shape = new Shape(request.Id, (current?.Revision ?? 0) + 1, sysName!, name!, type, subType, request.Icon, request.Color);
        return new(design with
        {
            Facets = design.Facets.Replace(facet, facet with
            {
                Shapes = current is null ? facet.Shapes.Add(shape) : facet.Shapes.Replace(current, shape),
            }),
        }, null);
    }

    public static Result<Design> Apply(Design design, DeleteShape request)
    {
        var facet = design.Facets.Find(f => f.Id == request.FacetId);
        var current = facet?.Shapes.Find(s => s.Id == request.Id);
        if (Rules.CheckChange(current, request.Revision) is { } conflict) return new(null, conflict);

        return new(design with
        {
            Facets = design.Facets.Replace(facet!, facet! with { Shapes = facet.Shapes.Remove(current!) }),
        }, null);
    }
}
