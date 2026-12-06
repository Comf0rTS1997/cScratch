namespace cScratch.Core.Diff;

/// <summary>Cost caps that keep pathological inputs bounded; hitting one yields a coarser result flagged as approximate.</summary>
/// <param name="MaxLineWork">Myers work units for the line alignment before patience anchoring takes over.</param>
/// <param name="MaxInlineLineWork">Myers work units for the tokens of one modified line pair.</param>
/// <param name="MaxInlineTotalWork">Myers work units for all modified line pairs together; later pairs get prefix and suffix trimming only.</param>
/// <param name="MaxInlineLineLength">Longer lines skip token diffing and only get prefix and suffix trimming.</param>
/// <param name="MaxAlignmentCells">Hunks with more deleted times inserted lines than this pair lines by position instead of by best similarity.</param>
/// <param name="MaxExactGapLength">Gaps between fallback anchors up to this combined length still get an exact diff.</param>
internal sealed record TextDiffLimits(
    long MaxLineWork,
    long MaxInlineLineWork,
    long MaxInlineTotalWork,
    int MaxInlineLineLength,
    int MaxAlignmentCells,
    int MaxExactGapLength)
{
    // About 0.1 s of optimized Myers each, which still covers thousands of edits among lines present on both sides.
    private const long DefaultMaxLineWork = 50_000_000;
    private const long DefaultMaxInlineLineWork = 1_000_000;
    private const long DefaultMaxInlineTotalWork = 50_000_000;
    private const int DefaultMaxInlineLineLength = 10_000;
    private const int DefaultMaxAlignmentCells = 4_096;
    private const int DefaultMaxExactGapLength = 64;

    public static TextDiffLimits Default { get; } = new(
        DefaultMaxLineWork,
        DefaultMaxInlineLineWork,
        DefaultMaxInlineTotalWork,
        DefaultMaxInlineLineLength,
        DefaultMaxAlignmentCells,
        DefaultMaxExactGapLength);
}
