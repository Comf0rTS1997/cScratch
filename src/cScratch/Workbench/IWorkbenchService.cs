namespace cScratch.Workbench;

/// <summary>Owns the workbench side panel: whether it is open, how wide it is and which page it shows.</summary>
public interface IWorkbenchService
{
    bool IsOpen { get; }

    IWorkbenchPage? CurrentPage { get; }

    /// <summary>The width the panel opens at, in device-independent pixels; the panel itself always starts hidden.</summary>
    double Width { get; }

    /// <summary>Raised when the panel opens or closes or shows another page.</summary>
    event EventHandler? StateChanged;

    /// <summary>Raised after Show, so the panel can move keyboard focus into the page.</summary>
    event EventHandler? FocusRequested;

    /// <summary>Opens the workbench with the page, replacing the page it showed before.</summary>
    void Show(IWorkbenchPage page);

    /// <summary>Shows the workbench home page and opens the workbench if it is closed.</summary>
    void ShowHome();

    /// <summary>Closes the open workbench, or reopens the last page, or the workbench home page when none was shown yet.</summary>
    void Toggle();

    void Close();

    /// <summary>Gives keyboard focus back to the editor, for a panel that is about to hide while focus is inside it.</summary>
    void ReturnFocusToEditor();

    /// <summary>Keeps the width the user dragged the panel to, within the allowed range, and saves it only when the user keeps the window layout.</summary>
    void CommitWidth(double width);
}
