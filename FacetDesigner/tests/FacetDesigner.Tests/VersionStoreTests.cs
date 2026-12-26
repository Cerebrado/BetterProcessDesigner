using System.Text.Json.Nodes;
using FacetDesigner.Features.Versions;
using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public sealed class VersionStoreTests : IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly DesignStore _design;
    private readonly VersionStore _versions;
    private readonly Clock _clock = new();

    public VersionStoreTests()
    {
        _design = new DesignStore(_folder.Path);
        _versions = new VersionStore(_design, _clock);
    }

    public void Dispose() => _folder.Dispose();

    private Task<string?> Save() => _versions.SaveAsync(_design.Current.Revision);

    private async Task Given(params Facet[] facets) => Assert.Null(await _design.ApplyAsync(d => Ok(d.With(facets))));

    /// <summary>A second later each time it is asked.</summary>
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 26, 9, 5, 7, 8, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            var now = Now;
            Now = now.AddSeconds(1);
            return now;
        }
    }

    private string[] Files() => [.. Directory.GetFiles(_folder.Path, "design-*.json").Order(StringComparer.Ordinal)];

    private JsonNode Version(int number) => JsonNode.Parse(File.ReadAllText(Files()[number - 1]))!;

    [Fact]
    public async Task First_save_names_the_version_by_its_time()
    {
        Assert.Null(_versions.Latest);
        await Given(Facet("Processes"), Facet("Applications"));

        Assert.Null(await Save());

        Assert.Equal("2026.12.26-09.05.07.008", _versions.Latest);
        Assert.Equal(_folder.File("design-2026.12.26-09.05.07.008.json"), Assert.Single(Files()));
        Assert.Equal("2026.12.26-09.05.07.008", (string?)Version(1)["Version"]);
        Assert.Equal(2, Version(1)["Facets"]!.AsArray().Count);
    }

    [Fact]
    public async Task Second_save_leaves_the_first_file_unchanged()
    {
        await Given(Facet("Processes"));
        await Save();
        var first = await File.ReadAllBytesAsync(Files()[0], TestContext.Current.CancellationToken);
        await Given(Facet("Applications"));

        Assert.Null(await Save());

        Assert.Equal(first, await File.ReadAllBytesAsync(Files()[0], TestContext.Current.CancellationToken));
        Assert.Equal("Applications", (string?)Version(2)["Facets"]![0]!["Name"]!["1033"]);
    }

    [Fact]
    public async Task Nothing_to_save_right_after_saving()
    {
        await Given(Facet("Processes"));
        Assert.True(_versions.HasUnsavedChanges);
        await Save();

        Assert.False(_versions.HasUnsavedChanges);
        Assert.Equal("There is nothing to save.", await Save());

        var restarted = new VersionStore(new DesignStore(_folder.Path), _clock);
        Assert.Equal(_versions.Latest, restarted.Latest);
        Assert.False(restarted.HasUnsavedChanges);
    }

    [Fact]
    public async Task Undoing_a_change_leaves_nothing_to_save()
    {
        var facet = Facet("Processes");
        await Given(facet);
        await Save();

        await Given(facet with { Name = En("Other"), Revision = 2 });
        Assert.True(_versions.HasUnsavedChanges);
        await Given(facet with { Revision = 3 });

        Assert.False(_versions.HasUnsavedChanges);
    }

    [Fact]
    public async Task Empty_design_cannot_be_saved() =>
        Assert.Equal("The design has no Facets yet.", await Save());

    [Fact]
    public async Task Renamed_attribute_keeps_its_id()
    {
        var facet = Facet("Processes");
        var attribute = facet.Uses("Parent");
        var held = facet.Holding(attribute);
        await Given(held);
        await Save();
        await Given(held with { Attributes = [held.Attributes[0] with { Name = En("Owner") }] });
        await Save();

        JsonNode Attribute(int version) => Version(version)["Facets"]![0]!["AttributeGroups"]![0]!["Attributes"]![0]!;
        var (before, after) = (Attribute(1), Attribute(2));
        Assert.Equal((string?)before["Id"], (string?)after["Id"]);
        Assert.Equal("Owner", (string?)after["Name"]!["1033"]);
    }

    [Fact]
    public async Task Two_saves_at_once_create_one_version()
    {
        await Given(Facet("Processes"));

        var results = await Task.WhenAll(Task.Run(Save), Task.Run(Save));

        Assert.Equal([null, "There is nothing to save."], results.Order());
        Assert.Single(Files());
    }

    [Fact]
    public async Task Edit_during_confirmation_is_refused()
    {
        await Given(Facet("Processes"));
        var seen = _design.Current.Revision;
        await Given(Facet("Applications"));

        Assert.Equal("The design changed while you were confirming. Check it and save again.", await _versions.SaveAsync(seen));
        Assert.Null(_versions.Latest);
    }

    [Fact]
    public async Task Existing_file_is_never_overwritten()
    {
        await Given(Facet("Processes"));
        await Save();
        var first = _versions.Latest;
        var taken = _folder.File($"design-{_clock.Now:yyyy.MM.dd-HH.mm.ss.fff}.json");
        await File.WriteAllTextAsync(taken, "precious", TestContext.Current.CancellationToken);
        await Given(Facet("Applications"));

        Assert.StartsWith("The version could not be saved:", await Save());

        Assert.Equal("precious", await File.ReadAllTextAsync(taken, TestContext.Current.CancellationToken));
        Assert.Equal(first, _versions.Latest);
    }

    [Fact]
    public async Task Unwritable_folder_creates_no_version()
    {
        await Given(Facet("Processes"));
        Directory.Delete(_folder.Path, recursive: true);
        await File.WriteAllTextAsync(_folder.Path, "", TestContext.Current.CancellationToken);
        try
        {
            Assert.StartsWith("The version could not be saved:", await Save());
            Assert.Null(_versions.Latest);
            Assert.True(_versions.HasUnsavedChanges);
        }
        finally
        {
            File.Delete(_folder.Path);
        }
    }

    [Fact]
    public async Task Newest_name_is_the_latest_version()
    {
        await Given(Facet("Processes"));
        await Save();
        File.Copy(Files()[0], _folder.File("design-2027.01.01-00.00.00.000.json"));
        await File.WriteAllTextAsync(_folder.File("design-vNext.json"), "x", TestContext.Current.CancellationToken);

        Assert.Equal("2027.01.01-00.00.00.000", new VersionStore(new DesignStore(_folder.Path), _clock).Latest);
    }

    [Fact]
    public async Task Damaged_version_file_stops_startup_with_its_name()
    {
        await File.WriteAllTextAsync(_folder.File("design-2026.12.26-09.00.00.000.json"), "{oops", TestContext.Current.CancellationToken);

        var error = Assert.Throws<InvalidDataException>(() => new DesignStore(_folder.Path));

        Assert.Contains("design-2026.12.26-09.00.00.000.json", error.Message);
    }

    [Fact]
    public async Task Reopening_shows_the_latest_version_with_nothing_to_save()
    {
        var facet = Facet("Processes");
        var attribute = facet.Uses("Parent") with { System = true };
        await Given(facet.Holding(attribute) with { System = true });
        await Save();

        var store = new DesignStore(_folder.Path);
        var versions = new VersionStore(store, _clock);

        var loaded = Assert.Single(store.Current.Facets);
        Assert.True(loaded.System);
        Assert.True(Assert.Single(loaded.Attributes).System);
        Assert.False(versions.HasUnsavedChanges);
    }

    [Fact]
    public async Task Reopening_without_saving_loses_the_changes()
    {
        await Given(Facet("Processes"));
        await Save();
        await Given(Facet("Applications"));

        Assert.Equal("Processes", Assert.Single(new DesignStore(_folder.Path).Current.Facets).Name["en"]);
    }

    [Fact]
    public async Task Two_users_each_save_only_their_own_changes()
    {
        var theirs = new DesignStore(_folder.Path);
        var theirVersions = new VersionStore(theirs, _clock);
        await Given(Facet("Mine"));
        await theirs.ApplyAsync(d => Ok(d.With(Facet("Theirs"))));

        Assert.Null(await Save());
        Assert.Null(await theirVersions.SaveAsync(theirs.Current.Revision));

        Assert.Equal("Mine", (string?)Assert.Single(Version(1)["Facets"]!.AsArray())!["Name"]!["1033"]);
        Assert.Equal("Theirs", (string?)Assert.Single(Version(2)["Facets"]!.AsArray())!["Name"]!["1033"]);
    }

    [Fact]
    public async Task Changes_made_before_the_first_look_at_versions_are_unsaved()
    {
        await Given(Facet("Processes"));
        await Save();
        var store = new DesignStore(_folder.Path);
        await store.ApplyAsync(d => Ok(d.With(Facet("Other"))));

        Assert.True(new VersionStore(store, _clock).HasUnsavedChanges);
    }
}
