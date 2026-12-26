// Text in several languages: language code → text.
global using Texts = System.Collections.Immutable.ImmutableSortedDictionary<string, string>;

using System.Collections.Immutable;

namespace FacetDesigner.Domain;

public interface IItem
{
    Guid Id { get; }

    /// <summary>Goes up by one with each change, so a popup can tell that someone else changed the item.</summary>
    int Revision { get; }

    /// <summary>The name the program uses. It is set when the item is created and never changes.</summary>
    string SysName { get; }

    /// <summary>True for an item that comes with the Designer. Users can only translate it.</summary>
    bool System => false;
}

/// <summary>The whole design. It never changes in place: handlers return a new one.</summary>
public sealed record Design(
    int Revision,
    ImmutableList<string> Languages,
    ImmutableList<Facet> Facets)
{
    public static Design Empty() => new(0, [LanguageCatalog.English], []);
}

/// <summary>Groups some of one Facet's attributes.</summary>
public sealed record AttributeGroup(Guid Id, int Revision, string SysName, Texts Name, bool System = false) : IItem;

public sealed record Facet(
    Guid Id,
    int Revision,
    string SysName,
    Texts Name,
    bool HasHierarchy,
    bool HasDiagram,
    bool Versionable,
    ImmutableList<AttributeGroup> Groups,
    ImmutableList<FacetAttribute> Attributes,
    ImmutableList<HierarchyLevel> Levels,
    ImmutableList<Shape> Shapes,
    bool System = false) : IItem;

public sealed record FacetAttribute(
    Guid Id,
    int Revision,
    Guid GroupId,
    string SysName,
    Texts Name,
    Texts Description,
    DataType DataType,
    AttributeSource? Source,
    bool MultiCulture,
    bool Readonly,
    bool Searchable,
    bool System = false) : IItem;

/// <summary>Where a selection attribute gets its options: another Facet, or a list or tree of values.</summary>
public sealed record AttributeSource(Guid? FacetId, ImmutableList<SourceValue>? Values);

public sealed record SourceValue(string Value, ImmutableList<SourceValue> Children);

/// <summary>The level number is the position in <see cref="Facet.Levels"/>, starting at 1.</summary>
public sealed record HierarchyLevel(
    Guid Id, int Revision, string SysName, Texts Name, Texts Description, string? Icon, string? Color) : IItem;

public sealed record Shape(
    Guid Id, int Revision, string SysName, Texts Name, ShapeType Type, ShapeSubType? SubType, string? Icon, string? Color) : IItem;
