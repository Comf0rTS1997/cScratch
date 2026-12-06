namespace cScratch.Core.Diff;

/// <summary>Line diff by Myers over interned line ids, with similarity pairing and token-level highlights; stateless and thread-safe.</summary>
public sealed class TextDiffer : ITextDiffer
{
    private const int SingleLine = 1;

    private readonly TextDiffLimits limits;

    public TextDiffer()
        : this(TextDiffLimits.Default)
    {
    }

    internal TextDiffer(TextDiffLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        this.limits = limits;
    }

    public TextDiffResult Diff(string left, string right, TextDiffOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(options);
        if (!Enum.IsDefined(options.Granularity))
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.Granularity, "Unknown inline diff granularity.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        TextDiffLineTable leftLines = TextDiffLineTable.Split(left, cancellationToken);
        TextDiffLineTable rightLines = TextDiffLineTable.Split(right, cancellationToken);
        TextDiffInternedLines ids = new TextDiffLineInterner(options).Intern(leftLines, rightLines, cancellationToken);
        bool[] leftChanged = new bool[leftLines.Count];
        bool[] rightChanged = new bool[rightLines.Count];
        TextDiffMyers myers = new(limits.MaxExactGapLength, cancellationToken);
        bool isExact = TextDiffLineMatcher.Match(ids, leftChanged, rightChanged, myers, limits.MaxLineWork);

        TextDiffSimilarity similarity = new(options.IgnoreCase);
        TextDiffLinePairer pairer = new(leftLines, rightLines, similarity, limits.MaxAlignmentCells, cancellationToken);
        TextDiffInlineRefiner refiner = new(leftLines, rightLines, new TextDiffTokenizer(options), myers, limits);

        // Two single-line selections should always compare side by side, however different they are.
        bool forceSinglePair = leftLines.Count == SingleLine && rightLines.Count == SingleLine;
        TextDiffRowBuilder builder = new(leftLines, rightLines, pairer, refiner, forceSinglePair, cancellationToken);
        TextDiffRow[] rows = builder.Build(leftChanged, rightChanged);
        return new TextDiffResult(rows, builder.Statistics, !isExact || refiner.IsApproximate);
    }
}
