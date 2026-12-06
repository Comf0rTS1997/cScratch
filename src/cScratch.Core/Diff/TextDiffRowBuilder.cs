namespace cScratch.Core.Diff;

/// <summary>Turns changed-line flags into display rows, pairing each hunk's lines and counting the statistics on the way.</summary>
internal sealed class TextDiffRowBuilder
{
    private const int CancellationCheckInterval = 4096;

    private readonly TextDiffLineTable left;
    private readonly TextDiffLineTable right;
    private readonly TextDiffLinePairer pairer;
    private readonly TextDiffInlineRefiner refiner;
    private readonly bool forceSinglePair;
    private readonly CancellationToken cancellationToken;
    private readonly List<(int Left, int Right)> pairs = [];
    private int linesAdded;
    private int linesDeleted;
    private int linesModified;
    private int linesUnchanged;
    private int charactersAdded;
    private int charactersDeleted;

    /// <param name="forceSinglePair">Pairs a lone deleted line with a lone inserted line even when dissimilar, for single-line inputs.</param>
    public TextDiffRowBuilder(
        TextDiffLineTable left,
        TextDiffLineTable right,
        TextDiffLinePairer pairer,
        TextDiffInlineRefiner refiner,
        bool forceSinglePair,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(pairer);
        ArgumentNullException.ThrowIfNull(refiner);

        this.left = left;
        this.right = right;
        this.pairer = pairer;
        this.refiner = refiner;
        this.forceSinglePair = forceSinglePair;
        this.cancellationToken = cancellationToken;
    }

    public TextDiffStatistics Statistics => new(linesAdded, linesDeleted, linesModified, linesUnchanged, charactersAdded, charactersDeleted);

    public TextDiffRow[] Build(ReadOnlySpan<bool> leftChanged, ReadOnlySpan<bool> rightChanged)
    {
        List<TextDiffRow> rows = new(Math.Max(left.Count, right.Count));
        int leftLine = 0;
        int rightLine = 0;
        int step = 0;
        while (leftLine < left.Count || rightLine < right.Count)
        {
            if (step++ % CancellationCheckInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            bool bothKept = leftLine < left.Count && rightLine < right.Count && !leftChanged[leftLine] && !rightChanged[rightLine];
            if (bothKept)
            {
                rows.Add(TextDiffRow.Unchanged(left, leftLine, right, rightLine));
                linesUnchanged++;
                leftLine++;
                rightLine++;
                continue;
            }

            int leftEnd = RunEnd(leftChanged, leftLine);
            int rightEnd = RunEnd(rightChanged, rightLine);
            if (leftEnd == leftLine && rightEnd == rightLine)
            {
                throw new InvalidOperationException("The changed-line flags leave an unchanged line without a counterpart.");
            }

            AppendHunk(rows, leftLine, leftEnd, rightLine, rightEnd);
            leftLine = leftEnd;
            rightLine = rightEnd;
        }

        return rows.ToArray();
    }

    private static int RunEnd(ReadOnlySpan<bool> changed, int start)
    {
        int length = changed[start..].IndexOf(false);
        return length < 0 ? changed.Length : start + length;
    }

    /// <summary>Emits each pair as a modified row, preceded by the unpaired deletions and then insertions before it.</summary>
    private void AppendHunk(List<TextDiffRow> rows, int leftStart, int leftEnd, int rightStart, int rightEnd)
    {
        pairer.Pair(leftStart, leftEnd, rightStart, rightEnd, forceSinglePair, pairs);
        int leftCursor = leftStart;
        int rightCursor = rightStart;
        foreach ((int leftLine, int rightLine) in pairs)
        {
            AppendDeleted(rows, leftCursor, leftLine);
            AppendInserted(rows, rightCursor, rightLine);
            AppendModified(rows, leftLine, rightLine);
            leftCursor = leftLine + 1;
            rightCursor = rightLine + 1;
        }

        AppendDeleted(rows, leftCursor, leftEnd);
        AppendInserted(rows, rightCursor, rightEnd);
    }

    private void AppendDeleted(List<TextDiffRow> rows, int start, int end)
    {
        for (int line = start; line < end; line++)
        {
            rows.Add(TextDiffRow.Deleted(left, line));
            linesDeleted++;
            charactersDeleted += left.GetContentLength(line);
        }
    }

    private void AppendInserted(List<TextDiffRow> rows, int start, int end)
    {
        for (int line = start; line < end; line++)
        {
            rows.Add(TextDiffRow.Inserted(right, line));
            linesAdded++;
            charactersAdded += right.GetContentLength(line);
        }
    }

    private void AppendModified(List<TextDiffRow> rows, int leftLine, int rightLine)
    {
        TextDiffInlineChange change = refiner.Refine(leftLine, rightLine);
        rows.Add(TextDiffRow.Modified(left, leftLine, right, rightLine, change));
        linesModified++;
        charactersDeleted += ChangedLength(change.Left);
        charactersAdded += ChangedLength(change.Right);
    }

    private static int ChangedLength(TextDiffSegment[] segments)
    {
        int length = 0;
        foreach (TextDiffSegment segment in segments)
        {
            length += segment.Kind == TextDiffSegmentKind.Unchanged ? 0 : segment.Length;
        }

        return length;
    }
}
