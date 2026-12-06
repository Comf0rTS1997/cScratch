using cScratch.Core.Tools.UnicodeEscapes;
using cScratch.Icons;
using cScratch.Workbench;
using Microsoft.UI.Xaml;

namespace cScratch.Tools;

/// <summary>One direction of the Unicode escape tool as a workbench page with a fixed title and icon.</summary>
public sealed class UnicodeEscapePage : IWorkbenchPage
{
    private const string TextToEscapesTitle = "Text to Unicode escapes";
    private const string EscapesToTextTitle = "Unicode escapes to text";

    private readonly UnicodeEscapePageViewModel viewModel;

    public UnicodeEscapePage(UnicodeEscapePageViewModel viewModel)
    {
        this.viewModel = viewModel;
        View = new UnicodeEscapePageView(viewModel);
    }

    public string Title => viewModel.Direction == UnicodeEscapeDirection.TextToEscapes ? TextToEscapesTitle : EscapesToTextTitle;

    public string Glyph => viewModel.Direction == UnicodeEscapeDirection.TextToEscapes ? ToolIconGlyphs.TextToUnicodeEscapes : ToolIconGlyphs.UnicodeEscapesToText;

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
