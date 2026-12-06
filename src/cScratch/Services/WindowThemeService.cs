using cScratch.Core.Settings;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace cScratch.Services;

public sealed class WindowThemeService : IThemeService
{
    private readonly IWindowHost windowHost;

    public WindowThemeService(IWindowHost windowHost)
    {
        this.windowHost = windowHost;
    }

    public event EventHandler? ThemeApplied;

    public ElementTheme RequestedTheme { get; private set; } = ElementTheme.Default;

    public void Apply(AppColorScheme scheme)
    {
        RequestedTheme = ToElementTheme(scheme);
        windowHost.RootElement.RequestedTheme = RequestedTheme;
        windowHost.Window.AppWindow.TitleBar.PreferredTheme = ToTitleBarTheme(scheme);
        ThemeApplied?.Invoke(this, EventArgs.Empty);
    }

    private static ElementTheme ToElementTheme(AppColorScheme scheme)
    {
        return scheme switch
        {
            AppColorScheme.System => ElementTheme.Default,
            AppColorScheme.Light => ElementTheme.Light,
            AppColorScheme.Dark => ElementTheme.Dark,
            _ => throw new ArgumentOutOfRangeException(nameof(scheme), scheme, "Unknown colour scheme.")
        };
    }

    private static TitleBarTheme ToTitleBarTheme(AppColorScheme scheme)
    {
        return scheme switch
        {
            AppColorScheme.System => TitleBarTheme.UseDefaultAppMode,
            AppColorScheme.Light => TitleBarTheme.Light,
            AppColorScheme.Dark => TitleBarTheme.Dark,
            _ => throw new ArgumentOutOfRangeException(nameof(scheme), scheme, "Unknown colour scheme.")
        };
    }
}
