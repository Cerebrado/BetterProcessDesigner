using FacetDesigner.Features.Shapes;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class ShapeHandlerTests
{
    private readonly Facet _facet = Facet("Processes") with { HasDiagram = true };
    private readonly Design _design;

    public ShapeHandlerTests() => _design = Design.Empty().With(_facet);

    private SaveShape New(string name, ShapeType? type, ShapeSubType? subType = null) =>
        new(_facet.Id, Guid.CreateVersion7(), null, En(name), type, subType, null, null);

    private static Design Must(Result<Design> result)
    {
        Assert.Null(result.Error);
        return result.Value!;
    }

    [Fact]
    public void Create_adds_a_shape()
    {
        var request = New(" User task ", ShapeType.Task, ShapeSubType.User) with { Icon = "Person", Color = "#388E3C" };

        var design = Must(ShapeHandlers.Apply(_design, request));

        var shape = Assert.Single(design.Facets[0].Shapes);
        Assert.Equal((request.Id, 1, "User task", ShapeType.Task, ShapeSubType.User),
            (shape.Id, shape.Revision, shape.Name["en"], shape.Type, shape.SubType));
        Assert.Equal(("Person", "#388E3C"), (shape.Icon, shape.Color));
        Assert.Equal(_facet.Revision, design.Facets[0].Revision);
    }

    [Fact]
    public void Name_type_icon_and_color_are_checked()
    {
        Assert.Equal("Enter the name in English.", ShapeHandlers.Apply(_design, New(" ", ShapeType.Start)).Error);
        Assert.Equal("Choose a type.", ShapeHandlers.Apply(_design, New("A", null)).Error);
        Assert.Equal("Unknown icon.", ShapeHandlers.Apply(_design, New("A", ShapeType.Start) with { Icon = "Nope" }).Error);
    }

    [Fact]
    public void Gateway_needs_one_of_its_own_subtypes()
    {
        Assert.Equal("Choose a subtype.", ShapeHandlers.Apply(_design, New("A", ShapeType.Gateway)).Error);
        Assert.Equal("Choose a subtype.", ShapeHandlers.Apply(_design, New("A", ShapeType.Gateway, ShapeSubType.User)).Error);
        Must(ShapeHandlers.Apply(_design, New("A", ShapeType.Gateway, ShapeSubType.Xor)));
    }

    [Fact]
    public void Changing_type_to_start_clears_the_subtype()
    {
        var request = New("A", ShapeType.Task, ShapeSubType.User);
        var design = Must(ShapeHandlers.Apply(_design, request));

        design = Must(ShapeHandlers.Apply(design, request with { Revision = 1, Type = ShapeType.Start }));

        Assert.Equal((2, ShapeType.Start, null), (design.Facets[0].Shapes[0].Revision,
            design.Facets[0].Shapes[0].Type, design.Facets[0].Shapes[0].SubType));
    }

    [Fact]
    public void Duplicate_name_is_refused_ignoring_case()
    {
        var design = Must(ShapeHandlers.Apply(_design, New("Start", ShapeType.Start)));

        Assert.Equal("This Facet already has a shape with this name.",
            ShapeHandlers.Apply(design, New("start", ShapeType.End)).Error);
    }

    [Fact]
    public void Delete_removes_only_that_shape()
    {
        var first = New("A", ShapeType.Start);
        var design = Must(ShapeHandlers.Apply(Must(ShapeHandlers.Apply(_design, first)), New("B", ShapeType.End)));

        design = Must(ShapeHandlers.Apply(design, new DeleteShape(_facet.Id, first.Id, 1)));

        Assert.Equal("B", Assert.Single(design.Facets[0].Shapes).Name["en"]);
    }

    [Fact]
    public void Old_revision_and_deleted_items_are_refused()
    {
        var request = New("A", ShapeType.Start);
        var design = Must(ShapeHandlers.Apply(_design, request));

        Assert.StartsWith("Someone else changed this.", ShapeHandlers.Apply(design, request with { Revision = 9 }).Error);
        Assert.StartsWith("Someone else changed this.", ShapeHandlers.Apply(design, new DeleteShape(_facet.Id, request.Id, 9)).Error);
        Assert.StartsWith("This no longer exists.", ShapeHandlers.Apply(_design, request with { Revision = 1 }).Error);
        Assert.StartsWith("This no longer exists.", ShapeHandlers.Apply(Design.Empty(), request).Error);
    }
}
