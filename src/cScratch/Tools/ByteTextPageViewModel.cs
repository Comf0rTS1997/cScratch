using cScratch.Core.Tools.ByteText;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.Tools;

/// <summary>Text to hex or binary, or back, as a page: the live editor target converted off the UI thread, ready to copy or put back.</summary>
public sealed partial class ByteTextPageViewModel : ToolConvertPageViewModel<ByteTextConvertOptions>
{
    private readonly ByteTextConverter converter;
    private readonly ByteTextEncodingCatalog encodingCatalog;

    public ByteTextPageViewModel(
        ToolTargetTracker target,
        ByteTextDirection direction,
        ByteTextConverter converter,
        ByteTextEncodingCatalog encodingCatalog,
        IToolClipboard clipboard)
        : base(target, clipboard)
    {
        this.converter = converter;
        this.encodingCatalog = encodingCatalog;
        Direction = direction;
        EncodingNames = encodingCatalog.Encodings.Select(encoding => encoding.DisplayName).ToArray();
        FormatNames = IsTextToBytes ? ToolOptions.Names(ByteTextFormatCatalog.OutputFormats) : ToolOptions.Names(ByteTextFormatCatalog.InputFormats);
        SelectedEncodingIndex = encodingCatalog.IndexOf(ByteTextEncodingCatalog.Utf8CodePage);
        GroupIntoBytes = true;
    }

    public ByteTextDirection Direction { get; }

    public bool IsTextToBytes => Direction == ByteTextDirection.TextToBytes;

    public IReadOnlyList<string> EncodingNames { get; }

    public IReadOnlyList<string> FormatNames { get; }

    [ObservableProperty]
    public partial int SelectedEncodingIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedFormatIndex { get; set; }

    [ObservableProperty]
    public partial bool GroupIntoBytes { get; set; }

    protected override ByteTextConvertOptions CaptureOptions()
    {
        return new ByteTextConvertOptions(SelectedEncodingIndex, SelectedFormatIndex, GroupIntoBytes);
    }

    protected override ToolConvertResult ConvertText(string text, ByteTextConvertOptions options)
    {
        ByteTextEncoding encoding = encodingCatalog.Encodings[Math.Clamp(options.EncodingIndex, 0, encodingCatalog.Encodings.Count - 1)];
        if (IsTextToBytes)
        {
            ByteTextOutputFormat outputFormat = ToolOptions.ValueAt(ByteTextFormatCatalog.OutputFormats, options.FormatIndex);
            return new ToolConvertResult(converter.ToByteText(text, encoding, outputFormat, options.GroupIntoBytes));
        }

        ByteTextInputFormat inputFormat = ToolOptions.ValueAt(ByteTextFormatCatalog.InputFormats, options.FormatIndex);
        return new ToolConvertResult(converter.ToText(text, encoding, inputFormat));
    }

    partial void OnSelectedEncodingIndexChanged(int value)
    {
        OnOptionChanged();
    }

    partial void OnSelectedFormatIndexChanged(int value)
    {
        OnOptionChanged();
    }

    partial void OnGroupIntoBytesChanged(bool value)
    {
        OnOptionChanged();
    }
}
