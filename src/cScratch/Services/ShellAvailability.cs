using cScratch.Shell;

namespace cScratch.Services;

/// <summary>Tells shell commands whether the window is free for them: no modal dialog or full-window page and, for editor changes, no run in progress.</summary>
public sealed class ShellAvailability
{
    private readonly IEditorRunGate runGate;
    private readonly IDialogHost dialogHost;
    private readonly IFullWindowPageService fullWindowPages;

    public ShellAvailability(IEditorRunGate runGate, IDialogHost dialogHost, IFullWindowPageService fullWindowPages)
    {
        this.runGate = runGate;
        this.dialogHost = dialogHost;
        this.fullWindowPages = fullWindowPages;
        this.runGate.Changed += OnSourceChanged;
        this.dialogHost.IsDialogOpenChanged += OnSourceChanged;
        this.fullWindowPages.StateChanged += OnSourceChanged;
    }

    /// <summary>Raised on the UI thread when a run starts or ends, a dialog opens or closes, or a full-window page opens or closes.</summary>
    public event EventHandler? Changed;

    /// <summary>Shell commands stay idle while a dialog is modal over the window.</summary>
    public bool CanUseShell => !dialogHost.IsDialogOpen;

    /// <summary>Commands that act on the editor also wait while a full-window page covers it.</summary>
    public bool CanUseEditor => CanUseShell && !fullWindowPages.IsOpen;

    /// <summary>Editor-changing commands also wait for the script or tool already running.</summary>
    public bool CanStartRun => CanUseEditor && !runGate.IsRunning;

    private void OnSourceChanged(object? sender, EventArgs e)
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
