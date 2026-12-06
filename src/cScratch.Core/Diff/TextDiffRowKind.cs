namespace cScratch.Core.Diff;

/// <summary>What a side-by-side row shows.</summary>
public enum TextDiffRowKind
{
    /// <summary>The same line on both sides.</summary>
    Unchanged,

    /// <summary>A line only on the right side.</summary>
    Inserted,

    /// <summary>A line only on the left side.</summary>
    Deleted,

    /// <summary>A similar line on both sides with intra-line segments.</summary>
    Modified,

    /// <summary>A placeholder for a run of hidden unchanged lines, produced only by TextDiffRowCollapser.</summary>
    Collapsed
}
