using System.Diagnostics;
using System.Globalization;
using cScratch.Core.Tools.Colors;
using cScratch.Editor;
using cScratch.Images;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.Tools;

/// <summary>Color picker page: shows one image from the editor's selection, picks the color of a pixel and offers it in every format.</summary>
public sealed partial class ColorPickPageViewModel : ObservableObject, IImageReadSelectionTarget
{
    private const string InsertLabel = "Insert after image";
    private const string InsertedMessage = "Inserted after the image.";
    private const string TextChangedMessage = "The text changed and the image couldn't be found again, so nothing was inserted.";
    private const string UnexpectedErrorPrefix = "Something went wrong: ";
    private const string ImageNameFormat = "Image {0} of {1}";
    private const string PickedFormat = "Picked {0}";

    private readonly IColorPickDecoder decoder;
    private readonly IColorConvertService converter;
    private readonly IToolClipboard clipboard;
    private readonly IImageReadInserter inserter;
    private readonly ToolLatestRun decodeRun = new();
    private IReadOnlyList<ScratchEditorImage> images = [];
    private ScratchEditorImage? currentImage;
    private long capturedTextVersion;
    private int selectedImageIndex;
    private bool isActive;

    public ColorPickPageViewModel(IColorPickDecoder decoder, IColorConvertService converter, IToolClipboard clipboard, IImageReadInserter inserter)
    {
        this.decoder = decoder;
        this.converter = converter;
        this.clipboard = clipboard;
        this.inserter = inserter;
        Output = new ColorConvertOutputViewModel(CopyValue, new ColorConvertOutputAction(InsertLabel, InsertValue));
        ImageNames = [];
        ErrorMessage = string.Empty;
        NoticeMessage = string.Empty;
        HoverText = string.Empty;
        PickedText = string.Empty;
        ZoomText = string.Empty;
    }

    /// <summary>The swatch and formats of the picked pixel.</summary>
    public ColorConvertOutputViewModel Output { get; }

    /// <summary>The names the picker offers, one per image; replaced only when the number of images changes.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> ImageNames { get; private set; }

    public bool HasNoImages => images.Count == 0;

    public bool HasMultipleImages => images.Count > 1;

    public bool ShowsViewport => HasBitmap || IsDecoding;

    public bool HasError => ErrorMessage.Length > 0;

    public bool HasNotice => NoticeMessage.Length > 0;

    public bool HasPickedText => PickedText.Length > 0;

