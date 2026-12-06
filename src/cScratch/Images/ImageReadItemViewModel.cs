using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using cScratch.Editor;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Media;

namespace cScratch.Images;

/// <summary>One image on the page: its preview, its reading state and what was found in it.</summary>
public sealed partial class ImageReadItemViewModel : ObservableObject
{
    private const string TitleFormat = "Image {0} of {1}";
    private const string SingleTitle = "Image";
    private const string SizeFormat = "{0:N0} × {1:N0} pixels";
    private const string BarcodeLabelFormat = "{0}: {1}";
    private const string UnexpectedErrorPrefix = "Something went wrong: ";
    private const string ProblemSeparator = "\n";

    private readonly IImageReadPipeline pipeline;
    private readonly IImageReadPreviewFactory previews;
    private readonly IImageReadActions actions;

    public ImageReadItemViewModel(
        int number,
        int count,
        ScratchEditorImage image,
        IImageReadPipeline pipeline,
        IImageReadPreviewFactory previews,
        IImageReadActions actions)
    {
        Image = image;
        this.pipeline = pipeline;
        this.previews = previews;
        this.actions = actions;
        Title = CreateTitle(number, count);
        SizeText = string.Format(CultureInfo.CurrentCulture, SizeFormat, image.PixelWidth, image.PixelHeight);
        BarcodeRows = [];
        TextRows = [];
        ErrorMessage = string.Empty;
        ProblemMessage = string.Empty;
        ScaleNote = string.Empty;
    }

    /// <summary>The image as the editor last reported it, which moves along when text before it changes.</summary>
    public ScratchEditorImage Image { get; private set; }

    public string SizeText { get; }

    /// <summary>True while the image still has to be read, either for the first time or after an interruption.</summary>
    public bool NeedsReading => State is ImageReadState.Pending or ImageReadState.Interrupted;

    public bool IsReading => State == ImageReadState.Reading;

    public bool HasBarcodes => BarcodeRows.Count > 0;

    public bool HasText => TextRows.Count > 0;

    public bool HasError => ErrorMessage.Length > 0;

    public bool HasProblem => ProblemMessage.Length > 0;

    public bool HasScaleNote => ScaleNote.Length > 0;

    /// <summary>True once reading ended cleanly and found nothing.</summary>
    public bool IsEmpty => State == ImageReadState.Done && !HasBarcodes && !HasText && !HasProblem;

    [ObservableProperty]
    public partial string Title { get; private set; }

    [ObservableProperty]
    public partial ImageSource? Preview { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NeedsReading))]
    [NotifyPropertyChangedFor(nameof(IsReading))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial ImageReadState State { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBarcodes))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<ImageReadRowViewModel> BarcodeRows { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasText))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<ImageReadRowViewModel> TextRows { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial string ProblemMessage { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasScaleNote))]
    public partial string ScaleNote { get; private set; }

    /// <summary>True when the editor reports the very image this item stands for, wherever it now sits.</summary>
    public bool IsSameImage(ScratchEditorImage other)
    {
        ArgumentNullException.ThrowIfNull(other);

        // The editor hands out the bytes it stores for the image, so the same array means the same image without comparing contents.
        return ReferenceEquals(Image.EncodedBytes, other.EncodedBytes);
    }

    /// <summary>Follows the image to its new position and renumbers the item among the images now on the page.</summary>
    public void Update(int number, int count, ScratchEditorImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        Image = image;
        Title = CreateTitle(number, count);
    }

    /// <summary>Decodes the preview once, at the size it is shown; call it on the UI thread.</summary>
    public async Task LoadPreviewAsync()
    {
        if (Preview is not null)
        {
            return;
        }

        try
        {
            Preview = await previews.CreateAsync(Image.EncodedBytes, Image.PixelWidth);
        }
        catch (COMException exception)
        {
            // Reading the image reports the same decode failure to the user, so a missing preview needs no message of its own.
            Trace.TraceWarning($"The preview could not be decoded: {exception.Message}");
        }
    }

    /// <summary>Reads the image; a cancelled read leaves the image Interrupted instead of failed.</summary>
    public async Task ReadAsync(CancellationToken cancellationToken)
    {
        State = ImageReadState.Reading;
        ErrorMessage = string.Empty;
        try
        {
            ImageReadOutcome outcome = await pipeline.ReadAsync(Image.EncodedBytes, cancellationToken);
            ShowOutcome(outcome);
            State = ImageReadState.Done;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            State = ImageReadState.Interrupted;
        }
        catch (ImageReadException exception)
        {
            Fail(exception.Message);
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
            Fail(UnexpectedErrorPrefix + exception.Message);
        }
    }

    private static string CreateTitle(int number, int count)
    {
        return count == 1 ? SingleTitle : string.Format(CultureInfo.CurrentCulture, TitleFormat, number, count);
    }

    [RelayCommand]
    private void CopyAllText()
    {
        actions.Copy(string.Join(Environment.NewLine, TextRows.Select(row => row.Text)));
    }

    private void ShowOutcome(ImageReadOutcome outcome)
    {
        BarcodeRows =
        [
            .. outcome.Barcodes.Select(barcode => CreateRow(
                string.Format(CultureInfo.CurrentCulture, BarcodeLabelFormat, barcode.FormatName, barcode.Text),
                barcode.Text))
        ];
        TextRows = [.. outcome.TextLines.Select(line => CreateRow(line, line))];
        ProblemMessage = string.Join(ProblemSeparator, new[] { outcome.BarcodeProblem, outcome.TextProblem }.OfType<string>());
        ScaleNote = outcome.ScaleNote ?? string.Empty;
    }

    private ImageReadRowViewModel CreateRow(string label, string text)
    {
        return new ImageReadRowViewModel(label, text, actions.Copy, InsertAfterImage);
    }

    private void InsertAfterImage(string text)
    {
        actions.InsertAfter(Image, text);
    }

    private void Fail(string message)
    {
        BarcodeRows = [];
        TextRows = [];
        ProblemMessage = string.Empty;
        ScaleNote = string.Empty;
        ErrorMessage = message;
        State = ImageReadState.Failed;
    }
}
