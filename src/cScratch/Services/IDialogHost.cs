using Microsoft.UI.Xaml.Controls;

namespace cScratch.Services;

/// <summary>Shows content dialogs over the main window, one at a time, in the app's theme.</summary>
public interface IDialogHost
{
    /// <summary>Raised on the UI thread when a dialog opens or closes.</summary>
    event EventHandler? IsDialogOpenChanged;

    bool IsDialogOpen { get; }

    /// <summary>Returns null without showing the dialog when another one is already open.</summary>
    Task<ContentDialogResult?> ShowAsync(ContentDialog dialog);
}
