using cScratch.Icons;
using cScratch.Workbench;
using Microsoft.UI.Xaml;

namespace cScratch.Tools;

/// <summary>The code generator tool as a workbench page, following the editor's selection while it is shown.</summary>
public sealed class CodeGeneratorPage : IWorkbenchPage
{
    private const string PageTitle = "Generate code";

    private readonly CodeGeneratorPageViewModel viewModel;

    public CodeGeneratorPage(CodeGeneratorPageViewModel viewModel)
    {
        this.viewModel = viewModel;
        View = new CodeGeneratorPageView(viewModel);
    }

    public string Title => PageTitle;

    public string Glyph => ToolIconGlyphs.QrCode;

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
