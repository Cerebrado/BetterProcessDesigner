namespace FacetDesigner.Storage;

public sealed class DesignOptions
{
    public const string Section = "Design";

    /// <summary>Folder for the version files and InitialDesign.json, relative to the content root.</summary>
    public string Folder { get; set; } = "data";
}
