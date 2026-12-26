using FacetDesigner.Features.Hierarchy;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class LevelHandlerTests
{
    private readonly Facet _facet;
    private readonly Design _design;

    public LevelHandlerTests()
    {
        _facet = Facet("Processes") with { HasHierarchy = true, Levels = [Level("A"), Level("B"), Level("C")] };
        _design = Design.Empty().With(_facet);
    }

    private static HierarchyLevel Level(string name) => new(Guid.CreateVersion7(), 1, En(name), En("About " + name), null, null);

    private SaveLevel New(string name) =>
        new(_facet.Id, Guid.CreateVersion7(), null, null, En(name), En("About " + name), null, null);

    private SaveLevel Edit(int index, int? level) => new(_facet.Id, _facet.Levels[index].Id, 1, level,
        _facet.Levels[index].Name, _facet.Levels[index].Description, null, null);

    private static string Names(Result<Design> result)
    {
        Assert.Null(result.Error);
        return string.Concat(result.Value!.Facets[0].Levels.Select(l => l.Name["en"]));
    }

    [Fact]
    public void New_level_goes_last()
    {
        var result = LevelHandlers.Apply(_design, New("D") with { Icon = "Person", Color = "#1976D2" });

        Assert.Equal("ABCD", Names(result));
        var level = result.Value!.Facets[0].Levels[3];
        Assert.Equal((1, "Person", "#1976D2"), (level.Revision, level.Icon, level.Color));
    }

    [Fact]
    public void Moving_c_to_the_top_gives_c_a_b()
    {
        var result = LevelHandlers.Apply(_design, Edit(2, level: 1));

        Assert.Equal("CAB", Names(result));
        Assert.Equal([2, 1, 1], result.Value!.Facets[0].Levels.Select(l => l.Revision));
    }

    [Theory]
    [InlineData(1, "ABC")]
    [InlineData(2, "BAC")]
    [InlineData(3, "BCA")]
    [InlineData(99, "BCA")]
    [InlineData(0, "ABC")]
    [InlineData(null, "ABC")]
    public void Moving_a_down(int? level, string expected) =>
        Assert.Equal(expected, Names(LevelHandlers.Apply(_design, Edit(0, level))));

    [Fact]
    public void Deleting_a_renumbers_b_and_c()
    {
        var result = LevelHandlers.Apply(_design, new DeleteLevel(_facet.Id, _facet.Levels[0].Id, 1));

        Assert.Equal("BC", Names(result));
        Assert.Equal(_facet.Levels.Skip(1).Select(l => l.Id), result.Value!.Facets[0].Levels.Select(l => l.Id));
    }

    [Fact]
    public void Name_and_description_are_required()
    {
        Assert.Equal("Enter the name in English.", LevelHandlers.Apply(_design, New("D") with { Name = Texts.Empty }).Error);
        Assert.Equal("Enter the description in English.",
            LevelHandlers.Apply(_design, New("D") with { Description = Texts.Empty }).Error);
        Assert.Equal("Unknown icon.", LevelHandlers.Apply(_design, New("D") with { Icon = "Nope" }).Error);
    }

    [Fact]
    public void Duplicate_name_is_refused_ignoring_case() =>
        Assert.Equal("This Facet already has a level with this name.", LevelHandlers.Apply(_design, New("a")).Error);

    [Fact]
    public void Old_revision_and_deleted_items_are_refused()
    {
        Assert.StartsWith("Someone else changed this.", LevelHandlers.Apply(_design, Edit(0, 1) with { Revision = 9 }).Error);
        Assert.StartsWith("Someone else changed this.",
            LevelHandlers.Apply(_design, new DeleteLevel(_facet.Id, _facet.Levels[0].Id, 9)).Error);
        Assert.StartsWith("This no longer exists.",
            LevelHandlers.Apply(_design.With(_facet with { Levels = [] }), Edit(0, 1)).Error);
        Assert.StartsWith("This no longer exists.", LevelHandlers.Apply(Design.Empty(), New("D")).Error);
    }
}
