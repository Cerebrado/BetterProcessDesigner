using FacetDesigner.Domain;

namespace FacetDesigner.Storage;

/// <summary>One user's copy of the design, held in memory. Only saving a version writes a file.</summary>
public sealed class DesignStore
{
    private readonly SemaphoreSlim _lock = new(1);
    private volatile Design _current;

    public DesignStore(string folder)
    {
        Folder = Directory.CreateDirectory(folder).FullName;
        (Loaded, LoadedVersion, LoadedIsDraft, LoadedFile) = DesignFiles.Load(Folder);
        _current = Loaded;
    }

    public string Folder { get; }

    /// <summary>The design as it was read when this copy was opened.</summary>
    public Design Loaded { get; }

    /// <summary>The version it was read from, or null when there was none.</summary>
    public string? LoadedVersion { get; }

    public bool LoadedIsDraft { get; }

    /// <summary>The name of the file it was read from, or null when there was none.</summary>
    public string? LoadedFile { get; }

    public Design Current => _current;

    /// <summary>Raised after each change, on the thread that made it.</summary>
    public event Action? Changed;

    /// <summary>Applies one change at a time. Returns null, or a message for the user.</summary>
    public async Task<string?> ApplyAsync(Func<Design, Result<Design>> change)
    {
        await _lock.WaitAsync();
        try
        {
            var (design, error) = change(_current);
            if (error is not null) return error;

            _current = design! with { Revision = _current.Revision + 1 };
        }
        finally
        {
            _lock.Release();
        }

        Changed?.Invoke();
        return null;
    }
}
