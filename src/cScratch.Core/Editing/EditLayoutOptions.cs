namespace cScratch.Core.Editing;

/// <summary>How paragraphs are broken into rows: the width to wrap at, or none, and what width tabs have.</summary>
public sealed record EditLayoutOptions
{
    /// <summary>Tolerance that keeps a cluster ending exactly at the wrap width on its row despite rounding.</summary>
    public const double WrapTolerance = 0.01;

    public EditLayoutOptions(double wrapWidth, int tabWidth, bool alignTabsToStops)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(tabWidth, 1);
        WrapWidth = wrapWidth;
        TabWidth = tabWidth;
        AlignTabsToStops = alignTabsToStops;
    }

    /// <summary>Width in device-independent pixels at which rows wrap; zero, negative or infinite means rows never wrap.</summary>
    public double WrapWidth { get; }

    /// <summary>Width of a tab in spaces.</summary>
    public int TabWidth { get; }

    /// <summary>False gives every tab the same width; true makes a tab end at the next multiple of the tab width, counted from the start of its row.</summary>
    public bool AlignTabsToStops { get; }

    public bool IsWrapping => WrapWidth > 0 && double.IsFinite(WrapWidth);
}
