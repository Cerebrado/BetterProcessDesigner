using Bunit;
using FacetDesigner.Components.Pages;
using FacetDesigner.Features.AttributeGroups;
using FacetDesigner.Features.Attributes;
using FacetDesigner.Features.Facets;
using FacetDesigner.Features.Hierarchy;
using FacetDesigner.Features.Languages;
using FacetDesigner.Features.Shapes;
using FacetDesigner.Features.Versions;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public sealed class SysNameTests
{
    private static SaveFacet New(string? sysName) => new(Guid.CreateVersion7(), null, Texts.Empty, sysName);

    [Fact]
    public void A_new_item_needs_only_a_SysName()
    {
        var (design, error) = FacetHandlers.Apply(Design.Empty(), New(" Processes "));

        Assert.Null(error);
        var facet = Assert.Single(design!.Facets);
        Assert.Equal("Processes", facet.SysName);
        Assert.Empty(facet.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void A_new_item_without_SysName_is_refused(string? sysName) =>
        Assert.Equal("Enter a SysName.", FacetHandlers.Apply(Design.Empty(), New(sysName)).Error);

    [Fact]
    public void SysName_can_be_changed_but_stays_unique()
    {
        var facet = Facet("Processes");
        var design = Design.Empty().With(facet, Facet("Other"));

        var saved = FacetHandlers.Apply(design, new SaveFacet(facet.Id, 1, Texts.Empty, "PROCESSES")).Value!;

        Assert.Equal("PROCESSES", saved.Facets[0].SysName);
        Assert.Equal("A Facet with this SysName already exists.",
            FacetHandlers.Apply(design, new SaveFacet(facet.Id, 1, Texts.Empty, "other")).Error);
        Assert.Equal("Enter a SysName.", FacetHandlers.Apply(design, new SaveFacet(facet.Id, 1, Texts.Empty, " ")).Error);
    }

    [Fact]
    public void SysName_is_unique_without_regard_to_case()
    {
        var design = Design.Empty().With(Facet("Processes"));

        Assert.Equal("A Facet with this SysName already exists.", FacetHandlers.Apply(design, New("processes")).Error);
    }

    [Fact]
    public void Groups_attributes_levels_and_shapes_take_a_SysName()
    {
        var facet = Facet("P");
        var design = Design.Empty().With(facet);

        design = GroupHandlers.Apply(design, new AddGroup(facet.Id, Guid.CreateVersion7(), Texts.Empty, "Costs")).Value!;
        design = AttributeHandlers.Apply(design, new SaveAttribute(facet.Id, Guid.CreateVersion7(), null, "Money",
            Texts.Empty, Texts.Empty, DataType.Integer, null, false, false, false, SysName: "Price")).Value!;
        design = LevelHandlers.Apply(design, new SaveLevel(facet.Id, Guid.CreateVersion7(), null, null,
            Texts.Empty, Texts.Empty, null, null, "Area")).Value!;
        design = ShapeHandlers.Apply(design, new SaveShape(facet.Id, Guid.CreateVersion7(), null,
            Texts.Empty, ShapeType.Start, null, null, null, "Begin")).Value!;

        var saved = design.Facets[0];
        Assert.Equal(["Costs", "Money"], saved.Groups.Select(g => g.SysName));
        Assert.Empty(saved.Groups[1].Name); // a typed group gets no translation
        Assert.Equal("Price", saved.Attributes[0].SysName);
        Assert.Equal("Area", saved.Levels[0].SysName);
        Assert.Equal("Begin", saved.Shapes[0].SysName);
    }

    [Fact]
    public void System_items_can_be_translated_and_nothing_else()
    {
        var facet = Facet("P").Holding(Facet("Q").Uses("Owner") with { System = true }) with { System = true };
        facet = facet with { Groups = [facet.Groups[0] with { System = true }] };
        var design = Design.Empty().With(facet);
        var attribute = facet.Attributes[0];
        var group = facet.Groups[0];
        var name = En("Translated");

        design = FacetHandlers.Apply(design, new TranslateFacet(facet.Id, 1, name)).Value!;
        design = GroupHandlers.Apply(design, new TranslateGroup(facet.Id, group.Id, 1, name)).Value!;
        design = AttributeHandlers.Apply(design, new TranslateAttribute(facet.Id, attribute.Id, 1, name, name)).Value!;

        var saved = design.Facets[0];
        Assert.Equal(name, saved.Name);
        Assert.Equal(name, saved.Groups[0].Name);
        Assert.Equal(name, saved.Attributes[0].Description);
        Assert.Equal((true, true, true), (saved.System, saved.Groups[0].System, saved.Attributes[0].System));
        const string locked = "This comes with the Designer, so it can't be changed.";
        Assert.Equal(locked, GroupHandlers.Apply(design, new RenameGroup(facet.Id, group.Id, 2, name)).Error);
        Assert.Equal(locked, GroupHandlers.Apply(design, new DeleteGroup(facet.Id, group.Id, 2)).Error);
    }

    [Fact]
    public void Every_language_can_be_removed()
    {
        var design = Design.Empty() with { Languages = ["en", "es"] };

        design = LanguageHandlers.Apply(design, new RemoveLanguage("en")).Value!;

        Assert.Equal(["es"], design.Languages);
        Assert.Empty(LanguageHandlers.Apply(design, new RemoveLanguage("es")).Value!.Languages);
    }

    [Fact]
    public void SysName_and_group_System_are_published_and_read_back()
    {
        using var folder = new TempFolder();
        var facet = Facet("Processes").Holding(Facet("Q").Uses("Owner")) with { Name = Texts.Empty };
        facet = facet with
        {
            Groups = [facet.Groups[0] with { Name = Texts.Empty, System = true }],
            Attributes = [facet.Attributes[0] with { Name = Texts.Empty, Description = Texts.Empty }],
        };
        var json = DesignExporter.Export(Design.Empty().With(facet) with { Languages = ["es"] }, ExampleDesign.Version);
        File.WriteAllText(folder.File("InitialDesign.json"), json);

        var loaded = new DesignStore(folder.Path).Current;

        Assert.Equal(["es"], loaded.Languages); // English is not added
        Assert.Equal("Processes", loaded.Facets[0].SysName);
        Assert.True(loaded.Facets[0].Groups[0].System);
        Assert.Equal(json, DesignExporter.Export(loaded, ExampleDesign.Version));
    }

    [Theory]
    [InlineData("""{ "Cultures": [1033], "Facets": [ { "Id": "0193f1c2-0000-7000-8000-000000000021", "SysName": " ", "System": false, "Name": {}, "Hierarchy": false, "Diagram": false, "Versionable": false, "Hierarchies": [], "Shapes": [], "AttributeGroups": [] } ] }""")]
    public void A_file_with_an_empty_SysName_is_refused(string json)
    {
        using var folder = new TempFolder();
        File.WriteAllText(folder.File("InitialDesign.json"), json);

        Assert.Throws<InvalidDataException>(() => new DesignStore(folder.Path));
    }

    private static string ShippedDesign([System.Runtime.CompilerServices.CallerFilePath] string testFile = "") =>
        Path.Combine(Path.GetDirectoryName(testFile)!, "..", "..", "src", "FacetDesigner", "data", "InitialDesign.json");

    [Fact]
    public void Shipped_initial_design_has_System_items_and_the_User_facet()
    {
        using var folder = new TempFolder();
        File.Copy(ShippedDesign(), folder.File("InitialDesign.json"));

        var facets = new DesignStore(folder.Path).Current.Facets;

        Assert.Equal(["Processes", "Organization", "User"], facets.Select(f => f.SysName));
        Assert.All(facets, f => Assert.True(f.System && f.Groups.All(g => g.System) && f.Attributes.All(a => a.System)));
        Assert.All(facets.SelectMany(f => f.Attributes), a => Assert.Equal(a.Name["en"], a.SysName));
        var user = facets[2];
        Assert.Equal((false, false, false), (user.HasHierarchy, user.HasDiagram, user.Versionable));
        Assert.Equal("Details", Assert.Single(user.Groups).SysName);
        var email = Assert.Single(user.Attributes);
        Assert.Equal(("Email", DataType.Email, true, false, false), (email.SysName, email.DataType, email.Searchable, email.Readonly, email.MultiCulture));
        Assert.Equal("Email of the user", email.Description["en"]);
    }
}

public class SysNameScreenTests : UiTest
{
    [Fact]
    public void New_popup_asks_for_SysName_and_translations_are_optional()
    {
        Open<Home>();

        Click("New Facet");
        Field("SysName").Change("Processes");
        ClickInDialog("Save");

        DialogCloses();
        Eventually(() => Assert.Equal("Processes", Selected));
        Assert.Contains("(0/1)", Page);
    }

    [Fact]
    public async Task Edit_popup_can_change_the_SysName_the_grid_shows()
    {
        await Given(Facet("Processes") with { Name = En("Procedures") });
        Open<Home>();

        Assert.Equal("Processes", Selected);
        Assert.DoesNotContain("Procedures", Page);
        Click("Edit Processes");

        Assert.False(Field("SysName").HasAttribute("readonly"));
        Field("SysName").Change("Flows");
        ClickInDialog("Save");

        DialogCloses();
        Eventually(() => Assert.Equal("Flows", Selected));
    }

    [Fact]
    public async Task System_facet_name_can_be_translated_from_the_grid()
    {
        await Given(Facet("Processes") with { System = true, Name = Texts.Empty });
        Open<Home>();

        ClickTranslations("SysName", "Processes");
        Translation("SysName", "English")!.Change("Procedures");
        ClickInDialog("Save");

        DialogCloses();
        Assert.Equal("Procedures", Store.Current.Facets[0].Name["en"]);
    }
}
