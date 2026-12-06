using cScratch.Core.Settings;
using Microsoft.UI.Xaml;

namespace cScratch.Services;

/// <summary>Applies the user's colour scheme to the window content and caption buttons.</summary>
public interface IThemeService
{
    event EventHandler? ThemeApplied;

    ElementTheme RequestedTheme { get; }

    void Apply(AppColorScheme scheme);
}
