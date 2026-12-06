using cScratch.Core.Editing;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;

namespace cScratch.Editor;

/// <summary>Measures text with DirectWrite through Win2D for the canvas editor's layout and creates the text layouts it draws.</summary>
internal sealed class CanvasEditorTextMeasurer : IEditTextMeasurer
{
    /// <summary>Layout box that never limits an unwrapped run; wrapping is done by the editor's own layout.</summary>
    private const float UnboundedExtent = 1_000_000f;

    private const string SpaceSample = " ";
    private const string DigitSample = "0";
    private const string HeightSample = "Mg";
    private const char FamilySeparator = ',';

    private static readonly Lazy<HashSet<string>> installedFamilies = new(() => new HashSet<string>(CanvasTextFormat.GetSystemFontFamilies(), StringComparer.OrdinalIgnoreCase));

    private readonly ICanvasResourceCreator device;
    private CanvasTextFormat format;
    private CanvasTextFormat gutterFormat;

    public CanvasEditorTextMeasurer(ICanvasResourceCreator device, string familyChain, double fontSize)
    {
        ArgumentNullException.ThrowIfNull(device);
        this.device = device;
        (format, gutterFormat) = CreateFormats(familyChain, fontSize);
        MeasureSamples();
    }

    public double SpaceWidth { get; private set; }

    public double LineHeight { get; private set; }

    public double DigitWidth { get; private set; }

    public double FontSize => format.FontSize;

    /// <summary>Size of the embedded object at a document position, or null when the character there is no object; set by the feature that owns the objects.</summary>
    public Func<int, (double Width, double Height)?>? ObjectSizer { get; set; }

    /// <summary>Right-aligned variant of the text format for the line numbers.</summary>
    public CanvasTextFormat GutterFormat => gutterFormat;

    public void SetFont(string familyChain, double fontSize)
    {
        (format, gutterFormat) = CreateFormats(familyChain, fontSize);
        MeasureSamples();
    }

    public CanvasTextLayout CreateLayout(string text)
    {
        return new CanvasTextLayout(device, text, format, UnboundedExtent, UnboundedExtent);
    }

    public void MeasureClusters(string text, int start, int length, int documentOffset, List<EditTextCluster> clusters)
    {
        if (ObjectSizer is not { } sizer)
        {
            MeasureText(text, start, length, clusters);
            return;
        }

        int end = start + length;
        int runStart = start;
        for (int index = text.IndexOf(EditObjectMarker.Character, start, length); index >= 0; index = index + 1 < end ? text.IndexOf(EditObjectMarker.Character, index + 1, end - index - 1) : -1)
        {
            if (sizer(documentOffset + index - start) is not { } size)
            {
                continue;
            }

            MeasureText(text, runStart, index - runStart, clusters);
            clusters.Add(new EditTextCluster(1, size.Width, true, false, size.Height));
            runStart = index + 1;
        }

        MeasureText(text, runStart, end - runStart, clusters);
    }

    private void MeasureText(string text, int start, int length, List<EditTextCluster> clusters)
    {
        if (length == 0)
        {
            return;
        }

        string segment = start == 0 && length == text.Length ? text : text.Substring(start, length);
        using CanvasTextLayout layout = CreateLayout(segment);
        foreach (CanvasClusterMetrics metrics in layout.ClusterMetrics)
        {
            bool canBreak = metrics.Properties.HasFlag(CanvasClusterProperties.CanWrapLineAfter);
            bool isWhitespace = metrics.Properties.HasFlag(CanvasClusterProperties.Whitespace);
            clusters.Add(new EditTextCluster((int)metrics.CharacterCount, metrics.Width, canBreak, isWhitespace, 0));
        }
    }

    private static (CanvasTextFormat Text, CanvasTextFormat Gutter) CreateFormats(string familyChain, double fontSize)
    {
        string family = ResolveFamily(familyChain);
        return (CreateFormat(family, fontSize, CanvasHorizontalAlignment.Left), CreateFormat(family, fontSize, CanvasHorizontalAlignment.Right));
    }

    private static CanvasTextFormat CreateFormat(string family, double fontSize, CanvasHorizontalAlignment alignment)
    {
        return new CanvasTextFormat
        {
            FontFamily = family,
            FontSize = (float)fontSize,
            WordWrapping = CanvasWordWrapping.NoWrap,
            HorizontalAlignment = alignment,
            VerticalAlignment = CanvasVerticalAlignment.Top,
            Options = CanvasDrawTextOptions.EnableColorFont,
        };
    }

    // DirectWrite takes one family name, so the first installed family of the chain stands in for the XAML-style list.
    private static string ResolveFamily(string familyChain)
    {
        string[] names = familyChain.Split(FamilySeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (string name in names)
        {
            if (installedFamilies.Value.Contains(name))
            {
                return name;
            }
        }

        return names.Length > 0 ? names[0] : familyChain;
    }

    private void MeasureSamples()
    {
        SpaceWidth = MeasureFirstCluster(SpaceSample);
        DigitWidth = MeasureFirstCluster(DigitSample);
        using CanvasTextLayout layout = CreateLayout(HeightSample);
        LineHeight = Math.Ceiling(layout.LayoutBounds.Height);
    }

    private double MeasureFirstCluster(string sample)
    {
        using CanvasTextLayout layout = CreateLayout(sample);
        return layout.ClusterMetrics[0].Width;
    }
}
