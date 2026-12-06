using cScratch.Core.Settings;
using cScratch.Services;

namespace cScratch.Workbench;

/// <summary>Workbench state kept in memory, apart from a width saved on request; the UI host reacts to its events.</summary>
public sealed class WorkbenchService : IWorkbenchService
{
    private readonly IAppSettingsStore settingsStore;
    private readonly Func<WorkbenchHomePage> createHomePage;
    private readonly IEditorHost editorHost;
    private WorkbenchHomePage? homePage;

    public WorkbenchService(IAppSettingsStore settingsStore, Func<WorkbenchHomePage> createHomePage, IEditorHost editorHost)
    {
        this.settingsStore = settingsStore;
        this.createHomePage = createHomePage;
        this.editorHost = editorHost;

        // The panel always starts hidden, and a width is only remembered across launches when the user chose to keep the window layout.
        AppSettings settings = settingsStore.Load();
        double startWidth = settings.RememberWindowLayout ? settings.WorkbenchWidth : AppSettings.DefaultWorkbenchWidth;
        Width = WorkbenchLayout.Clamp(startWidth, double.PositiveInfinity);
    }

    public bool IsOpen { get; private set; }

    public IWorkbenchPage? CurrentPage { get; private set; }

    public double Width { get; private set; }

    public event EventHandler? StateChanged;

    public event EventHandler? FocusRequested;

    public void Show(IWorkbenchPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        Open(page);
        FocusRequested?.Invoke(this, EventArgs.Empty);
    }

    public void ShowHome()
    {
        Show(GetHomePage());
    }

    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
            return;
        }

        // Reopening is not a request for focus: the user may want to keep typing in the editor.
        Open(CurrentPage ?? GetHomePage());
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        CurrentPage?.OnClosed();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ReturnFocusToEditor()
    {
        editorHost.Surface.FocusEditor();
    }

    public void CommitWidth(double width)
    {
        Width = WorkbenchLayout.Clamp(width, double.PositiveInfinity);
        SaveWidth();
    }

    private WorkbenchHomePage GetHomePage()
    {
        homePage ??= createHomePage();
        return homePage;
    }

    private void Open(IWorkbenchPage page)
    {
        IWorkbenchPage? previous = CurrentPage;
        bool wasOpen = IsOpen;
        bool isNewPage = !ReferenceEquals(previous, page);

        // A closed workbench already told its page it was closed, so only a visible page gets the call.
        if (wasOpen && isNewPage)
        {
            previous?.OnClosed();
        }

        CurrentPage = page;
        IsOpen = true;
        if (!wasOpen || isNewPage)
        {
            page.OnShown();
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SaveWidth()
    {
        // Loaded fresh so a change made elsewhere, such as the colour scheme, is not overwritten.
        AppSettings current = settingsStore.Load();
        if (!current.RememberWindowLayout)
        {
            return;
        }

        AppSettings updated = current with { WorkbenchWidth = Width };
        if (updated != current)
        {
            settingsStore.Save(updated);
        }
    }
}
