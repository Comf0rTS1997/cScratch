using cScratch.Editor;
using cScratch.Tools;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.Images;

/// <summary>The image reading page: one item per image, the reading run and the copy and insert actions.</summary>
public sealed partial class ImageReadViewModel : ObservableObject, IImageReadActions, IImageReadSelectionTarget
{
    private const string InsertedMessage = "Inserted after the image.";
    private const string TextChangedMessage = "The text changed and the image couldn't be found again, so nothing was inserted.";

    private readonly IImageReadPipeline pipeline;
    private readonly IImageReadPreviewFactory previews;
    private readonly IToolClipboard clipboard;
    private readonly IImageReadInserter inserter;
    private long capturedTextVersion;
    private CancellationTokenSource? running;
    private Task lastRun = Task.CompletedTask;
    private bool isActive;

    public ImageReadViewModel(
        IImageReadPipeline pipeline,
        IImageReadPreviewFactory previews,
        IToolClipboard clipboard,
        IImageReadInserter inserter)
    {
        this.pipeline = pipeline;
        this.previews = previews;
        this.clipboard = clipboard;
        this.inserter = inserter;
        Items = [];
        ErrorMessage = string.Empty;
        NoticeMessage = string.Empty;
    }

    /// <summary>The images on the page; replaced as a whole when the set of images changes.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoImages))]
    public partial IReadOnlyList<ImageReadItemViewModel> Items { get; private set; }

    public bool HasNoImages => Items.Count == 0;

    public bool HasError => ErrorMessage.Length > 0;

    public bool HasNotice => NoticeMessage.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial string NoticeMessage { get; private set; }

    /// <summary>Reads every image that is still waiting, in order; does nothing while a run is already going.</summary>
    public void Resume()
    {
        isActive = true;
        if (running is not null)
        {
            return;
        }

        StartRun();
    }

    /// <summary>Stops the run; the images it had not finished are read again on Resume.</summary>
    public void Cancel()
    {
        isActive = false;
        running?.Cancel();

        // Dropped at once so a quick reopen can start a new run, which then waits for this one to wind down.
        running = null;
    }

    /// <summary>Shows these images, keeping the items and results of the ones already on the page and reading only the new ones while the page is active.</summary>
    public void SetImages(IReadOnlyList<ScratchEditorImage> images, long textVersion)
    {
        ArgumentNullException.ThrowIfNull(images);
        capturedTextVersion = textVersion;
        IReadOnlyList<ImageReadItemViewModel> matched = MatchItems(images);
        if (matched.SequenceEqual(Items))
        {
            return;
        }

        ClearMessages();
        Items = matched;
        if (isActive)
        {
            StartRun();
        }
    }

    public void Copy(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ClearMessages();
        try
        {
            clipboard.SetText(text);
        }
        catch (ToolClipboardException exception)
        {
            ErrorMessage = exception.Message;
        }
    }

    public void InsertAfter(ScratchEditorImage image, string text)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(text);
        ClearMessages();
        if (inserter.TryInsertAfter(image, capturedTextVersion, text))
        {
            NoticeMessage = InsertedMessage;
            return;
        }

        ErrorMessage = TextChangedMessage;
    }

    private static async Task LoadPreviewsAsync(IReadOnlyList<ImageReadItemViewModel> items, CancellationToken cancellationToken)
    {
        foreach (ImageReadItemViewModel item in items)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            await item.LoadPreviewAsync();
        }
    }

    /// <summary>Gives every image an item, reusing the item of an image already on the page, which keeps its preview and result.</summary>
    private List<ImageReadItemViewModel> MatchItems(IReadOnlyList<ScratchEditorImage> images)
    {
        List<ImageReadItemViewModel> unmatched = [.. Items];
        List<ImageReadItemViewModel> matched = new(images.Count);
        for (int index = 0; index < images.Count; index++)
        {
            ScratchEditorImage image = images[index];
            int found = unmatched.FindIndex(item => item.IsSameImage(image));
            if (found < 0)
            {
                matched.Add(new ImageReadItemViewModel(index + 1, images.Count, image, pipeline, previews, this));
                continue;
            }

            ImageReadItemViewModel reused = unmatched[found];
            unmatched.RemoveAt(found);
            reused.Update(index + 1, images.Count, image);
            matched.Add(reused);
        }

        return matched;
    }

    private void StartRun()
    {
        // A superseded run is cancelled, and the new one waits for it, so no image is ever read by two runs at once.
        running?.Cancel();
        CancellationTokenSource current = new();
        running = current;

        // RunAsync reads each image through its own error handling, so nothing is left to observe here.
        lastRun = RunAsync(lastRun, current);
    }

    private async Task RunAsync(Task previousRun, CancellationTokenSource current)
    {
        try
        {
            // WhenAny, because the failure of an earlier run is not this run's to report.
            await Task.WhenAny(previousRun);
            IReadOnlyList<ImageReadItemViewModel> items = Items;

            // Previews decode beside the reading, so the first image's result does not wait for the last preview.
            Task previewsLoaded = LoadPreviewsAsync(items, current.Token);
            foreach (ImageReadItemViewModel item in items)
            {
                if (current.IsCancellationRequested)
                {
                    break;
                }

                if (item.NeedsReading)
                {
                    await item.ReadAsync(current.Token);
                }
            }

            await previewsLoaded;
        }
        finally
        {
            if (ReferenceEquals(running, current))
            {
                running = null;
            }

            current.Dispose();
        }
    }

    private void ClearMessages()
    {
        ErrorMessage = string.Empty;
        NoticeMessage = string.Empty;
    }
}
