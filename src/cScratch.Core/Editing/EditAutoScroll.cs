namespace cScratch.Core.Editing;

/// <summary>Scroll speed while a selection is dragged near or past the top or bottom edge of the viewport.</summary>
public static class EditAutoScroll
{
    /// <summary>Distance to scroll per tick: negative above the top band, positive below the bottom band, zero in between, fastest at the edge or beyond.</summary>
    public static double GetStep(double pointerY, double viewportHeight, double edgeBand, double maxStep)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(edgeBand);
        ArgumentOutOfRangeException.ThrowIfNegative(maxStep);
        if (viewportHeight <= 2 * edgeBand)
        {
            return 0;
        }

        if (pointerY < edgeBand)
        {
            return -Ratio(edgeBand - pointerY, edgeBand) * maxStep;
        }

        double bottomStart = viewportHeight - edgeBand;
        return pointerY > bottomStart ? Ratio(pointerY - bottomStart, edgeBand) * maxStep : 0;
    }

    private static double Ratio(double depth, double edgeBand)
    {
        return Math.Clamp(depth / edgeBand, 0, 1);
    }
}
