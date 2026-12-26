using FacetDesigner.Storage;
using Microsoft.AspNetCore.Components;

namespace FacetDesigner.Components.Shared;

/// <summary>Base for components that show the design. They refresh when anyone changes it.</summary>
public abstract class DesignView : ComponentBase, IDisposable
{
    [Inject] protected DesignStore Store { get; set; } = null!;

    protected override void OnInitialized() => Store.Changed += Refresh;

    public virtual void Dispose()
    {
        Store.Changed -= Refresh;
        GC.SuppressFinalize(this);
    }

    /// <summary>Called on this component's own thread, before it renders again.</summary>
    protected virtual void OnDesignChanged()
    {
    }

    // Runs on the thread of whoever made the change, which can be another user's.
    protected void Refresh() => _ = InvokeAsync(() =>
    {
        OnDesignChanged();
        StateHasChanged();
    });
}
