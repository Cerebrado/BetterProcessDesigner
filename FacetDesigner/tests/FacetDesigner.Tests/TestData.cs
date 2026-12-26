namespace FacetDesigner.Tests;

public sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("facet-designer-").FullName;

    public string File(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose()
    {
        if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
    }
}

public static class TestData
{
    public static Texts En(string text) => Texts.Empty.Add("en", text);

    public static Facet Facet(string name) =>
        new(Guid.CreateVersion7(), 1, name, En(name), false, false, false, [], [], [], []);

    public static Result<Design> Ok(Design design) => new(design, null);

    public static AttributeGroup Group(string name) => new(Guid.CreateVersion7(), 1, name, En(name));
}

public static class DesignExtensions
{
    /// <summary>An attribute that refers to another Facet.</summary>
    public static FacetAttribute Uses(this Facet target, string name) =>
        new(Guid.CreateVersion7(), 1, Guid.Empty, name, TestData.En(name), TestData.En(name), DataType.MultiSelectionEntity,
            new AttributeSource(target.Id, null), false, false, false);

    /// <summary>The Facet with these attributes, all in one group called General.</summary>
    public static Facet Holding(this Facet facet, params FacetAttribute[] attributes)
    {
        var group = TestData.Group("General");
        return facet with { Groups = [group], Attributes = [.. attributes.Select(a => a with { GroupId = group.Id })] };
    }

    public static Design With(this Design design, params Facet[] facets) => design with { Facets = [.. facets] };
}
