using cScratch.Editor;
using cScratch.Services;
using cScratch.Tools;
using cScratch.Workbench;

namespace cScratch.Images;

/// <summary>Opens the one image reading page, creating it on first use so its results survive switching between tools.</summary>
public sealed class ImageReadService : IImageReadService
{
    private readonly IWorkbenchService workbench;
    private readonly IEditorHost editorHost;
    private readonly Func<ScratchEditorChangeWatcher> createWatcher;
    private readonly IImageReadPipeline pipeline;
    private readonly IImageReadPreviewFactory previews;
    private readonly IToolClipboard clipboard;
    private readonly IImageReadInserter inserter;
    private ImageReadPage? page;

    public ImageReadService(
        IWorkbenchService workbench,
        IEditorHost editorHost,
        Func<ScratchEditorChangeWatcher> createWatcher,
        IImageReadPipeline pipeline,
        IImageReadPreviewFactory previews,
        IToolClipboard clipboard,
        IImageReadInserter inserter)
    {
        this.workbench = workbench;
        this.editorHost = editorHost;
        this.createWatcher = createWatcher;
        this.pipeline = pipeline;
        this.previews = previews;
        this.clipboard = clipboard;
        this.inserter = inserter;
    }

    public void ShowFollowingSelection()
    {
        ImageReadPage shown = GetPage();
        shown.ShowSelection();

        // Showing the page starts following and reading, and a page that is already visible has just been refreshed.
        workbench.Show(shown);
    }

    public void ShowImage(ScratchEditorImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        ImageReadPage shown = GetPage();
        shown.ShowImage(image);
        workbench.Show(shown);
    }

    private ImageReadPage GetPage()
    {
        if (page is not null)
        {
            return page;
        }

        ImageReadViewModel viewModel = new(pipeline, previews, clipboard, inserter);
        ImageReadSelectionFollower follower = new(viewModel, editorHost, createWatcher());
        page = new ImageReadPage(viewModel, follower);
        return page;
    }
}
