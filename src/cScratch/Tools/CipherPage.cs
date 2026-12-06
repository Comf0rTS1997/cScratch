using cScratch.Core.Tools.Crypto;
using cScratch.Icons;
using cScratch.Workbench;
using Microsoft.UI.Xaml;

namespace cScratch.Tools;

/// <summary>The encrypt or decrypt tool as a workbench page; hiding or replacing it drops the secrets.</summary>
public sealed class CipherPage : IWorkbenchPage
{
    private readonly CipherPageViewModel viewModel;

    public CipherPage(CipherPageViewModel viewModel)
    {
        this.viewModel = viewModel;
        View = new CipherPageView(viewModel);
    }

    public string Title => viewModel.Title;

    public string Glyph => viewModel.Direction == CipherDirection.Encrypt ? ToolIconGlyphs.Encrypt : ToolIconGlyphs.Decrypt;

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
