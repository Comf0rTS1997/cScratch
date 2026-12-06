using cScratch.Core.Diff;
using cScratch.Editor;
using cScratch.Services;
using cScratch.Workbench;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace cScratch.Compare;

/// <summary>Opens the one compare page in the workbench; it can pop out into its own window, centred on the main window's display and closed along with it.</summary>
public sealed class CompareWindowService : ICompareWindowService
{
    private const int DefaultWidth = 1100;
    private const int DefaultHeight = 720;
    private const int MinimumWidth = 720;
    private const int MinimumHeight = 480;

    private readonly ITextDiffer differ;
    private readonly IThemeService themeService;
    private readonly IWindowHost windowHost;
    private readonly IWorkbenchService workbench;
    private readonly IEditorHost editorHost;
    private readonly Func<ScratchEditorChangeWatcher> createWatcher;
    private readonly List<CompareWindow> openWindows = [];
    private ComparePage? page;

    public CompareWindowService(
        ITextDiffer differ,
        IThemeService themeService,
        IWindowHost windowHost,
        IWorkbenchService workbench,
        IEditorHost editorHost,
        Func<ScratchEditorChangeWatcher> createWatcher)
    {
        this.differ = differ;
        this.themeService = themeService;
        this.windowHost = windowHost;
        this.workbench = workbench;
        this.editorHost = editorHost;
        this.createWatcher = createWatcher;
    }

    public void Show()
    {
        // One page serves every request, so what the user chose on it survives switching to another tool and back.
        page ??= CreatePage();
        workbench.Show(page);
    }

    private ComparePage CreatePage()
    {
        CompareViewModel viewModel = new(differ);
        CompareSelectionFollower follower = new(viewModel, editorHost, createWatcher());
        ComparePage created = new(viewModel, follower, PopOut);
        viewModel.Start();
        return created;
    }

    private void PopOut(ComparePage source)
    {
        // The window gets its own view model and a snapshot of the texts, so later edits and closing either one leave the other untouched.
        CompareViewModel viewModel = new(differ);
        viewModel.UpdateSelections(source.ViewModel.CaptureSelections());
        viewModel.ApplySettings(source.ViewModel.CaptureSettings());
        OpenWindow(viewModel);
        if (ReferenceEquals(workbench.CurrentPage, source))
        {
            workbench.Close();
        }
    }

    private void OpenWindow(CompareViewModel viewModel)
    {
        CompareWindow window = new(viewModel, themeService);
        Place(window.AppWindow);
        Track(window);
        window.Activate();
        viewModel.Start();
    }

    private static void CenterIn(AppWindow appWindow, RectInt32 workArea, int width, int height)
    {
        int x = workArea.X + ((workArea.Width - width) / 2);
        int y = workArea.Y + ((workArea.Height - height) / 2);
        appWindow.MoveAndResize(new RectInt32(x, y, width, height));
    }

    private static int ToPhysical(int deviceIndependentPixels, double scale)
    {
        return (int)Math.Round(deviceIndependentPixels * scale);
    }

    private void Place(AppWindow appWindow)
    {
        RectInt32 workArea = DisplayArea.GetFromWindowId(windowHost.Window.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;

        // Move onto the target display before sizing, so a DPI change there cannot rescale the final size.
        CenterIn(appWindow, workArea, appWindow.Size.Width, appWindow.Size.Height);
        double scale = windowHost.DisplayScale;
        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = ToPhysical(MinimumWidth, scale);
            presenter.PreferredMinimumHeight = ToPhysical(MinimumHeight, scale);
        }

        int width = Math.Min(ToPhysical(DefaultWidth, scale), workArea.Width);
        int height = Math.Min(ToPhysical(DefaultHeight, scale), workArea.Height);
        CenterIn(appWindow, workArea, width, height);
    }

    private void Track(CompareWindow window)
    {
        // The app keeps running while any window is open, so compare windows must not outlive the main window.
        if (openWindows.Count == 0)
        {
            windowHost.Window.Closed += OnMainWindowClosed;
        }

        openWindows.Add(window);
        window.Closed += OnCompareWindowClosed;
    }

    private void OnCompareWindowClosed(object sender, WindowEventArgs args)
    {
        CompareWindow window = (CompareWindow)sender;
        window.Closed -= OnCompareWindowClosed;
        openWindows.Remove(window);
        if (openWindows.Count == 0)
        {
            windowHost.Window.Closed -= OnMainWindowClosed;
        }
    }

    private void OnMainWindowClosed(object sender, WindowEventArgs args)
    {
        // Closing a window removes it from the list, so close from a snapshot.
        foreach (CompareWindow window in openWindows.ToArray())
        {
            window.Close();
        }
    }
}
