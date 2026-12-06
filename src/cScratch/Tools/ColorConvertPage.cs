using cScratch.Icons;
using cScratch.Workbench;
using Microsoft.UI.Xaml;

namespace cScratch.Tools;

/// <summary>The convert color tool as a workbench page; it follows the editor only while it is visible.</summary>
public sealed class ColorConvertPage : IWorkbenchPage
{
    private const string PageTitle = "Convert color";

    private readonly ColorConvertPageViewModel viewModel;

    public ColorConvertPage(ColorConvertPageViewModel viewModel)
    {
        this.viewModel = viewModel;
        View = new ColorConvertPageView(viewModel);
    }

    public string Title => PageTitle;

    public string Glyph => ToolIconGlyphs.ConvertColor;

    public UIElement View { get; }

    public void OnShown()
    {
        viewModel.Activate();
    }

    public void OnClosed()
    {
        viewModel.Deactivate();
    }
}
