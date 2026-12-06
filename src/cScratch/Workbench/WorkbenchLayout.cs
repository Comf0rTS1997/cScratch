using cScratch.Core.Settings;

namespace cScratch.Workbench;

/// <summary>The size limits of the workbench panel, in device-independent pixels.</summary>
public static class WorkbenchLayout
{
    public const double MinWidth = 320;
    public const double MaxWindowFraction = 0.7;

    /// <summary>Keeps the width between the minimum and the share of the window the panel may take; the minimum wins in a tiny window.</summary>
    public static double Clamp(double width, double windowWidth)
    {
        double preferred = double.IsFinite(width) ? width : AppSettings.DefaultWorkbenchWidth;
        double maximum = double.IsFinite(windowWidth) ? Math.Max(MinWidth, windowWidth * MaxWindowFraction) : double.PositiveInfinity;
        return Math.Clamp(preferred, MinWidth, maximum);
    }
}
