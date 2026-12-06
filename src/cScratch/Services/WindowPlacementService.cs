using cScratch.Core.Settings;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace cScratch.Services;

/// <summary>Restores the main window bounds from settings and saves them again when it closes.</summary>
public sealed class WindowPlacementService
{
    private const int DefaultWidth = 800;
    private const int DefaultHeight = 600;
    private const int MinimumWidth = 480;
    private const int MinimumHeight = 360;

    // A sliver of a window on a disconnected monitor is as good as lost, so demand a grabbable area.
    private const int MinimumVisibleEdge = 64;

    private readonly IAppSettingsStore settingsStore;
    private readonly IWindowHost windowHost;
    private double appliedScale;

    public WindowPlacementService(IAppSettingsStore settingsStore, IWindowHost windowHost)
    {
        this.settingsStore = settingsStore;
        this.windowHost = windowHost;
    }

    public void Initialize(AppWindowPlacement? savedPlacement)
    {
        AppWindow appWindow = windowHost.Window.AppWindow;
        double scale = windowHost.DisplayScale;
        ApplyMinimumSize(appWindow, scale);

        if (savedPlacement is not null && IsVisibleOnAnyDisplay(savedPlacement))
        {
            appWindow.MoveAndResize(ToRect(savedPlacement));
        }
        else
        {
            CenterDefault(appWindow, scale);
        }

        // The restored bounds may sit on a monitor with another DPI, and later moves can change it again.
        UpdateMinimumSizeForDpi();
        appWindow.Changed += OnAppWindowChanged;

        // Window.Closed also covers the Exit menu, which AppWindow.Closing does not report.
        windowHost.Window.Closed += OnWindowClosed;
    }

    private void ApplyMinimumSize(AppWindow appWindow, double scale)
    {
        if (appWindow.Presenter is not OverlappedPresenter presenter)
        {
            return;
        }

        presenter.PreferredMinimumWidth = ToPhysical(MinimumWidth, scale);
        presenter.PreferredMinimumHeight = ToPhysical(MinimumHeight, scale);
        appliedScale = scale;
    }

    private void UpdateMinimumSizeForDpi()
    {
        double scale = windowHost.DisplayScale;
        if (scale == appliedScale)
        {
            return;
        }

        ApplyMinimumSize(windowHost.Window.AppWindow, scale);
    }

    private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (!args.DidPositionChange && !args.DidSizeChange)
        {
            return;
        }

        UpdateMinimumSizeForDpi();
    }

    private static void CenterDefault(AppWindow appWindow, double scale)
    {
        RectInt32 workArea = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        int width = Math.Min(ToPhysical(DefaultWidth, scale), workArea.Width);
        int height = Math.Min(ToPhysical(DefaultHeight, scale), workArea.Height);
        int x = workArea.X + ((workArea.Width - width) / 2);
        int y = workArea.Y + ((workArea.Height - height) / 2);
        appWindow.MoveAndResize(new RectInt32(x, y, width, height));
    }

    private static bool IsVisibleOnAnyDisplay(AppWindowPlacement placement)
    {
        if (placement.Width <= 0 || placement.Height <= 0)
        {
            return false;
        }

        RectInt32 bounds = ToRect(placement);
        DisplayArea? display = DisplayArea.GetFromRect(bounds, DisplayAreaFallback.None);
        if (display is null)
        {
            return false;
        }

        RectInt32 workArea = display.WorkArea;
        int visibleWidth = Math.Min(bounds.X + bounds.Width, workArea.X + workArea.Width) - Math.Max(bounds.X, workArea.X);
        int visibleHeight = Math.Min(bounds.Y + bounds.Height, workArea.Y + workArea.Height) - Math.Max(bounds.Y, workArea.Y);
        return visibleWidth >= MinimumVisibleEdge && visibleHeight >= MinimumVisibleEdge;
    }

    private static RectInt32 ToRect(AppWindowPlacement placement)
    {
        return new RectInt32(placement.X, placement.Y, placement.Width, placement.Height);
    }

    private static int ToPhysical(int deviceIndependentPixels, double scale)
    {
        return (int)Math.Round(deviceIndependentPixels * scale);
    }

    private void OnWindowClosed(object sender, WindowEventArgs args)
    {
        AppWindow appWindow = windowHost.Window.AppWindow;
        appWindow.Changed -= OnAppWindowChanged;

        // Maximized or minimized bounds would restore badly, so keep the last restored placement instead.
        if (appWindow.Presenter is OverlappedPresenter { State: not OverlappedPresenterState.Restored })
        {
            return;
        }

        // The bounds are written only for a user who switched layout memory on, and only when they changed.
        AppSettings stored = settingsStore.Load();
        if (!stored.RememberWindowLayout)
        {
            return;
        }

        AppWindowPlacement placement = new(appWindow.Position.X, appWindow.Position.Y, appWindow.Size.Width, appWindow.Size.Height);
        if (placement == stored.WindowPlacement)
        {
            return;
        }

        settingsStore.Save(stored with { WindowPlacement = placement });
    }
}
