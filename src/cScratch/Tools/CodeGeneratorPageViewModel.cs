using System.ComponentModel;
using cScratch.Core.Tools;
using cScratch.Core.Tools.Barcodes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Media.Imaging;

namespace cScratch.Tools;

/// <summary>Generate code page: QR and other barcodes from the editor text or typed text, with live checks, preview, copy and save.</summary>
public sealed partial class CodeGeneratorPageViewModel : ToolPageViewModel
{
    private const BarcodeErrorCorrection DefaultErrorCorrection = BarcodeErrorCorrection.Medium;
    private const int MatrixModuleSize = 10;
    private const int MatrixMargin = 4;
    private const int LinearModuleSize = 3;
    private const int LinearMargin = 10;
    private const int DefaultLinearHeight = 100;

    // A bigger target is not a sensible barcode, and a text box that large would stall the page.
    private const int MaxPrefillCharacters = 10_000;

    // The preview is decoded at most this wide, in device-independent pixels; the file and clipboard copies keep full size.
    private const int PreviewDecodeWidth = 480;

    private static readonly TimeSpan RegenerateDelay = TimeSpan.FromMilliseconds(250);

    private static readonly IReadOnlyList<ToolOption<BarcodeErrorCorrection>> ErrorCorrectionOptions =
    [
        new(BarcodeErrorCorrection.Low, "Low"),
        new(BarcodeErrorCorrection.Medium, "Medium"),
        new(BarcodeErrorCorrection.Quartile, "Quartile"),
        new(BarcodeErrorCorrection.High, "High")
    ];

    private readonly IBarcodeGenerator generator;
    private readonly IToolClipboard clipboard;
    private readonly IToolFileSaver fileSaver;
    private readonly ToolLatestRun previewRun = new();
    private readonly IReadOnlyList<BarcodeFormatDescriptor> formats;
    private BarcodeDimension appliedDimension = BarcodeDimension.Matrix;
    private CodeRendering? rendering;
    private bool followsTarget = true;
    private bool isSyncingText;

    public CodeGeneratorPageViewModel(
        ToolTargetTracker target,
        IBarcodeCatalog catalog,
        IBarcodeGenerator generator,
        IToolClipboard clipboard,
        IToolFileSaver fileSaver)
        : base(target)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        this.generator = generator;
        this.clipboard = clipboard;
        this.fileSaver = fileSaver;
        formats = [.. catalog.Formats.Where(format => format.CanGenerate).OrderBy(format => format.Dimension != BarcodeDimension.Matrix)];
        FormatNames = [.. formats.Select(DescribeFormat)];
        ErrorCorrectionNames = ToolOptions.Names(ErrorCorrectionOptions);

