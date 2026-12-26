namespace FacetDesigner.Components.Shared;

/// <summary>The row being dragged in one grid. Each grid has its own, so a row can't be dropped on another.</summary>
public sealed class RowDrag
{
    private Guid? _id;

    public void Start(Guid id) => _id = id;

    public void End() => _id = null;

    /// <returns>The row dropped on the target, or null when there is nothing to move.</returns>
    public Guid? Drop(Guid targetId)
    {
        var id = _id;
        _id = null;
        return id == targetId ? null : id;
    }
}
