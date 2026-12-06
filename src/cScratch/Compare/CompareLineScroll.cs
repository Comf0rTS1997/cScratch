namespace cScratch.Compare;

/// <summary>Horizontal scroll state shared by every line presenter of one compare window, so both sides scroll sideways together.</summary>
public sealed class CompareLineScroll
{
    private const double RoundingTolerance = 1;

    private double offset;
    private double contentWidth;
    private double viewportWidth;
    private bool isWrapping;

    /// <summary>Raised when the shared horizontal offset moves.</summary>
    public event EventHandler? OffsetChanged;

    /// <summary>Raised when lines switch between wrapping and horizontal scrolling.</summary>
    public event EventHandler? WrappingChanged;

    /// <summary>Raised when the widest line or the column width changes, so the scroll bar range can follow.</summary>
    public event EventHandler? ExtentChanged;

    public double Offset => offset;

    public bool IsWrapping => isWrapping;

    public double ViewportWidth => viewportWidth;

    public double ScrollableWidth => isWrapping ? 0 : Math.Max(0, contentWidth - viewportWidth);

    public void ScrollTo(double value)
    {
        double clamped = Math.Clamp(value, 0, ScrollableWidth);
        if (clamped == offset)
        {
            return;
        }

        offset = clamped;
        OffsetChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetWrapping(bool value)
    {
        if (value == isWrapping)
        {
            return;
        }

        isWrapping = value;
        WrappingChanged?.Invoke(this, EventArgs.Empty);
        ExtentChanged?.Invoke(this, EventArgs.Empty);
        ScrollTo(offset);
    }

    /// <summary>Starts a new extent from an estimate, since lines that are not realized yet cannot be measured.</summary>
    public void ResetContentWidth(double estimatedWidth)
    {
        contentWidth = estimatedWidth;
        ExtentChanged?.Invoke(this, EventArgs.Empty);
        ScrollTo(offset);
    }

    /// <summary>Grows the extent when a realized line measures wider than anything seen so far.</summary>
    public void ReportContentWidth(double width)
    {
        if (width <= contentWidth)
        {
            return;
        }

        contentWidth = width;
        ExtentChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ReportViewportWidth(double width)
    {
        // Layout rounding can make the two star columns differ by a pixel, which must not ping-pong the extent.
        if (Math.Abs(width - viewportWidth) <= RoundingTolerance)
        {
            return;
        }

        viewportWidth = width;
        ExtentChanged?.Invoke(this, EventArgs.Empty);
        ScrollTo(offset);
    }
}
