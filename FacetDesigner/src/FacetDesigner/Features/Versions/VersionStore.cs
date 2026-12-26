using System.Globalization;
using FacetDesigner.Domain;
using FacetDesigner.Storage;

namespace FacetDesigner.Features.Versions;

/// <summary>Turns one user's copy of the design into version files, named by their time, that never change afterwards.</summary>
public sealed class VersionStore
{
    private sealed record Saved(string Version, string Text, bool Draft);

    private readonly DesignStore _store;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _lock = new(1);
    private volatile Saved? _latest;
    private volatile Tuple<Design, Saved?, bool>? _comparison;
    private volatile bool _draft;

    public VersionStore(DesignStore store, TimeProvider time)
    {
        _store = store;
        _time = time;
        _latest = store.LoadedVersion is { } version
            ? new Saved(version, DesignExporter.Export(store.Loaded, version), store.LoadedIsDraft)
            : null;
        _draft = store.LoadedIsDraft;
    }

    /// <summary>The version the copy was read from or saved as last, or null when there is none.</summary>
    public string? Latest => _latest?.Version;

    /// <summary>The file the copy was read from or saved as last, or null when there is none.</summary>
    public string? FileName => _latest is { } latest
        ? DesignFiles.NameOf(latest.Version, latest.Draft)
        : _store.LoadedFile;

    /// <summary>Whether the next save writes a draft. It starts as the file that was read.</summary>
    public bool Draft
    {
        get => _draft;
        set
        {
            if (_draft == value) return;
            _draft = value;
            Changed?.Invoke();
        }
    }

    public bool HasUnsavedChanges => ChangesDraft || Differs(_store.Current, _latest);

    // Saving would turn a draft into a final version, or the other way round.
    private bool ChangesDraft => _latest is { } latest && latest.Draft != _draft;

    /// <summary>
    /// Whether closing the page would lose something. Unlike <see cref="HasUnsavedChanges"/>, this is false for an
    /// initial design that has no version yet and was not edited.
    /// </summary>
    public bool HasUnsavedEdits => _latest is null
        ? _draft || DesignExporter.Export(_store.Current, "") != DesignExporter.Export(_store.Loaded, "")
        : HasUnsavedChanges;

    /// <summary>Raised after a version is saved, and when <see cref="Draft"/> is switched.</summary>
    public event Action? Changed;

    /// <param name="expectedRevision">The design's revision when the user was asked to confirm.</param>
    /// <returns>Null, or a message for the user.</returns>
    public async Task<string?> SaveAsync(int expectedRevision)
    {
        string? warning = null;
        await _lock.WaitAsync();
        try
        {
            var design = _store.Current;
            if (design.Facets.IsEmpty) return "The design has no Facets yet.";
            if (!HasUnsavedChanges) return "There is nothing to save.";
            if (design.Revision != expectedRevision)
                return "The design changed while you were confirming. Check it and save again.";

            var version = _time.GetUtcNow().UtcDateTime.ToString(DesignFiles.VersionFormat, CultureInfo.InvariantCulture);
            var text = DesignExporter.Export(design, version);
            var draft = _draft;
            await AtomicFile.WriteAsync(Path.Combine(_store.Folder, DesignFiles.NameOf(version, draft)), text, overwrite: false);
            var previous = _latest;
            _latest = new Saved(version, text, draft);
            // A draft is replaced by whatever is saved after it.
            if (previous is { Draft: true } && !TryDelete(previous))
                warning = $"The version was saved, but {DesignFiles.NameOf(previous.Version, true)} could not be deleted.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"The version could not be saved: {e.Message}";
        }
        finally
        {
            _lock.Release();
        }

        Changed?.Invoke();
        return warning;
    }

    private bool TryDelete(Saved draft)
    {
        try
        {
            File.Delete(Path.Combine(_store.Folder, DesignFiles.NameOf(draft.Version, true)));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // Screens ask this on every render, so the last answer is kept.
    private bool Differs(Design design, Saved? latest)
    {
        if (_comparison is { } known && ReferenceEquals(known.Item1, design) && ReferenceEquals(known.Item2, latest))
            return known.Item3;
        var differs = latest is null
            ? !design.Facets.IsEmpty
            : DesignExporter.Export(design, latest.Version) != latest.Text;
        _comparison = Tuple.Create(design, latest, differs);
        return differs;
    }
}
