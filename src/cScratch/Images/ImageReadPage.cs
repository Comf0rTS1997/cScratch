using cScratch.Editor;
using cScratch.Icons;
using cScratch.Workbench;
using Microsoft.UI.Xaml;

namespace cScratch.Images;

/// <summary>The text and barcodes read from images, shown as a workbench page that follows the editor's selections while it is visible.</summary>
public sealed class ImageReadPage : IWorkbenchPage
{
    // Named like the tool that opens it.
    private const string PageTitle = "Read codes & text";

    private readonly ImageReadViewModel viewModel;
    private readonly ImageReadSelectionFollower follower;

    public ImageReadPage(ImageReadViewModel viewModel, ImageReadSelectionFollower follower)
    {
        this.viewModel = viewModel;
        this.follower = follower;
        View = new ImageReadView(viewModel);
    }

    public string Title => PageTitle;

    public string Glyph => ToolIconGlyphs.ReadCodes;

    public UIElement View { get; }

    /// <summary>Shows the images in the selections, now when the page is visible and otherwise once it is.</summary>
    public void ShowSelection()
    {
        follower.ShowSelection();
    }

    /// <summary>Shows only this image, until the selection next changes.</summary>
    public void ShowImage(ScratchEditorImage image)
    {
        follower.ShowImage(image);
    }

    public void OnShown()
    {
        follower.Start();
        viewModel.Resume();
    }

    public void OnClosed()
    {
        follower.Stop();
        viewModel.Cancel();
    }
}
