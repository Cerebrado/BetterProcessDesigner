using FacetDesigner.Features.Attributes;
using FacetDesigner.Features.Facets;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public sealed class SystemItemTests : IDisposable
{
    private const string Locked = "This comes with the Designer, so it can't be changed.";

    private readonly TempFolder _folder = new();
    private readonly Design _design;
    private readonly Facet _processes;
    private readonly FacetAttribute _systems;

    public SystemItemTests()
    {
        var applications = Facet("Applications") with { System = true };
        _systems = applications.Uses("Systems") with { System = true };
        _processes = Facet("Processes").Holding(_systems) with { System = true };
        _systems = _processes.Attributes[0];
        _design = Design.Empty().With(applications, _processes);
    }

    public void Dispose() => _folder.Dispose();

    private static SaveAttribute Edit(Facet facet, FacetAttribute a) =>
        new(facet.Id, a.Id, a.Revision, "General", a.Name, a.Description, a.DataType, a.Source, a.MultiCulture, a.Readonly, a.Searchable, SysName: a.SysName);

    [Fact]
    public void Design_without_files_is_empty()
    {
        var design = new DesignStore(_folder.Path).Current;

        Assert.Empty(design.Facets);
        Assert.Equal(["en"], design.Languages);
    }

    [Fact]
    public void System_facet_is_locked()
    {
        Assert.Equal(Locked, FacetHandlers.Apply(_design, new SaveFacet(_processes.Id, 1, En("Mine"))).Error);
        Assert.Equal(Locked, FacetHandlers.Apply(_design, new SaveFacet(_processes.Id, null, En("Mine"))).Error);
        Assert.Equal(Locked, FacetHandlers.Apply(_design, new DeleteFacet(_processes.Id, 1)).Error);
        Assert.Equal(Locked, FacetHandlers.Apply(_design, new SwitchFacet(_processes.Id, FacetSwitch.Versionable, false)).Error);
    }

    [Fact]
    public void System_attribute_is_locked()
    {
        Assert.Equal(Locked, AttributeHandlers.Apply(_design, Edit(_processes, _systems)).Error);
        Assert.Equal(Locked, AttributeHandlers.Apply(_design, Edit(_processes, _systems) with { Revision = null }).Error);
        Assert.Equal(Locked, AttributeHandlers.Apply(_design, new DeleteAttribute(_processes.Id, _systems.Id, 1)).Error);
    }

    [Fact]
    public void Own_attributes_of_a_system_facet_can_be_changed()
    {
        var own = _systems with { Id = Guid.CreateVersion7(), SysName = "Owner", Name = En("Owner") };

        var (added, error) = AttributeHandlers.Apply(_design, Edit(_processes, own) with { Revision = null });
        Assert.Null(error);
        Assert.False(added!.Facets[1].Attributes.Single(a => a.Id == own.Id).System);

        Assert.Null(AttributeHandlers.Apply(added, Edit(_processes, own) with { Name = En("Boss") }).Error);
        Assert.Null(AttributeHandlers.Apply(added, new DeleteAttribute(_processes.Id, own.Id, 1)).Error);
    }
}
