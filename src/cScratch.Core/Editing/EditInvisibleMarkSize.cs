namespace cScratch.Core.Editing;

/// <summary>Sizes a dot or ring so it never outgrows the cell it marks.</summary>
public static class EditInvisibleMarkSize
{
    /// <summary>The nominal diameter, shrunk to the cell's width when the cell is narrower; zero when the cell has no usable width.</summary>
    public static double Fit(double nominalDiameter, double cellWidth)
    {
        if (!double.IsFinite(nominalDiameter) || !double.IsFinite(cellWidth) || cellWidth <= 0)
        {
            return 0;
        }

        return Math.Min(Math.Max(0, nominalDiameter), cellWidth);
    }
}
