using cScratch.Editor;
using cScratch.Icons;
using cScratch.Images;
using cScratch.Services;
using cScratch.Workbench;
using Microsoft.UI.Xaml;

namespace cScratch.Tools;

/// <summary>The color picker tool as a workbench page; it follows the editor's selected images only while it is visible.</summary>
public sealed class ColorPickPage : IWorkbenchPage
{
    private const string PageTitle = "Color picker";

    private readonly ColorPickPageViewModel viewModel;
    private readonly ImageReadSelectionFollower follower;

    public ColorPickPage(ColorPickPageViewModel viewModel, IEditorHost editorHost, Func<ScratchEditorChangeWatcher> createWatcher)
    {
        this.viewModel = viewModel;
        follower = new ImageReadSelectionFollower(viewModel, editorHost, createWatcher());
        View = new ColorPickPageView(viewModel);
    }

    public string Title => PageTitle;

    public string Glyph => ToolIconGlyphs.PickColor;

    public UIElement View { get; }

    public void OnShown()
    {
        // Active first, because starting the follower hands over the selected images at once.
        viewModel.Activate();
        follower.Start();
    }

    public void OnClosed()
    {
        follower.Stop();
        viewModel.Deactivate();
    }
}
