using cScratch.Editor;
using cScratch.Services;

namespace cScratch.Images;

/// <summary>Keeps a page on the images in the editor's selections while it is visible, unless one image was asked for.</summary>
public sealed class ImageReadSelectionFollower
{
    // A drag-select reports a change for every pixel, and reading starts only once the selection has stopped moving.
    private static readonly TimeSpan SelectionSettleDelay = TimeSpan.FromMilliseconds(300);

    private readonly IImageReadSelectionTarget viewModel;
    private readonly IEditorHost editorHost;
    private readonly ScratchEditorChangeWatcher watcher;
    private bool isFollowing;
    private bool showsRequestedImage;

    public ImageReadSelectionFollower(IImageReadSelectionTarget viewModel, IEditorHost editorHost, ScratchEditorChangeWatcher watcher)
    {
        this.viewModel = viewModel;
        this.editorHost = editorHost;
        this.watcher = watcher;
        watcher.Changed += OnEditorChanged;
    }

    /// <summary>Follows the editor from here on, and first shows the selected images unless an image was asked for.</summary>
    public void Start()
    {
        if (isFollowing)
        {
            return;
        }

        isFollowing = true;
        watcher.Start(SelectionSettleDelay);
        if (!showsRequestedImage)
        {
            ShowSelectedImages();
        }
    }

    public void Stop()
    {
        if (!isFollowing)
        {
            return;
        }

        isFollowing = false;
        showsRequestedImage = false;
        watcher.Stop();
    }

    /// <summary>Shows the selected images, now when the page is visible and otherwise once it is.</summary>
    public void ShowSelection()
    {
        showsRequestedImage = false;
        if (isFollowing)
        {
            ShowSelectedImages();
        }
    }

    /// <summary>Shows only this image, until the selection next changes.</summary>
    public void ShowImage(ScratchEditorImage image)
    {
        showsRequestedImage = true;
        viewModel.SetImages(new[] { image }, editorHost.Surface.TextVersion);

        // The request often comes with a selection change that is still settling, which must not replace the image.
        watcher.Rebase();
    }

    private void ShowSelectedImages()
    {
        IScratchEditorSurface surface = editorHost.Surface;

        // The version is read before the images, so the positions are never newer than the version they are applied against.
        long textVersion = surface.TextVersion;
        viewModel.SetImages(surface.CaptureImages(), textVersion);
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        showsRequestedImage = false;
        ShowSelectedImages();
    }
}