    /// <summary>Which of the images is shown; a picker that is clearing its items reports -1, which is not a choice and is ignored.</summary>
    public int SelectedImageIndex
    {
        get => selectedImageIndex;
        set
        {
            if (value < 0 || value >= images.Count || value == selectedImageIndex)
            {
                return;
            }

            selectedImageIndex = value;
            OnPropertyChanged();
            RunGuarded(() => LoadImage(images[value]));
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsViewport))]
    public partial bool HasBitmap { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsViewport))]
    public partial bool IsDecoding { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial string NoticeMessage { get; private set; }

    /// <summary>The coordinates and hex color of the pixel under the pointer.</summary>
    [ObservableProperty]
    public partial string HoverText { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPickedText))]
    public partial string PickedText { get; private set; }

    /// <summary>The zoom as a percentage, such as "400%".</summary>
    [ObservableProperty]
    public partial string ZoomText { get; private set; }

    /// <summary>Starts taking the images the editor offers; called when the workbench shows the page.</summary>
    public void Activate()
    {
        isActive = true;
    }

    /// <summary>Drops the images, their pixels and the pick, so nothing is held while the page is hidden.</summary>
    public void Deactivate()
    {
        isActive = false;
        decodeRun.Cancel();
        IsDecoding = false;
        images = [];
        currentImage = null;
        selectedImageIndex = 0;
        ImageNames = [];
        ClearPicture();
        RaiseImagesChanged();
        RaiseViewChanged();
    }

    /// <summary>Shows these images, keeping the chosen image, its pixels and the pick when it is still among them.</summary>
    public void SetImages(IReadOnlyList<ScratchEditorImage> captured, long textVersion)
    {
        ArgumentNullException.ThrowIfNull(captured);
        if (!isActive)
        {
            return;
        }

        RunGuarded(() => ApplyImages(captured, textVersion));
    }

    /// <summary>Runs work started by the view, showing its failure in the error bar instead of letting it escape.</summary>
    public void RunGuarded(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        try
        {
            work();
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
            ErrorMessage = UnexpectedErrorPrefix + exception.Message;
        }
    }

    private static int FindImage(IReadOnlyList<ScratchEditorImage> images, ScratchEditorImage? wanted)
    {
        if (wanted is null)
        {
            return 0;
        }

        for (int index = 0; index < images.Count; index++)
        {
            // The editor hands out the bytes it stores for the image, so the same array means the same image.
            if (ReferenceEquals(images[index].EncodedBytes, wanted.EncodedBytes))
            {
                return index;
            }
        }

        return 0;
    }

    private bool IsSameSet(IReadOnlyList<ScratchEditorImage> next)
    {
        return next.Count == images.Count && next.Zip(images).All(pair => ReferenceEquals(pair.First.EncodedBytes, pair.Second.EncodedBytes));
    }

    private void ApplyImages(IReadOnlyList<ScratchEditorImage> next, long textVersion)
    {
        capturedTextVersion = textVersion;
        if (IsSameSet(next))
        {
            // The images only moved in the text, so the pixels, the zoom and the pick stay.
            images = next;
            currentImage = next.Count == 0 ? null : next[selectedImageIndex];
            return;
        }

        ScratchEditorImage? previous = currentImage;
        images = next;
        UpdateImageNames();
        selectedImageIndex = FindImage(next, previous);
        RaiseImagesChanged();
        if (next.Count == 0)
        {
            ShowNoImage();
            return;
        }

        ScratchEditorImage chosen = next[selectedImageIndex];
        if (previous is not null && ReferenceEquals(previous.EncodedBytes, chosen.EncodedBytes))
        {
            currentImage = chosen;
            return;
        }

        LoadImage(chosen);
    }

    private void UpdateImageNames()
    {
        if (ImageNames.Count == images.Count)
        {
            return;
        }

        int count = images.Count;
        ImageNames = Enumerable.Range(1, count).Select(number => string.Format(CultureInfo.CurrentCulture, ImageNameFormat, number, count)).ToList();
    }

    private void RaiseImagesChanged()
    {
        OnPropertyChanged(nameof(HasNoImages));
        OnPropertyChanged(nameof(HasMultipleImages));

        // After the names, because a picker that gets new items forgets its selection and needs it told again.
        OnPropertyChanged(nameof(SelectedImageIndex));
    }

    private void ShowNoImage()
    {
        decodeRun.Cancel();
        IsDecoding = false;
        currentImage = null;
        ClearPicture();
        RaiseViewChanged();
    }

    private void LoadImage(ScratchEditorImage image)
    {
        currentImage = image;
        ClearPicture();
        RaiseViewChanged();
        CancellationToken cancellationToken = decodeRun.Restart();
        IsDecoding = true;

        // DecodeAsync reports every failure itself, so nothing is left to observe here.
        _ = DecodeAsync(image, cancellationToken);
    }

    private async Task DecodeAsync(ScratchEditorImage image, CancellationToken cancellationToken)
    {
        try
        {
            ColorPickBitmap decoded = await decoder.DecodeAsync(image.EncodedBytes, cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                ShowBitmap(decoded);
            }
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested)
        {
            // A newer image or a hidden page made this result unwanted, whatever it was.
            Trace.TraceInformation($"Cancelled color pick decode ended with {exception.GetType().Name}.");
        }
        catch (ImageReadException exception)
        {
            ErrorMessage = exception.Message;
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
            ErrorMessage = UnexpectedErrorPrefix + exception.Message;
        }
        finally
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                IsDecoding = false;
            }
        }
    }

    private void ClearPicture()
    {
        bitmap = null;
        HasBitmap = false;
        pickedPixel = null;
        hoveredPixel = null;
        viewState = default;
        Output.Clear();
        HoverText = string.Empty;
        PickedText = string.Empty;
        ZoomText = string.Empty;
        ClearMessages();
    }

    private void ClearMessages()
    {
        ErrorMessage = string.Empty;
        NoticeMessage = string.Empty;
    }

    private void PickPixel(ColorPickPixel pixel, ColorPickBitmap source)
    {
        ColorConvertSwatch color = source.GetPixel(pixel.X, pixel.Y);
        pickedPixel = pixel;
        Output.Show(converter.ConvertSrgb(color.Red, color.Green, color.Blue, color.Alpha));
        PickedText = string.Format(CultureInfo.CurrentCulture, PickedFormat, ColorPickReadout.Describe(pixel, color));
        ClearMessages();
    }

    private void CopyValue(string value)
    {
        RunGuarded(() =>
        {
            ClearMessages();
            try
            {
                clipboard.SetText(value);
            }
            catch (ToolClipboardException exception)
            {
                ErrorMessage = exception.Message;
            }
        });
    }

    private void InsertValue(string value)
    {
        RunGuarded(() =>
        {
            ClearMessages();
            ScratchEditorImage image = currentImage ?? throw new InvalidOperationException("There is no image to insert after.");
            if (inserter.TryInsertAfter(image, capturedTextVersion, value))
            {
                NoticeMessage = InsertedMessage;
                return;
            }

            ErrorMessage = TextChangedMessage;
        });
    }
}
