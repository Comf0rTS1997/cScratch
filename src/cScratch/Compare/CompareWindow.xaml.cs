using cScratch.Services;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace cScratch.Compare;

/// <summary>Stock-looking window around the compare view; wires theme and title bar, and releases the view on close.</summary>
public sealed partial class CompareWindow : Window
{
    private const string AppIconRelativePath = @"Assets\AppIcon.ico";

    private readonly IThemeService themeService;
    private readonly CompareView view;

    public CompareWindow(CompareViewModel viewModel, IThemeService themeService)
    {
        ViewModel = viewModel;
        this.themeService = themeService;
        InitializeComponent();
        view = new CompareView(viewModel);
        ViewHost.Content = view;

        SetUpTitleBar();
        ApplyTheme();

        themeService.ThemeApplied += OnThemeApplied;
        Closed += OnClosed;
    }

    public CompareViewModel ViewModel { get; }

    private static TitleBarTheme ToTitleBarTheme(ElementTheme theme)
    {
        return theme switch
        {
            ElementTheme.Default => TitleBarTheme.UseDefaultAppMode,
            ElementTheme.Light => TitleBarTheme.Light,
            ElementTheme.Dark => TitleBarTheme.Dark,
            _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, "Unknown theme.")
        };
    }

    private void SetUpTitleBar()
    {
        // A file URI, because ms-appx resolution of loose content files is unreliable in unpackaged apps.
        string iconPath = Path.Combine(AppContext.BaseDirectory, AppIconRelativePath);
        AppWindow.SetIcon(iconPath);
        CompareTitleBar.IconSource = new ImageIconSource { ImageSource = new BitmapImage(new Uri(iconPath)) };

        // The TitleBar control computes the drag and passthrough regions for its content itself.
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(CompareTitleBar);
    }

    private void ApplyTheme()
    {
        RootGrid.RequestedTheme = themeService.RequestedTheme;
        AppWindow.TitleBar.PreferredTheme = ToTitleBarTheme(themeService.RequestedTheme);
    }

    private void OnRootLoaded(object sender, RoutedEventArgs e)
    {
        view.FocusRows();
    }

    private void OnThemeApplied(object? sender, EventArgs e)
    {
        ApplyTheme();
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        themeService.ThemeApplied -= OnThemeApplied;
        view.Release();

        // Cancels a running diff so a closed window does not keep a core busy.
        ViewModel.Dispose();
    }
}
