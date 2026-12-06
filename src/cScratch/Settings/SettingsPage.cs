using cScratch.Shell;
using Microsoft.UI.Xaml;

namespace cScratch.Settings;

/// <summary>The settings, shown as a full-window page.</summary>
public sealed class SettingsPage : IFullWindowPage
{
    private const string PageTitle = "Settings";

    private readonly SettingsPageViewModel viewModel;

    public SettingsPage(SettingsPageViewModel viewModel)
    {
        this.viewModel = viewModel;
        View = new SettingsPageView(viewModel);
    }

    public string Title => PageTitle;

    public UIElement View { get; }

    public void OnShown()
    {
        // The settings may have changed since the page last showed, such as the picker shortcut.
        viewModel.Load();
    }

    public void OnClosed()
    {
        viewModel.EndShortcutRecording();
    }
}
