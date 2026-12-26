using Bunit;
using FacetDesigner.Components.Layout;
using FacetDesigner.Features.Attributes;
using MudBlazor;
using MudBlazor.Extensions;
using System.Collections.Immutable;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public class AttributesTabTests : UiTest
{
    private readonly Facet _facet = Facet("Processes");

    private void OpenTab() => Open<AttributesTab>(p => p.Add(t => t.FacetId, _facet.Id));

    private async Task ChooseType(DataType type)
    {
        _ = Dialog;
        var select = Screen.FindComponents<MudSelect<DataType>>().Single();
        await Screen.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(type));
    }

    private string DialogText => Dialog.TextContent;

    private Facet Current => Store.Current.Facets[0];

    private string[] Names(string cells) => [.. Screen.FindAll($"#page td.{cells}").Select(c => c.TextContent.Split('(')[0].Trim())];

    private string SelectedGroup => Screen.Find("#page .group-list tr[aria-selected=true] button").TextContent.Trim();

    /// <summary>Gives the Facet these groups, each with the attributes named after it.</summary>
    private Task GivenGroups(params (string Group, string[] Attributes)[] groups)
    {
        var made = groups.Select(g => (Group: Group(g.Group), g.Attributes)).ToList();
        return Given(_facet with
        {
            Groups = [.. made.Select(g => g.Group)],
            Attributes = [.. made.SelectMany(g => g.Attributes.Select(a => _facet.Uses(a) with { GroupId = g.Group.Id }))],
        });
    }

    [Fact]
    public async Task New_attribute_appears_in_the_grid()
    {
        await Given(_facet);
        OpenTab();

        Click("New attribute");
        Field("Group").Input("General");
        Field("SysName").Change("Purpose");
        Field("Description").Change("Why it exists");
        ClickInDialog("Save");

        DialogCloses();
        Eventually(() => Assert.Contains("Purpose", Page));
        Assert.Equal("Why it exists", Store.Current.Facets[0].Attributes[0].Description["en"]);
    }

    [Fact]
    public async Task Value_type_offers_a_value_list()
    {
        await Given(_facet);
        OpenTab();
        Click("New attribute");

        await ChooseType(DataType.SingleSelectionValue);
        Eventually(() => Assert.Contains("Add value", DialogText));
        ClickInDialog("Add value");
        Field("Value 1").Change("Low");
        ClickInDialog("Add value");
        Field("Value 2").Change("High");
        ClickInDialog("Remove value 1");

        Eventually(() => Assert.Equal("High", Field("Value 1").GetAttribute("value")));
        Assert.DoesNotContain("Add below", DialogText);
    }

    [Fact]
    public async Task Tree_type_offers_nested_values()
    {
        await Given(_facet);
        OpenTab();
        Click("New attribute");
        Field("Group").Input("General");
        Field("SysName").Change("Region");
        Field("Description").Change("Where");

        await ChooseType(DataType.CascadingValues);
        Eventually(() => Assert.Contains("Add value", DialogText));
        ClickInDialog("Add value");
        Field("Value 1").Change("Europe");
        ClickInDialog("Add below value 1");
        Field("Value 1.1").Change("Spain");
        ClickInDialog("Save");

        DialogCloses();
        var europe = Assert.Single(Store.Current.Facets[0].Attributes[0].Source!.Values!);
        Assert.Equal(("Europe", "Spain"), (europe.Value, Assert.Single(europe.Children).Value));
    }

    [Fact]
    public async Task Facet_type_offers_a_facet_selector()
    {
        await Given(_facet, Facet("Applications"));
        OpenTab();
        Click("New attribute");

        await ChooseType(DataType.MultiSelectionEntity);

        Eventually(() => Assert.Single(Screen.FindComponents<MudSelect<Guid?>>()));
        Assert.DoesNotContain("Add value", DialogText);
    }

    [Fact]
    public async Task Cancelling_with_a_new_group_creates_nothing()
    {
        await Given(_facet);
        OpenTab();
        Click("New attribute");
        Field("Group").Input("General");
        ClickInDialog("Cancel");

        DialogCloses();
        Assert.Empty(Current.Groups);
    }

    [Fact]
    public async Task Groups_are_listed_in_their_order_and_only_the_selected_ones_attributes_are_shown()
    {
        await GivenGroups(("History", ["Z"]), ("Details", ["d", "C"]));

        OpenTab();

        Assert.Equal(["History", "Details"], Names("group-name"));
        Assert.Equal("History", SelectedGroup);
        Assert.Equal(["Z"], Names("item-name"));

        SelectRow("Details");

        Eventually(() => Assert.Equal(["d", "C"], Names("item-name")));
        Assert.Equal("Details", SelectedGroup);
    }

    [Fact]
    public async Task New_attribute_goes_to_the_selected_group()
    {
        await GivenGroups(("Details", []), ("History", []));
        OpenTab();
        SelectRow("History");

        Click("New attribute");
        Assert.Equal("History", Field("Group").GetAttribute("value"));
        Field("SysName").Change("Owner");
        Field("Description").Change("Who");
        ClickInDialog("Save");

        DialogCloses();
        Assert.Equal(Current.Groups[1].Id, Assert.Single(Current.Attributes).GroupId);
        Eventually(() => Assert.Equal(["Owner"], Names("item-name")));
    }

    [Fact]
    public async Task Moving_an_attribute_follows_it_to_its_group()
    {
        await GivenGroups(("Details", ["Parent"]), ("History", []));
        OpenTab();
        Click("Edit Parent");
        _ = Dialog;

        await ChooseGroup("History");
        ClickInDialog("Save");

        DialogCloses();
        Assert.Equal(Current.Groups[1].Id, Current.Attributes[0].GroupId);
        Eventually(() => Assert.Equal("History", SelectedGroup));
        Assert.Equal(["Parent"], Names("item-name"));
    }

    [Fact]
    public async Task New_group_is_listed_and_selected()
    {
        await GivenGroups(("Details", ["Parent"]));
        OpenTab();

        Click("New group");
        Field("SysName").Input("History");
        ClickInDialog("Save");

        DialogCloses();
        Eventually(() => Assert.Equal("History", SelectedGroup));
        Assert.Equal(["Details", "History"], Names("group-name"));
        Assert.Contains("This group has no attributes yet.", Page);
    }

    [Fact]
    public async Task Facet_without_groups_says_so()
    {
        await Given(_facet);

        OpenTab();

        Assert.Contains("This Facet has no groups yet.", Page);
        Assert.Contains("This Facet has no attributes yet.", Page);
    }

    [Fact]
    public async Task Existing_group_name_has_no_new_icon_and_is_refused()
    {
        await GivenGroups(("General", []));
        OpenTab();

        Click("New group");
        Assert.False(ShowsNewName);
        Field("SysName").Input("Gener");
        Eventually(() => Assert.True(ShowsNewName));
        Field("SysName").Input("general");
        Eventually(() => Assert.False(ShowsNewName));
        ClickInDialog("Save");

        Eventually(() => Assert.Contains("This Facet already has a group with this SysName.", DialogText));
    }

    [Fact]
    public async Task Deleting_a_group_says_how_many_attributes_go()
    {
        await GivenGroups(("Details", ["A", "B"]), ("History", ["C"]));
        OpenTab();

        Click("Delete group Details");
        Assert.Contains("Delete Details and its 2 attributes? This can't be undone.", DialogText);
        ClickInDialog("Delete");

        Eventually(() => Assert.Equal(["History"], Names("group-name")));
        Assert.Equal("C", Assert.Single(Current.Attributes).Name["en"]);
    }

    [Fact]
    public async Task Deleting_an_attribute_asks_first()
    {
        await Given(_facet.Holding(_facet.Uses("Parent")));
        OpenTab();

        Click("Delete Parent");
        ClickInDialog("Delete");

        Eventually(() => Assert.Empty(Store.Current.Facets[0].Attributes));
    }

    [Fact]
    public async Task Someone_else_editing_the_same_attribute_is_a_conflict()
    {
        await Given(_facet.Holding(_facet.Uses("Parent")));
        OpenTab();
        Click("Edit Parent");
        _ = Dialog;
        await Store.ApplyAsync(d => Ok(d.With(d.Facets[0] with
        {
            Attributes = [d.Facets[0].Attributes[0] with { Revision = 2, Name = En("Theirs") }],
        })));

        Field("SysName").Change("Mine");
        ClickInDialog("Save");

        Eventually(() => Assert.Contains("Someone else changed this.", DialogText));
        Assert.Equal("Theirs", Store.Current.Facets[0].Attributes[0].Name["en"]);
    }

    [Fact]
    public async Task Renaming_a_group_shows_in_the_list()
    {
        await GivenGroups(("General", ["Parent"]));
        OpenTab();

        Click("Edit group General");
        Field("SysName").Input("Basics");
        ClickInDialog("Save");

        DialogCloses();
        Eventually(() => Assert.Equal(["Basics"], Names("group-name")));
    }

    [Fact]
    public async Task Group_search_puts_the_exact_name_first()
    {
        await GivenGroups(("A cost", []), ("Cost", []));
        OpenTab();
        Click("New attribute");
        _ = Dialog;

        var groups = await Search("cost");

        Assert.Equal(["Cost", "A cost"], groups);
    }

    /// <summary>Gives a group and an attribute, in it or in another one, and opens the attribute.</summary>
    private async Task<AttributeGroup> GivenGroup(string name, bool used)
    {
        var (group, other) = (Group(name), Group("Zzz"));
        await Given(_facet with
        {
            Groups = used ? [group] : [group, other],
            Attributes = [_facet.Uses("Parent") with { GroupId = used ? group.Id : other.Id }],
        });
        OpenTab();
        if (!used) SelectRow("Zzz");
        Click("Edit Parent");
        _ = Dialog;
        return group;
    }

    private Task ChangeGroups(Func<ImmutableList<AttributeGroup>, ImmutableList<AttributeGroup>> change) =>
        Given(Current with { Groups = change(Current.Groups) });

    private Task ChooseGroup(string name) =>
        Screen.InvokeAsync(() => Screen.FindComponent<MudAutocomplete<string>>().Instance.SelectOptionAsync(name));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Group_translated_elsewhere_is_kept_and_not_created_again(bool alreadyUsed)
    {
        var group = await GivenGroup("General", alreadyUsed);
        if (!alreadyUsed) await ChooseGroup("General");
        await ChangeGroups(groups => groups.Replace(group, group with { Name = En("Basics"), Revision = 2 }));

        Field("SysName").Change("Owner");
        ClickInDialog("Save");

        DialogCloses();
        Assert.Single(Current.Groups, g => g.SysName == "General" && g.Name["en"] == "Basics");
        Assert.Equal(group.Id, Current.Attributes[0].GroupId);
    }

    [Fact]
    public async Task Chosen_group_deleted_elsewhere_is_not_brought_back()
    {
        var group = await GivenGroup("General", used: false);
        await ChooseGroup("General");
        await ChangeGroups(groups => groups.Remove(group));

        ClickInDialog("Save");

        Eventually(() => Assert.Contains("Someone else deleted the group General.", DialogText));
        Assert.Equal("Zzz", Assert.Single(Current.Groups).Name["en"]);
    }

    [Fact]
    public async Task Typing_a_new_group_offers_it_before_similar_ones()
    {
        await GivenGroup("Presales", used: false);

        Assert.Equal(["Sales", "Presales"], await Search(" Sales "));
        Assert.Equal(["Presales"], await Search("presales"));
        Assert.Equal(["Presales", "Zzz"], await Search(""));

        await ChooseGroup("Sales");
        ClickInDialog("Save");
        DialogCloses();
        Assert.Equal(["Presales", "Zzz", "Sales"], Current.Groups.Select(g => g.SysName));
    }

    [Fact]
    public async Task Escape_keeps_the_popup_and_what_was_typed()
    {
        await GivenGroup("General", used: false);

        Assert.False(Screen.FindComponent<MudDialogContainer>().Instance.GetState(x => x.Options).CloseOnEscapeKey);
    }

    [Fact]
    public async Task Long_description_is_refused_instead_of_cut()
    {
        await GivenGroup("General", used: false);
        var description = Field("Description");
        Assert.NotEqual("1000", description.GetAttribute("maxlength"));

        description.Change(new string('a', 1001));
        ClickInDialog("Save");

        Eventually(() => Assert.Contains("Use 1000 characters or fewer for the description.", DialogText));
    }

    [Theory]
    [InlineData(DataType.Integer)]
    [InlineData(DataType.Email)]
    public async Task Multiculture_is_shown_only_for_text_types(DataType other)
    {
        await Given(_facet);
        OpenTab();
        Click("New attribute");
        foreach (var type in new[] { DataType.Html, DataType.MultiLineText, DataType.SingleLineText })
        {
            await ChooseType(type);
            Eventually(() => Assert.Contains("MultiCulture", DialogText));
        }

        await ChooseType(other);

        Eventually(() => Assert.DoesNotContain("MultiCulture", DialogText));
        Assert.DoesNotContain("Add value", DialogText);
    }

    [Fact]
    public async Task Grid_shows_an_arrow_or_an_x()
    {
        await Given(_facet.Holding(_facet.Uses("Parent") with { Searchable = true }));

        OpenTab();

        Assert.Equal(["No", "No", "Yes"], Screen.FindAll("#page td.item-flag svg title").Select(t => t.TextContent));
        Assert.DoesNotContain("Yes", Screen.Find("#page td.item-name").TextContent);
    }

    private async Task GivenFullAttribute()
    {
        await Store.ApplyAsync(d => Ok(d with
        {
            Languages = ["en", "es", "de"],
            Facets = [_facet.Holding(_facet.Uses("Parent") with { Readonly = true, Searchable = true })],
        }));
        OpenTab();
    }

    [Fact]
    public async Task Translating_from_the_grid_changes_nothing_else()
    {
        await GivenFullAttribute();
        var before = Store.Current.Facets[0].Attributes[0];
        Assert.Contains("(1/3)", Page);

        ClickTranslations("Description", "Parent");
        Assert.Null(Translation("SysName", "English"));
        Translation("Description", "Spanish")!.Change("Padre");
        ClickInDialog("Save");

        DialogCloses();
        Eventually(() => Assert.Contains("(2/3)", Page));
        var after = Store.Current.Facets[0].Attributes[0];
        Assert.Equal(before.Description.Add("es", "Padre"), after.Description);
        Assert.Equal(before with { Name = after.Name, Description = after.Description, Revision = 2 }, after);
        Assert.Equal(before.Name, after.Name);
        Assert.Single(Current.Groups);
    }

    [Fact]
    public async Task Translating_something_changed_meanwhile_is_refused()
    {
        await GivenFullAttribute();
        ClickTranslations("SysName", "Parent");
        _ = Dialog;
        await Store.ApplyAsync(d => Ok(d.With(d.Facets[0] with
        {
            Attributes = [d.Facets[0].Attributes[0] with { Revision = 2, Name = En("Theirs") }],
        })));

        Translation("SysName", "Spanish")!.Change("Padre");
        ClickInDialog("Save");

        Eventually(() => Assert.Contains("Someone else changed this.", DialogText));
        Assert.Equal(En("Theirs"), Store.Current.Facets[0].Attributes[0].Name);
    }

    [Fact]
    public async Task Data_types_are_shown_with_readable_labels()
    {
        await Given(_facet.Holding(_facet.Uses("Parent")));
        OpenTab();
        Assert.Contains("Multiple Facet items", Page);
        Assert.DoesNotContain("MultiSelectionEntity", Page);

        Click("Edit Parent");
        _ = Dialog;
        var select = Screen.FindComponents<MudSelect<DataType>>().Single().Instance;
        Assert.Equal("Multiple Facet items", select.ToStringFunc!(DataType.MultiSelectionEntity));
        Assert.Contains("value=\"Multiple Facet items\"", Dialog.InnerHtml);
    }

    [Fact]
    public async Task Yes_is_a_green_check()
    {
        await Given(_facet.Holding(_facet.Uses("Parent") with { Searchable = true }));
        OpenTab();

        var icon = Screen.Find("#page svg.mud-success-text");
        Assert.Contains("M9 16.17", icon.InnerHtml);
    }

    [Fact]
    public async Task System_attribute_has_no_actions()
    {
        await Given(_facet.Holding(_facet.Uses("Parent") with { System = true }, _facet.Uses("Mine")));
        OpenTab();

        Assert.Empty(Screen.FindAll("tr").Single(r => r.QuerySelector("td.item-name")?.TextContent.Contains("Parent") == true).QuerySelector("td.actions")!.Children);
        ClickTranslations("Description", "Parent");
        Assert.False(Field("Description").HasAttribute("readonly"));
        ClickInDialog("Cancel");
        DialogCloses();
        Click("Edit Mine");
        _ = Dialog;
    }

    [Fact]
    public async Task Typing_a_group_that_does_not_exist_shows_the_new_icon()
    {
        await GivenGroup("General", used: true);
        Assert.False(ShowsNewName);

        Field("Group").Input("Gener");
        Eventually(() => Assert.True(ShowsNewName));

        Field("Group").Input("general");
        Eventually(() => Assert.False(ShowsNewName));
    }

    [Fact]
    public void Menu_leads_to_the_two_screens()
    {
        var layout = Context.Render<MainLayout>();

        Assert.Equal([("Facets", ""), ("Settings", "settings")],
            layout.FindAll("nav a").Select(a => (a.TextContent.Trim(), a.GetAttribute("href")!.TrimStart('/'))));
    }
}
