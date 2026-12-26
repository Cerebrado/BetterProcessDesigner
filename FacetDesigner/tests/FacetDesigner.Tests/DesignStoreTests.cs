using static FacetDesigner.Tests.TestData;

namespace FacetDesigner.Tests;

public sealed class DesignStoreTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private DesignStore Open() => new(_folder.Path);

    private static Task<string?> Add(DesignStore store, string facet) =>
        store.ApplyAsync(d => Ok(d with { Facets = d.Facets.Add(Facet(facet)) }));

    [Fact]
    public async Task Change_is_kept_in_memory_and_writes_no_file()
    {
        var store = Open();

        Assert.Null(await Add(store, "Processes"));

        Assert.Equal(("Processes", 1), (Assert.Single(store.Current.Facets).Name["en"], store.Current.Revision));
        Assert.Empty(Directory.GetFileSystemEntries(_folder.Path));
    }

    [Fact]
    public async Task Each_user_has_their_own_copy()
    {
        var (mine, theirs) = (Open(), Open());

        await Add(mine, "Processes");

        Assert.Empty(theirs.Current.Facets);
        Assert.Empty(Open().Current.Facets);
    }

    [Fact]
    public void A_draft_file_left_from_before_is_ignored()
    {
        File.WriteAllText(_folder.File("draft.json"), "{oops");

        Assert.Empty(Open().Current.Facets);
    }

    [Fact]
    public async Task Rejected_change_keeps_the_design_and_raises_no_event()
    {
        var store = Open();
        var before = store.Current;
        var events = 0;
        store.Changed += () => events++;

        Assert.Equal("No.", await store.ApplyAsync(_ => new(null, "No.")));

        Assert.Same(before, store.Current);
        Assert.Equal(0, events);
    }

    [Fact]
    public async Task Simultaneous_changes_are_all_kept()
    {
        var store = Open();

        await Task.WhenAll(Enumerable.Range(0, 50).Select(i => Task.Run(() => Add(store, $"F{i}"))));

        Assert.Equal(50, store.Current.Facets.Count);
        Assert.Equal(50, store.Current.Revision);
    }

    [Theory]
    [InlineData(null, null, "Enter a SysName.")]
    [InlineData("", null, "Enter a SysName.")]
    [InlineData("  ", null, "Enter a SysName.")]
    [InlineData(" A ", "A", null)]
    public void Name_rules(string? input, string? value, string? error) =>
        Assert.Equal(new Result<string>(value, error), Rules.Name(input));

    [Fact]
    public void Name_has_at_most_100_characters()
    {
        Assert.Null(Rules.Name(new string('a', 100)).Error);
        Assert.Equal("Use 100 characters or fewer.", Rules.Name(new string('a', 101)).Error);
    }
}
