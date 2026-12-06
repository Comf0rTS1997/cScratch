using cScratch.Icons;
using cScratch.Workbench;
using Microsoft.UI.Xaml;

namespace cScratch.Tools;

/// <summary>The hash tool as a workbench page; hiding or replacing it drops the HMAC key.</summary>
public sealed class HashPage : IWorkbenchPage
{
    private const string PageTitle = "Calculate hash";

    private readonly HashPageViewModel viewModel;

    public HashPage(HashPageViewModel viewModel)
    {
        this.viewModel = viewModel;
        View = new HashPageView(viewModel);
    }

    public string Title => PageTitle;

    public string Glyph => ToolIconGlyphs.Hash;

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
