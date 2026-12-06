namespace cScratch.Core.Editing;

/// <summary>Where the arrow of a tab sits inside the tab's own cell; every part stays between the cell's left and right edge, measured from the left edge.</summary>
public readonly record struct EditInvisibleTabArrow(double LineStart, double LineLength, double HeadStart, double HeadWidth)
{
    /// <summary>Share of the cell each side may give to the margin, so a narrow cell keeps at least half its width for the arrow.</summary>
    private const double MaxMarginShare = 0.25;

    /// <summary>The arrow of a cell with no width, which is not drawn.</summary>
    public static EditInvisibleTabArrow None { get; } = new(0, 0, 0, 0);

    /// <summary>True when the cell has no room for an arrow.</summary>
    public bool IsEmpty => LineLength <= 0;

    /// <summary>Fits the arrow into a cell of the given width; the head shrinks when the cell is narrower than it, and an unusable width gives no arrow.</summary>
    public static EditInvisibleTabArrow Fit(double cellWidth, double margin, double headWidth)
    {
        if (!double.IsFinite(cellWidth) || cellWidth <= 0)
        {
            return None;
        }

        double usedMargin = Math.Min(Math.Max(0, margin), cellWidth * MaxMarginShare);
        double length = cellWidth - 2 * usedMargin;
        double head = Math.Min(Math.Max(0, headWidth), length);
        return new EditInvisibleTabArrow(usedMargin, length, usedMargin + length - head, head);
    }
}
