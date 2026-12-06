using Microsoft.UI.Xaml;

namespace cScratch.Shell;

/// <summary>A page that covers the whole window below the title bar, like the Settings page of Windows Notepad.</summary>
public interface IFullWindowPage
{
    /// <summary>Shown in the header next to the back button.</summary>
    string Title { get; }

    UIElement View { get; }

    /// <summary>Called after the page became visible.</summary>
    void OnShown();

    /// <summary>Called after the page was closed or replaced by another one.</summary>
    void OnClosed();
}
