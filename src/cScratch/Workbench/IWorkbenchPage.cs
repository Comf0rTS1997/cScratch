using Microsoft.UI.Xaml;

namespace cScratch.Workbench;

/// <summary>One page that can be shown in the workbench side panel.</summary>
public interface IWorkbenchPage
{
    /// <summary>Raised when Title or Glyph changes while the page is shown; pages with a fixed header never raise it.</summary>
    event EventHandler? HeaderChanged
    {
        add { }
        remove { }
    }

    string Title { get; }

    /// <summary>Segoe Fluent Icons glyph shown next to the title.</summary>
    string Glyph { get; }

    UIElement View { get; }

    /// <summary>Called when the page becomes visible: shown for the first time, shown again after a close, or opened as the current page.</summary>
    void OnShown()
    {
    }

    /// <summary>Called when the workbench closes or another page replaces this one.</summary>
    void OnClosed();
}
