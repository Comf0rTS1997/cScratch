using cScratch.Shell;

namespace cScratch.Settings;

public sealed class AboutService : IAboutService
{
    private readonly IFullWindowPageService fullWindowPages;
    private readonly Func<AboutPageViewModel> createViewModel;
    private AboutPage? page;

    public AboutService(IFullWindowPageService fullWindowPages, Func<AboutPageViewModel> createViewModel)
    {
        this.fullWindowPages = fullWindowPages;
        this.createViewModel = createViewModel;
    }

    public void Show()
    {
        if (fullWindowPages.IsOpen && ReferenceEquals(fullWindowPages.CurrentPage, page))
        {
            return;
        }

        page = new AboutPage(createViewModel());
        fullWindowPages.Show(page);
    }
}
