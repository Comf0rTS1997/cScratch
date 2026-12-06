namespace cScratch.Core.Diff;

/// <summary>Pairs the deleted and inserted lines of one hunk into modified rows when they are similar enough.</summary>
internal sealed class TextDiffLinePairer
{
    /// <summary>Lines below this bigram similarity show as a deletion plus an insertion instead of a modification.</summary>
    internal const double MinPairSimilarity = 0.5;

    private const int CancellationCheckInterval = 4096;
    private const int SingleLine = 1;

    private readonly TextDiffLineTable left;
    private readonly TextDiffLineTable right;
    private readonly TextDiffSimilarity similarity;
    private readonly int maxAlignmentCells;
    private readonly CancellationToken cancellationToken;
    private double[] scores = [];
    private double[] similarities = [];

    public TextDiffLinePairer(TextDiffLineTable left, TextDiffLineTable right, TextDiffSimilarity similarity, int maxAlignmentCells, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(similarity);
        ArgumentOutOfRangeException.ThrowIfNegative(maxAlignmentCells);

        this.left = left;
        this.right = right;
        this.similarity = similarity;
        this.maxAlignmentCells = maxAlignmentCells;
        this.cancellationToken = cancellationToken;
    }

    /// <summary>Fills pairs with ascending (left, right) line indices; small hunks get the best total similarity, large ones positional pairing.</summary>
    public void Pair(int leftStart, int leftEnd, int rightStart, int rightEnd, bool forceSinglePair, List<(int Left, int Right)> pairs)
    {
        pairs.Clear();
        int deleted = leftEnd - leftStart;
        int inserted = rightEnd - rightStart;
        if (deleted == 0 || inserted == 0)
        {
            return;
        }

        if (forceSinglePair && deleted == SingleLine && inserted == SingleLine)
        {
            pairs.Add((leftStart, rightStart));
            return;
        }

        if ((long)deleted * inserted <= maxAlignmentCells)
        {
            Align(leftStart, deleted, rightStart, inserted, pairs);
            return;
        }

        PairPositionally(leftStart, rightStart, Math.Min(deleted, inserted), pairs);
    }

    /// <summary>Weighted LCS over the hunk where a pair scores its similarity, so an insertion next to an edit cannot shift the pairing.</summary>
    private void Align(int leftStart, int deleted, int rightStart, int inserted, List<(int Left, int Right)> pairs)
    {
        int width = inserted + 1;
        Span<double> score = Rent(ref scores, (deleted + 1) * width);
        Span<double> cell = Rent(ref similarities, deleted * inserted);
        score[..width].Clear();
        for (int i = 1; i <= deleted; i++)
        {
            ReadOnlySpan<char> leftLine = left.GetContent(leftStart + i - 1);
            score[i * width] = 0;
            for (int j = 1; j <= inserted; j++)
            {
                double ratio = similarity.Ratio(leftLine, right.GetContent(rightStart + j - 1));
                cell[((i - 1) * inserted) + j - 1] = ratio;
                double best = Math.Max(score[((i - 1) * width) + j], score[(i * width) + j - 1]);
                if (ratio >= MinPairSimilarity)
                {
                    best = Math.Max(best, score[((i - 1) * width) + j - 1] + ratio);
                }

                score[(i * width) + j] = best;
            }
        }

        Backtrack(score, cell, width, leftStart, deleted, rightStart, inserted, pairs);
    }

    private static void Backtrack(
        ReadOnlySpan<double> score,
        ReadOnlySpan<double> cell,
        int width,
        int leftStart,
        int deleted,
        int rightStart,
        int inserted,
        List<(int Left, int Right)> pairs)
    {
        int i = deleted;
        int j = inserted;
        while (i > 0 && j > 0)
        {
            double ratio = cell[((i - 1) * inserted) + j - 1];
            double current = score[(i * width) + j];
            if (ratio >= MinPairSimilarity && current == score[((i - 1) * width) + j - 1] + ratio)
            {
                pairs.Add((leftStart + i - 1, rightStart + j - 1));
                i--;
                j--;
            }
            else if (current == score[((i - 1) * width) + j])
            {
                i--;
            }
            else
            {
                j--;
            }
        }

        pairs.Reverse();
    }

    private void PairPositionally(int leftStart, int rightStart, int count, List<(int Left, int Right)> pairs)
    {
        for (int offset = 0; offset < count; offset++)
        {
            if (offset % CancellationCheckInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            double ratio = similarity.Ratio(left.GetContent(leftStart + offset), right.GetContent(rightStart + offset));
            if (ratio >= MinPairSimilarity)
            {
                pairs.Add((leftStart + offset, rightStart + offset));
            }
        }
    }

    private static Span<double> Rent(ref double[] buffer, int length)
    {
        if (buffer.Length < length)
        {
            buffer = new double[Math.Max(length, buffer.Length * 2)];
        }

        return buffer.AsSpan(0, length);
    }
}
