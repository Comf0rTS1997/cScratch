namespace cScratch.Shell;

/// <summary>Owns the full-window page layer of the main window: which page covers the window, if any.</summary>
public interface IFullWindowPageService
{
    bool IsOpen { get; }

    IFullWindowPage? CurrentPage { get; }

    /// <summary>Raised when a page opens or closes or another page replaces the shown one.</summary>
    event EventHandler? StateChanged;

    /// <summary>Opens the page over the window, replacing the page it showed before.</summary>
    void Show(IFullWindowPage page);

    void Close();
}
