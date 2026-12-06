namespace cScratch.Core.Settings;

/// <summary>How the editor lays out tabs as the user chose it: a width in spaces and whether tabs align to tab stops, always within the supported range.</summary>
public sealed record AppTabLayout
{
    public const int DefaultWidth = 4;
    public const int MinWidth = 1;
    public const int MaxWidth = 16;

    private AppTabLayout(int width, bool alignToStops)
    {
        Width = width;
        AlignToStops = alignToStops;
    }

    public static AppTabLayout Default { get; } = new(DefaultWidth, false);

    /// <summary>Width of a tab, or the distance between tab stops, in spaces of the editor font.</summary>
    public int Width { get; }

    /// <summary>False gives every tab the same width; true moves a tab to the next tab stop, one every Width spaces.</summary>
    public bool AlignToStops { get; }

    public static AppTabLayout Create(int width, bool alignToStops)
    {
        return new AppTabLayout(ClampWidth(width), alignToStops);
    }

    /// <summary>Limits the width to the supported range and rounds it to whole spaces; NaN becomes the default width.</summary>
    public static int ClampWidth(double width)
    {
        return double.IsNaN(width) ? DefaultWidth : (int)Math.Round(Math.Clamp(width, MinWidth, MaxWidth), MidpointRounding.AwayFromZero);
    }
}
