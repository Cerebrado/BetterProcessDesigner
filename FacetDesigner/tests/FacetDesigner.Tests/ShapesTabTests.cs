using Bunit;
using FacetDesigner.Components.Shared;
using FacetDesigner.Features.Shapes;
using MudBlazor;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class ShapesTabTests : UiTest
{
    private readonly Facet _facet = Facet("Processes") with { HasDiagram = true };

    private async Task OpenTab(params Shape[] shapes)
    {
        await Given(_facet with { Shapes = [.. shapes] });
        Open<ShapesTab>(p => p.Add(t => t.FacetId, _facet.Id));
    }

    private async Task Choose<T>(T value)
    {
        _ = Dialog;
        var select = Screen.FindComponents<MudSelect<T>>().Single();
        await Screen.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(value));
    }

    private MudSelect<ShapeSubType?> SubType => Screen.FindComponents<MudSelect<ShapeSubType?>>().Single().Instance;

    [Fact]
    public async Task Task_offers_its_five_subtypes()
    {
        await OpenTab();
        Click("New shape");
        _ = Dialog;
        Assert.True(SubType.Disabled);

        await Choose<ShapeType?>(ShapeType.Task);

        Eventually(() => Assert.False(SubType.Disabled));
        Assert.Equal(["Task", "User", "Service", "BusinessRule", "Script"],
            Screen.FindComponent<ShapeDialog>().Instance.SubTypes.Select(s => s.ToString()));
    }

    [Fact]
    public async Task Changing_type_to_start_clears_the_subtype()
    {
        await OpenTab();
        Click("New shape");
        await Choose<ShapeType?>(ShapeType.Task);
        await Choose<ShapeSubType?>(ShapeSubType.User);

        await Choose<ShapeType?>(ShapeType.Start);

        Eventually(() => Assert.True(SubType.Disabled));
        Assert.Null(Screen.FindComponent<ShapeDialog>().Instance.SubType);
    }

    [Fact]
    public async Task New_shape_appears_with_its_icon_in_color()
    {
        await OpenTab();
        Click("New shape");
        Field("SysName").Change("Begin");
        await Choose<ShapeType?>(ShapeType.Start);
        var icon = Screen.FindComponent<IconColorField>().Instance;
        await Screen.InvokeAsync(() => icon.IconChanged.InvokeAsync("Person"));
        await Screen.InvokeAsync(() => icon.ColorChanged.InvokeAsync("#388E3C"));
        ClickInDialog("Save");

        DialogCloses();
        Eventually(() => Assert.Contains("Begin", Page));
        Assert.Contains("#388E3C", Screen.Find("#page td.item-icon").InnerHtml);
    }

    [Fact]
    public async Task Delete_after_confirming_removes_the_shape()
    {
        await OpenTab(new Shape(Guid.CreateVersion7(), 1, "Begin", En("Begin"), ShapeType.Start, null, null, null));

        Click("Delete Begin");
        ClickInDialog("Delete");

        Eventually(() => Assert.DoesNotContain("Begin", Page));
        Assert.Empty(Store.Current.Facets[0].Shapes);
    }

    [Fact]
    public async Task Icon_search_puts_the_exact_name_first()
    {
        await OpenTab();
        Click("New shape");
        _ = Dialog;

        var icons = await Search("person");

        Assert.Equal(["Person", "Person2"], icons.Take(2));
    }

    [Fact]
    public async Task Shape_can_be_translated_from_the_grid()
    {
        await OpenTab(new Shape(Guid.CreateVersion7(), 1, "Choice", En("Choice"), ShapeType.Gateway, ShapeSubType.Xor, "Person", null));
        await Store.ApplyAsync(d => Ok(d with { Languages = ["en", "es"] }));
        Eventually(() => Assert.Contains("(1/2)", Page));

        ClickTranslations("SysName", "Choice");
        Translation("SysName", "Spanish")!.Change("Opción");
        ClickInDialog("Save");

        DialogCloses();
        var shape = Store.Current.Facets[0].Shapes[0];
        Assert.Equal(En("Choice").Add("es", "Opción"), shape.Name);
        Assert.Equal((ShapeType.Gateway, ShapeSubType.Xor, "Person"), (shape.Type, shape.SubType!.Value, shape.Icon!));
    }
}
