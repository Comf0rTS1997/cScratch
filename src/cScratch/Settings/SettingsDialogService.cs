using cScratch.Shell;

namespace cScratch.Settings;

public sealed class SettingsDialogService : ISettingsDialogService
{
    private readonly IFullWindowPageService fullWindowPages;
    private readonly Func<SettingsPageViewModel> createViewModel;
    private SettingsPage? page;

    public SettingsDialogService(IFullWindowPageService fullWindowPages, Func<SettingsPageViewModel> createViewModel)
    {
        this.fullWindowPages = fullWindowPages;
        this.createViewModel = createViewModel;
    }

    public Task ShowAsync()
    {
        // A repeated shortcut keeps the page the user is already working in.
        if (fullWindowPages.IsOpen && ReferenceEquals(fullWindowPages.CurrentPage, page))
        {
            return Task.CompletedTask;
        }

        page = new SettingsPage(createViewModel());
        fullWindowPages.Show(page);
        return Task.CompletedTask;
    }
}
