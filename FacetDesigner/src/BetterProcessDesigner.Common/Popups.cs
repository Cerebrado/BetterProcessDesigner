using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace BetterProcessDesigner.Common;

public static class Popups
{
    // Clicking outside, or Escape to close a list of suggestions, must not throw away what was typed.
    private static readonly DialogOptions Options = new()
    {
        BackdropClick = false,
        CloseOnEscapeKey = false,
        FullWidth = true,
        MaxWidth = MaxWidth.Small,
    };

    /// <summary>Opens an edit popup. Returns true when the user saved.</summary>
    public static async Task<bool> EditAsync<TDialog>(
        this IDialogService dialogs, string title, DialogParameters<TDialog> parameters) where TDialog : IComponent
    {
        var dialog = await dialogs.ShowAsync<TDialog>(title, parameters, Options);
        return await dialog.Result is { Canceled: false };
    }

    public static Task<bool> ConfirmDeleteAsync(this IDialogService dialogs, string name) =>
        dialogs.ConfirmAsync("Delete", $"Delete {name}? This can't be undone.", "Delete");

    public static async Task<bool> ConfirmAsync(this IDialogService dialogs, string title, string message, string yes) =>
        await dialogs.ShowMessageBoxAsync(title, message, yesText: yes, cancelText: "Cancel") == true;

    /// <summary>Runs a change and shows its message if it was refused.</summary>
    public static async Task ShowErrorAsync(this IDialogService dialogs, Task<string?> change)
    {
        if (await change is { } error) await dialogs.ShowMessageBoxAsync("That didn't work", error, yesText: "OK");
    }
}
