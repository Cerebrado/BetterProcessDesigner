using FacetDesigner.Features.Facets;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class FacetHandlerTests
{
    private const string Gone = "This no longer exists. Someone else deleted it.";
    private const string Changed = "Someone else changed this. Close the popup to see their change.";

    private static SaveFacet Edit(Facet f) => new(f.Id, f.Revision, f.Name);

    [Fact]
    public void Create_adds_a_facet()
    {
        var id = Guid.CreateVersion7();

        var (design, error) = FacetHandlers.Apply(Design.Empty(), new SaveFacet(id, null, En(" Processes ")));

        Assert.Null(error);
        var facet = Assert.Single(design!.Facets);
        Assert.Equal((id, 1, "Processes", false, false, false),
            (facet.Id, facet.Revision, facet.Name["en"], facet.HasHierarchy, facet.HasDiagram, facet.Versionable));
    }

    [Fact]
    public void Invalid_name_is_refused() =>
        Assert.Equal("Enter the name in English.",
            FacetHandlers.Apply(Design.Empty(), new SaveFacet(Guid.CreateVersion7(), null, En(" "))).Error);

    [Fact]
    public void Duplicate_name_is_refused_ignoring_case()
    {
        var design = Design.Empty().With(Facet("Processes"), Facet("Systems"));

        Assert.Equal("A Facet with this name already exists.",
            FacetHandlers.Apply(design, new SaveFacet(Guid.CreateVersion7(), null, En("processes"))).Error);
        Assert.Equal("A Facet with this name already exists.",
            FacetHandlers.Apply(design, Edit(design.Facets[1]) with { Name = En("PROCESSES") }).Error);
    }

    [Fact]
    public void Renaming_keeps_the_id_and_its_references()
    {
        var systems = Facet("Systems");
        var processes = Facet("Processes") with { Attributes = [systems.Uses("Systems")] };
        var design = Design.Empty().With(systems, processes);

        var (after, error) = FacetHandlers.Apply(design, Edit(systems) with { Name = En("Applications") });

        Assert.Null(error);
        Assert.Equal((systems.Id, 2, "Applications"), (after!.Facets[0].Id, after.Facets[0].Revision, after.Facets[0].Name["en"]));
        Assert.Equal(systems.Id, after.Facets[1].Attributes[0].Source!.FacetId);
    }

    [Fact]
    public void Changing_only_the_case_of_its_own_name_is_allowed()
    {
        var facet = Facet("processes");

        var (after, _) = FacetHandlers.Apply(Design.Empty().With(facet), Edit(facet) with { Name = En("Processes") });

        Assert.Equal("Processes", after!.Facets[0].Name["en"]);
    }

    [Fact]
    public void Switching_diagram_off_and_on_keeps_shapes()
    {
        var facet = Facet("Processes") with
        {
            HasDiagram = true,
            Shapes = [new Shape(Guid.CreateVersion7(), 1, En("Start"), ShapeType.Start, null, null, null)],
        };

        var off = FacetHandlers.Apply(Design.Empty().With(facet), new SwitchFacet(facet.Id, FacetSwitch.Diagram, false)).Value!;
        Assert.False(off.Facets[0].HasDiagram);
        var on = FacetHandlers.Apply(off, new SwitchFacet(facet.Id, FacetSwitch.Diagram, true)).Value!;

        Assert.Equal(facet.Shapes, on.Facets[0].Shapes);
    }

    [Fact]
    public void Deleting_a_facet_used_elsewhere_is_refused()
    {
        var applications = Facet("Applications");
        var processes = Facet("Processes") with { Attributes = [applications.Uses("Systems")] };

        var (_, error) = FacetHandlers.Apply(
            Design.Empty().With(applications, processes), new DeleteFacet(applications.Id, 1));

        Assert.Equal("Applications can't be deleted, because it is used by Processes.Systems.", error);
    }

    [Fact]
    public void Deleting_a_facet_that_only_uses_itself_works()
    {
        var processes = Facet("Processes");
        processes = processes with { Attributes = [processes.Uses("Parent")] };

        var (after, error) = FacetHandlers.Apply(Design.Empty().With(processes), new DeleteFacet(processes.Id, 1));

        Assert.Null(error);
        Assert.Empty(after!.Facets);
    }

    [Fact]
    public void Old_revision_is_refused()
    {
        var facet = Facet("Processes") with { Revision = 2 };
        var design = Design.Empty().With(facet);

        Assert.Equal(Changed, FacetHandlers.Apply(design, Edit(facet) with { Revision = 1, Name = En("Mine") }).Error);
        Assert.Equal(Changed, FacetHandlers.Apply(design, new DeleteFacet(facet.Id, 1)).Error);
    }

    [Fact]
    public void Editing_a_deleted_facet_is_refused()
    {
        var facet = Facet("Processes");

        Assert.Equal(Gone, FacetHandlers.Apply(Design.Empty(), Edit(facet)).Error);
        Assert.Equal(Gone, FacetHandlers.Apply(Design.Empty(), new DeleteFacet(facet.Id, 1)).Error);
    }

    [Theory]
    [InlineData(FacetSwitch.Hierarchy, true, false, false)]
    [InlineData(FacetSwitch.Diagram, false, true, false)]
    [InlineData(FacetSwitch.Versionable, false, false, true)]
    public void Switch_changes_only_itself(FacetSwitch which, bool hierarchy, bool diagram, bool versionable)
    {
        var facet = Facet("Processes");

        var after = FacetHandlers.Apply(Design.Empty().With(facet), new SwitchFacet(facet.Id, which, true)).Value!.Facets[0];

        Assert.Equal((2, hierarchy, diagram, versionable), (after.Revision, after.HasHierarchy, after.HasDiagram, after.Versionable));
    }

    [Fact]
    public void Renaming_keeps_the_switches()
    {
        var facet = Facet("Processes") with { HasHierarchy = true, Versionable = true };

        var after = FacetHandlers.Apply(Design.Empty().With(facet), Edit(facet) with { Name = En("Other") }).Value!.Facets[0];

        Assert.Equal((true, false, true), (after.HasHierarchy, after.HasDiagram, after.Versionable));
    }

    [Fact]
    public void Switching_a_deleted_facet_is_refused() =>
        Assert.Equal(Gone, FacetHandlers.Apply(Design.Empty(), new SwitchFacet(Guid.CreateVersion7(), FacetSwitch.Versionable, true)).Error);
}
