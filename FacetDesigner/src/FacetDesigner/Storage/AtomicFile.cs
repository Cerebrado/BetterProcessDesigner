namespace FacetDesigner.Storage;

public static class AtomicFile
{
    /// <summary>Writes a temporary file and then renames it, so nobody ever reads half a file.</summary>
    public static async Task WriteAsync(string path, string text, bool overwrite)
    {
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, text);
            File.Move(temporary, path, overwrite);
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }
}
