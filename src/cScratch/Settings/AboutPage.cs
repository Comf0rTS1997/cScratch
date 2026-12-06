using cScratch.Shell;
using Microsoft.UI.Xaml;

namespace cScratch.Settings;

/// <summary>The About page, shown over the whole window.</summary>
public sealed class AboutPage : IFullWindowPage
{
    private const string PageTitle = "About";

    private readonly AboutPageViewModel viewModel;

    public AboutPage(AboutPageViewModel viewModel)
    {
        this.viewModel = viewModel;
        View = new AboutPageView(viewModel);
    }

    public string Title => PageTitle;

    public UIElement View { get; }

    public void OnShown()
    {
        // LoadAsync reports a missing or unreadable file itself and does nothing when it already ran.
        _ = viewModel.LoadAsync();
    }

    public void OnClosed()
    {
        // Nothing runs while the page is hidden, so there is nothing to stop.
    }
}
