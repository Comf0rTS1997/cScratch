using cScratch.Icons;
using Microsoft.UI.Xaml;

namespace cScratch.Workbench;

/// <summary>The workbench home page: every tool as a button, shown when the workbench opens without a page.</summary>
public sealed class WorkbenchHomePage : IWorkbenchPage
{
    private const string PageTitle = "Workbench";

    public WorkbenchHomePage(WorkbenchHomeViewModel viewModel)
    {
        View = new WorkbenchHomePageView(viewModel);
    }

    public string Title => PageTitle;

    public string Glyph => ToolIconGlyphs.Tools;

    public UIElement View { get; }

    public void OnClosed()
    {
    }
}
