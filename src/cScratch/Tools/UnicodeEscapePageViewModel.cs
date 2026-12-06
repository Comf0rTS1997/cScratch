using cScratch.Core.Tools.UnicodeEscapes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.Tools;

/// <summary>Text to Unicode escapes, or back, as a page: the live editor target converted off the UI thread, ready to copy or put back.</summary>
public sealed partial class UnicodeEscapePageViewModel : ToolConvertPageViewModel<UnicodeEscapeConvertOptions>
{
    private const string NoEscapesHint = "The text is unchanged. Escapes look like U+0041, \\u0041, \\u{41}, \\U00000041, &#x41; or &#65;.";

    private readonly UnicodeEscapeConverter converter;

    public UnicodeEscapePageViewModel(
        ToolTargetTracker target,
        UnicodeEscapeDirection direction,
        UnicodeEscapeConverter converter,
        IToolClipboard clipboard)
        : base(target, clipboard)
    {
        this.converter = converter;
        Direction = direction;
        FormatNames = ToolOptions.Names(UnicodeEscapeFormatCatalog.Formats);
        SeparateWithSpaces = true;
    }

    public UnicodeEscapeDirection Direction { get; }

    public bool IsTextToEscapes => Direction == UnicodeEscapeDirection.TextToEscapes;

    public IReadOnlyList<string> FormatNames { get; }

    [ObservableProperty]
    public partial int SelectedFormatIndex { get; set; }

    [ObservableProperty]
    public partial bool SeparateWithSpaces { get; set; }

    [ObservableProperty]
    public partial bool OnlyNonAscii { get; set; }

    protected override UnicodeEscapeConvertOptions CaptureOptions()
    {
        return new UnicodeEscapeConvertOptions(SelectedFormatIndex, SeparateWithSpaces, OnlyNonAscii);
    }

    protected override ToolConvertResult ConvertText(string text, UnicodeEscapeConvertOptions options)
    {
        if (IsTextToEscapes)
        {
            UnicodeEscapeFormat format = ToolOptions.ValueAt(UnicodeEscapeFormatCatalog.Formats, options.FormatIndex);
            return new ToolConvertResult(converter.ToEscapes(text, format, options.SeparateWithSpaces, options.OnlyNonAscii));
        }

        return DecodeEscapes(text);
    }

    partial void OnSelectedFormatIndexChanged(int value)
    {
        OnOptionChanged();
    }

    partial void OnSeparateWithSpacesChanged(bool value)
    {
        OnOptionChanged();
    }

    partial void OnOnlyNonAsciiChanged(bool value)
    {
        OnOptionChanged();
    }

    /// <summary>Gives no result when nothing was found, because the text would come back unchanged and there would be nothing to replace.</summary>
    private ToolConvertResult DecodeEscapes(string text)
    {
        UnicodeEscapeDecoding decoding = converter.ToText(text);
        if (decoding.EscapeCount > 0)
        {
            return new ToolConvertResult(decoding.Text);
        }

        return new ToolConvertResult(string.Empty, text.Length > 0 ? NoEscapesHint : string.Empty);
    }
}