        // The text properties come first because the option setters below schedule a preview that reads them.
        SetText(string.Empty);
        Problems = string.Empty;
        TargetNote = string.Empty;
        ImageSizeText = string.Empty;
        InputRule = formats[0].InputRule;
        SelectedErrorCorrectionIndex = ToolOptions.IndexOf(ErrorCorrectionOptions, DefaultErrorCorrection);
        ModuleSize = MatrixModuleSize;
        Margin = MatrixMargin;
        LinearHeight = DefaultLinearHeight;
        ImageWidth = double.NaN;
        ImageHeight = double.NaN;
    }

    public IReadOnlyList<string> FormatNames { get; }

    public IReadOnlyList<string> ErrorCorrectionNames { get; }

    public double MinModuleSize => BarcodeLimits.MinModuleSize;

    public double MaxModuleSize => BarcodeLimits.MaxModuleSize;

    public double MinMargin => BarcodeLimits.MinMargin;

    public double MaxMargin => BarcodeLimits.MaxMargin;

    public double MinLinearHeight => BarcodeLimits.MinLinearHeight;

    public double MaxLinearHeight => BarcodeLimits.MaxLinearHeight;

    public double MinImageSide => BarcodeLimits.MinImageSide;

    public double MaxImageSide => BarcodeLimits.MaxImageSide;

    public bool IsModuleSizeEditable => !CreateRequest().SizeDecidesModuleSize;

    public bool IsLinearHeightEditable => !CreateRequest().SizeDecidesLinearHeight;

    public string SizeOverrideHint => DescribeSizeOverrides(CreateRequest());

    public bool HasSizeOverrideHint => SizeOverrideHint.Length > 0;

    public bool ShowErrorCorrection => SelectedFormat.Format is BarcodeFormat.QrCode or BarcodeFormat.Aztec or BarcodeFormat.Pdf417;

    public bool ShowLinearHeight => SelectedFormat.Dimension == BarcodeDimension.Linear;

    public bool HasTargetNote => TargetNote.Length > 0;

    public bool HasProblems => Problems.Length > 0;

    public bool HasPreview => Preview is not null;

    public bool ShowStatus => IsBusy || ImageSizeText.Length > 0;

    private BarcodeFormatDescriptor SelectedFormat => formats[Math.Clamp(SelectedFormatIndex, 0, formats.Count - 1)];

    [ObservableProperty]
    public partial int SelectedFormatIndex { get; set; }

    [ObservableProperty]
    public partial string Text { get; set; }

    [ObservableProperty]
    public partial int SelectedErrorCorrectionIndex { get; set; }

    [ObservableProperty]
    public partial double ModuleSize { get; set; }

    [ObservableProperty]
    public partial double Margin { get; set; }

    [ObservableProperty]
    public partial double LinearHeight { get; set; }

    /// <summary>The output width in pixels; NaN means Auto.</summary>
    [ObservableProperty]
    public partial double ImageWidth { get; set; }

    /// <summary>The output height in pixels; NaN means Auto.</summary>
    [ObservableProperty]
    public partial double ImageHeight { get; set; }

    /// <summary>What the chosen symbology accepts, shown under the text box.</summary>
    [ObservableProperty]
    public partial string InputRule { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTargetNote))]
    public partial string TargetNote { get; private set; }

    /// <summary>The problems Validate found with the current input, one per line.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblems))]
    public partial string Problems { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPreview))]
    [NotifyCanExecuteChangedFor(nameof(CopyImageCommand), nameof(CopySvgCommand), nameof(SavePngCommand))]
    public partial BitmapImage? Preview { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowStatus))]
    public partial string ImageSizeText { get; private set; }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(IsBusy))
        {
            OnPropertyChanged(nameof(ShowStatus));
        }
    }

    protected override void OnActivated()
    {
        if (followsTarget)
        {
            SyncFromTarget();
        }

        ScheduleRegenerate(TimeSpan.Zero);
    }

    protected override void OnDeactivated()
    {
        previewRun.Cancel();
    }

    protected override void OnTargetChanged()
    {
        if (followsTarget)
        {
            SyncFromTarget();
        }
    }

    partial void OnSelectedFormatIndexChanged(int value)
    {
        BarcodeFormatDescriptor format = SelectedFormat;
        InputRule = format.InputRule;
        OnPropertyChanged(nameof(ShowErrorCorrection));
        OnPropertyChanged(nameof(ShowLinearHeight));
        ApplyDimensionDefaults(format.Dimension);
        NotifySizeOverridesChanged();
        ScheduleRegenerate(RegenerateDelay);
    }

    partial void OnTextChanged(string value)
    {
        // Typing takes the box over from the editor until the user asks for the editor text again.
        if (!isSyncingText)
        {
            followsTarget = false;
        }

        ScheduleRegenerate(RegenerateDelay);
    }

    partial void OnSelectedErrorCorrectionIndexChanged(int value)
    {
        ScheduleRegenerate(RegenerateDelay);
    }

    partial void OnModuleSizeChanged(double value)
    {
        ScheduleRegenerate(RegenerateDelay);
    }

    partial void OnMarginChanged(double value)
    {
        ScheduleRegenerate(RegenerateDelay);
    }

    partial void OnLinearHeightChanged(double value)
    {
        ScheduleRegenerate(RegenerateDelay);
    }

    partial void OnImageWidthChanged(double value)
    {
        NotifySizeOverridesChanged();
        ScheduleRegenerate(RegenerateDelay);
    }

    partial void OnImageHeightChanged(double value)
    {
        NotifySizeOverridesChanged();
        ScheduleRegenerate(RegenerateDelay);
    }

    private static string DescribeFormat(BarcodeFormatDescriptor format)
    {
        string dimension = format.Dimension == BarcodeDimension.Matrix ? "2D" : "1D";
        return $"{format.DisplayName} ({dimension})";
    }

    private static int ToInt(double value, int fallback, int minimum, int maximum)
    {
        return double.IsNaN(value) ? fallback : (int)Math.Clamp(Math.Round(value), minimum, maximum);
    }

    private static int? ToOptionalInt(double value, int minimum, int maximum)
    {
        return double.IsNaN(value) ? null : (int)Math.Clamp(Math.Round(value), minimum, maximum);
    }

    private static string DescribeSizeOverrides(BarcodeGenerateRequest request)
    {
        List<string> overridden = [];
        if (request.SizeDecidesModuleSize)
        {
            overridden.Add("pixels per module");
        }

        if (request.SizeDecidesLinearHeight)
        {
            overridden.Add("bar height");
        }

        return overridden.Count == 0 ? string.Empty : $"The image size overrides {string.Join(" and ", overridden)}.";
    }

    private bool CanExport()
    {
        return HasPreview;
    }

    [RelayCommand]
    private void UseEditorText()
    {
        followsTarget = true;
        SyncFromTarget();
    }

    [RelayCommand(CanExecute = nameof(CanExport))]
    private Task CopyImageAsync()
    {
        return RunReportedAsync(async token => await clipboard.SetPngAsync(await GetCurrentPngAsync(token)));
    }

    [RelayCommand(CanExecute = nameof(CanExport))]
    private Task CopySvgAsync()
    {
        return RunReportedAsync(async token =>
        {
            BarcodeGenerateRequest request = CreateRequest();
            string svg = await Task.Run(() => generator.GenerateSvg(request), token);
            clipboard.SetText(svg);
        });
    }

    [RelayCommand(CanExecute = nameof(CanExport))]
    private Task SavePngAsync()
    {
        string fileName = SelectedFormat.DisplayName;
        return RunReportedAsync(async token => await fileSaver.SavePngAsync(await GetCurrentPngAsync(token), fileName));
    }

    private void ApplyDimensionDefaults(BarcodeDimension dimension)
    {
        if (dimension == appliedDimension)
        {
            return;
        }

        appliedDimension = dimension;
        ModuleSize = dimension == BarcodeDimension.Matrix ? MatrixModuleSize : LinearModuleSize;
        Margin = dimension == BarcodeDimension.Matrix ? MatrixMargin : LinearMargin;
    }

    private void SyncFromTarget()
    {
        TargetNote = string.Empty;
        if (!Target.HasSingleTarget)
        {
            return;
        }

        if (Target.TargetLength > MaxPrefillCharacters)
        {
            SetText(string.Empty);
            TargetNote = $"The text is over {MaxPrefillCharacters:N0} characters, too long for a code. Select less text or type it here.";
            return;
        }

        if (Target.TryCapture(out ToolTargetSnapshot? snapshot))
        {
            SetText(snapshot.Target.Text);
        }
    }

    private void SetText(string text)
    {
        isSyncingText = true;
        try
        {
            Text = text;
        }
        finally
        {
            isSyncingText = false;
        }
    }

    private BarcodeGenerateRequest CreateRequest()
    {
        return new BarcodeGenerateRequest(
            SelectedFormat.Format,
            Text,
            ToInt(ModuleSize, MatrixModuleSize, BarcodeLimits.MinModuleSize, BarcodeLimits.MaxModuleSize),
            ToInt(Margin, MatrixMargin, BarcodeLimits.MinMargin, BarcodeLimits.MaxMargin),
            ToInt(LinearHeight, DefaultLinearHeight, BarcodeLimits.MinLinearHeight, BarcodeLimits.MaxLinearHeight),
            ToolOptions.ValueAt(ErrorCorrectionOptions, SelectedErrorCorrectionIndex),
            BarcodeColor.Black,
            BarcodeColor.White,
            ToOptionalInt(ImageWidth, BarcodeLimits.MinImageSide, BarcodeLimits.MaxImageSide),
            ToOptionalInt(ImageHeight, BarcodeLimits.MinImageSide, BarcodeLimits.MaxImageSide));
    }

    private void NotifySizeOverridesChanged()
    {
        OnPropertyChanged(nameof(IsModuleSizeEditable));
        OnPropertyChanged(nameof(IsLinearHeightEditable));
        OnPropertyChanged(nameof(SizeOverrideHint));
        OnPropertyChanged(nameof(HasSizeOverrideHint));
    }

    private void ScheduleRegenerate(TimeSpan delay)
    {
        if (!IsActive)
        {
            return;
        }

        CancellationToken cancellationToken = previewRun.Restart();

        // RunReportedAsync reports every failure itself, so the task never faults and needs no observer.
        _ = RunReportedAsync(token => RegenerateAsync(delay, token), cancellationToken);
    }

    private async Task RegenerateAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        await Task.Delay(delay, cancellationToken);
        BarcodeGenerateRequest request = CreateRequest();
        IReadOnlyList<string> problems = await Task.Run(() => generator.Validate(request), cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        Problems = string.Join(Environment.NewLine, problems);
        if (problems.Count > 0)
        {
            ClearPreview();
            return;
        }

        byte[] png;
        try
        {
            png = await Task.Run(() => generator.GeneratePng(request), cancellationToken);
        }
        catch (BarcodeException)
        {
            ClearPreviewUnlessCancelled(cancellationToken);
            throw;
        }

        BitmapImage bitmap = await ToolPng.ToBitmapAsync(png, PreviewDecodeWidth);
        cancellationToken.ThrowIfCancellationRequested();
        rendering = new CodeRendering(request, png);
        Preview = bitmap;
        ImageSizeText = DescribeSize(png);
    }

    private static string DescribeSize(byte[] png)
    {
        (int width, int height) = ToolPng.ReadSize(png);
        return $"{width:N0} × {height:N0} pixels";
    }

    private void ClearPreviewUnlessCancelled(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        ClearPreview();
    }

    private void ClearPreview()
    {
        rendering = null;
        Preview = null;
        ImageSizeText = string.Empty;
    }

    private async Task<byte[]> GetCurrentPngAsync(CancellationToken cancellationToken)
    {
        BarcodeGenerateRequest request = CreateRequest();
        if (rendering is { } current && current.Request == request)
        {
            return current.Png;
        }

        return await Task.Run(() => generator.GeneratePng(request), cancellationToken);
    }

    private sealed record CodeRendering(BarcodeGenerateRequest Request, byte[] Png);
}
