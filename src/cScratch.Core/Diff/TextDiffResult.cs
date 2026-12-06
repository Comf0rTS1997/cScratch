namespace cScratch.Core.Diff;

/// <summary>Side-by-side rows ready for a virtualized view, plus summary statistics.</summary>
public sealed class TextDiffResult
{
    internal TextDiffResult(IReadOnlyList<TextDiffRow> rows, TextDiffStatistics statistics, bool isApproximate)
    {
        Rows = rows;
        Statistics = statistics;
        IsApproximate = isApproximate;
    }

    /// <summary>Every line of both inputs in display order; collapse with TextDiffRowCollapser for a compact view.</summary>
    public IReadOnlyList<TextDiffRow> Rows { get; }

    public TextDiffStatistics Statistics { get; }

    /// <summary>True when no line was inserted, deleted or modified under the chosen options.</summary>
    public bool IsIdentical => Statistics.LinesAdded == 0 && Statistics.LinesDeleted == 0 && Statistics.LinesModified == 0;

    /// <summary>True when cost limits forced a coarser, possibly non-minimal alignment or highlighting.</summary>
    public bool IsApproximate { get; }
}
