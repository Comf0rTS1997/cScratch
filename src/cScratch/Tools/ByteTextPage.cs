using cScratch.Core.Tools.ByteText;
using cScratch.Icons;
using cScratch.Workbench;
using Microsoft.UI.Xaml;

namespace cScratch.Tools;

/// <summary>One direction of the hex and binary text tool as a workbench page with a fixed title and icon.</summary>
public sealed class ByteTextPage : IWorkbenchPage
{
    private const string TextToBytesTitle = "Text to hex/binary";
    private const string BytesToTextTitle = "Hex/binary to text";

    private readonly ByteTextPageViewModel viewModel;

    public ByteTextPage(ByteTextPageViewModel viewModel)
    {
        this.viewModel = viewModel;
        View = new ByteTextPageView(viewModel);
    }

    public string Title => viewModel.Direction == ByteTextDirection.TextToBytes ? TextToBytesTitle : BytesToTextTitle;

    public string Glyph => viewModel.Direction == ByteTextDirection.TextToBytes ? ToolIconGlyphs.TextToBytes : ToolIconGlyphs.BytesToText;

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
