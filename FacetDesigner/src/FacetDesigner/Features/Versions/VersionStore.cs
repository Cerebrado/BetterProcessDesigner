using System.Globalization;
using FacetDesigner.Domain;
using FacetDesigner.Storage;

namespace FacetDesigner.Features.Versions;

/// <summary>Turns one user's copy of the design into version files, named by their time, that never change afterwards.</summary>
public sealed class VersionStore
{
    private sealed record Saved(string Version, string Text);

    private readonly DesignStore _store;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _lock = new(1);
    private volatile Saved? _latest;
    private volatile Tuple<Design, Saved?, bool>? _comparison;

    public VersionStore(DesignStore store, TimeProvider time)
    {
        _store = store;
        _time = time;
        _latest = store.LoadedVersion is { } version
            ? new Saved(version, DesignExporter.Export(store.Loaded, version))
            : null;
    }

    /// <summary>The version the copy was read from or saved as last, or null when there is none.</summary>
    public string? Latest => _latest?.Version;

    public bool HasUnsavedChanges => Differs(_store.Current, _latest);

    /// <summary>
    /// Whether closing the page would lose something. Unlike <see cref="HasUnsavedChanges"/>, this is false for an
    /// initial design that has no version yet and was not edited.
    /// </summary>
    public bool HasUnsavedEdits => _latest is null
        ? DesignExporter.Export(_store.Current, "") != DesignExporter.Export(_store.Loaded, "")
        : HasUnsavedChanges;

    /// <summary>Raised after a version is saved.</summary>
    public event Action? Changed;

    /// <param name="expectedRevision">The design's revision when the user was asked to confirm.</param>
    /// <returns>Null, or a message for the user.</returns>
    public async Task<string?> SaveAsync(int expectedRevision)
    {
        await _lock.WaitAsync();
        try
        {
            var design = _store.Current;
            if (design.Facets.IsEmpty) return "The design has no Facets yet.";
            if (!Differs(design, _latest)) return "There is nothing to save.";
            if (design.Revision != expectedRevision)
                return "The design changed while you were confirming. Check it and save again.";

            var version = _time.GetUtcNow().UtcDateTime.ToString(DesignFiles.VersionFormat, CultureInfo.InvariantCulture);
            var text = DesignExporter.Export(design, version);
            await AtomicFile.WriteAsync(Path.Combine(_store.Folder, DesignFiles.NameOf(version)), text, overwrite: false);
            _latest = new Saved(version, text);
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
        return null;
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
