using cScratch.Core.Editing;
using cScratch.Core.Settings;

namespace cScratch.Editor;

public sealed partial class CanvasEditor
{
    private const double TextPaddingLeft = 6;
    private const double TextPaddingRight = 6;
    private const double GutterMinWidth = 40;
    private const double GutterPaddingLeft = 8;
    private const double GutterPaddingRight = 6;
    private const int MinimumGutterDigits = 2;
    private const int MinimumWrapCells = 4;
    private const double GutterWidthTolerance = 0.01;
    private const string NegativePaddingMessage = "The extra bottom padding must be a finite number that is not negative.";

    private AppEditorFont editorFont = AppEditorFont.Default;
    private double baseFontSize = AppEditorFont.DefaultSize;
    private double zoomFactor = EditZoom.Default;
    private bool isWordWrapEnabled = true;
    private AppTabLayout tabLayout = AppTabLayout.Default;
    private bool showInvisibles;
    private bool isLineNumberGutterEnabled = DefaultLineNumberGutterEnabled;
    private double extraBottomPadding;
    private double gutterWidth;

    /// <summary>Text size multiplier; 1.0 is 100 percent. Set it on the UI thread.</summary>
    public double ZoomFactor
    {
        get => zoomFactor;
        set
        {
            double clamped = EditZoom.Clamp(value);
            if (clamped == zoomFactor)
            {
                return;
            }

            zoomFactor = clamped;
            ApplyFont();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Family and base size of the text and the line numbers; the zoom factor scales the size. Set it on the UI thread.</summary>
    public AppEditorFont EditorFont
    {
        get => editorFont;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value == editorFont)
            {
                return;
            }

            editorFont = value;
            baseFontSize = value.Size;
            ApplyFont();
        }
    }

    /// <summary>Wraps long lines at the editor width when true, the default; otherwise lines scroll horizontally.</summary>
    public bool IsWordWrapEnabled
    {
        get => isWordWrapEnabled;
        set
        {
            if (value == isWordWrapEnabled)
            {
                return;
            }

            isWordWrapEnabled = value;
            ResetLayoutKeepingTop();
        }
    }

    /// <summary>Width of a tab and whether tabs align to tab stops, in the same type and limits the settings use.</summary>
    public AppTabLayout TabLayout
    {
        get => tabLayout;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value == tabLayout)
            {
                return;
            }

            tabLayout = value;
            ResetLayoutKeepingTop();
        }
    }

    /// <summary>Width of a tab in spaces of the editor font; wherever a tab sits it has this width unless AlignTabsToTabStops is on.</summary>
    public int TabWidth
    {
        get => tabLayout.Width;
        set => TabLayout = AppTabLayout.Create(value, tabLayout.AlignToStops);
    }

    /// <summary>False gives every tab the same width, which is the default; true ends each tab at the next stop, one every TabWidth spaces.</summary>
    public bool AlignTabsToTabStops
    {
        get => tabLayout.AlignToStops;
        set => TabLayout = AppTabLayout.Create(tabLayout.Width, value);
    }

    /// <summary>Draws marks for spaces, tabs, unusual spaces and invisible characters at the position of each character.</summary>
    public bool ShowInvisibles
    {
        get => showInvisibles;
        set
        {
            showInvisibles = value;
            Surface.Invalidate();
        }
    }

    /// <summary>Single switch for the line-number gutter.</summary>
    public bool IsLineNumberGutterEnabled
    {
        get => isLineNumberGutterEnabled;
        set
        {
            if (value == isLineNumberGutterEnabled)
            {
                return;
            }

            isLineNumberGutterEnabled = value;
            UpdateGutterWidth();
            ResetLayoutKeepingTop();
        }
    }

    /// <summary>Extra room below the text so the last lines can scroll above a floating bar; the gutter stays aligned to the top.</summary>
    public double ExtraBottomPadding
    {
        get => extraBottomPadding;
        set
        {
            if (!double.IsFinite(value) || value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, NegativePaddingMessage);
            }

            extraBottomPadding = value;
            SyncScrollBars();
            Surface.Invalidate();
        }
    }

    /// <summary>Surface x of the left edge of the unscrolled text.</summary>
    private double TextLeft => gutterWidth + TextPaddingLeft;

    private double GutterScale => measurer.FontSize / AppEditorFont.DefaultSize;

    /// <summary>Width the text wraps at, or zero while the surface has no size yet.</summary>
    private double WrapWidth => surfaceWidth > 0 ? Math.Max(MinimumWrapCells * measurer.SpaceWidth, surfaceWidth - TextLeft - TextPaddingRight) : 0;

    private EditLayoutOptions CreateLayoutOptions()
    {
        return new EditLayoutOptions(isWordWrapEnabled ? WrapWidth : 0, tabLayout.Width, tabLayout.AlignToStops);
    }

    private void ApplyFont()
    {
        measurer.SetFont(editorFont.FamilyChain, baseFontSize * zoomFactor);
        UpdateGutterWidth();
        ResetLayoutKeepingTop();
    }

    /// <summary>Sizes the gutter for the number of digits of the last line; true when its width changed.</summary>
    private bool UpdateGutterWidth()
    {
        double width = 0;
        if (isLineNumberGutterEnabled)
        {
            int digits = Math.Max(MinimumGutterDigits, document.Lines.LineCount.ToString(System.Globalization.CultureInfo.InvariantCulture).Length);
            double scale = GutterScale;
            width = Math.Max(GutterMinWidth * scale, digits * measurer.DigitWidth + (GutterPaddingLeft + GutterPaddingRight) * scale);
        }

        bool changed = Math.Abs(width - gutterWidth) > GutterWidthTolerance;
        gutterWidth = width;
        return changed;
    }

    /// <summary>Measures everything again with the current options and keeps the text at the top of the view where it was.</summary>
    private void ResetLayoutKeepingTop()
    {
        ScrollAnchor anchor = CaptureScrollAnchor();
        layoutMap.Reset(CreateLayoutOptions());
        RestoreScrollAnchor(anchor);
        SyncScrollBars();
        isDrawFailureReported = false;
        Surface.Invalidate();
    }
}
