namespace cScratch.Core.Diff;

/// <summary>Myers O(ND) diff over integer ids that switches to patience anchoring once its work budget is spent.</summary>
internal sealed class TextDiffMyers
{
    private const int SingleElement = 1;

    private readonly int maxExactGapLength;
    private readonly CancellationToken cancellationToken;
    private readonly Stack<Box> pending = new();
    private int[] forward = [];
    private int[] reverse = [];
    private long remainingWork;
    private bool isExact;

    /// <param name="maxExactGapLength">Gaps between fallback anchors up to this combined length still get an exact diff.</param>
    public TextDiffMyers(int maxExactGapLength, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxExactGapLength);
        this.maxExactGapLength = maxExactGapLength;
        this.cancellationToken = cancellationToken;
    }

    /// <summary>Work spent by the last Diff call, so callers can share one budget across many calls.</summary>
    public long LastWork { get; private set; }

    /// <summary>Flags the elements outside a common subsequence; returns false when the budget forced a coarser, non-minimal result.</summary>
    public bool Diff(ReadOnlySpan<int> a, ReadOnlySpan<int> b, Span<bool> aChanged, Span<bool> bChanged, long workLimit)
    {
        if (aChanged.Length != a.Length || bChanged.Length != b.Length)
        {
            throw new ArgumentException("Each changed-flag span must match the length of its sequence.");
        }

        aChanged.Clear();
        bChanged.Clear();
        remainingWork = workLimit;
        isExact = true;
        pending.Clear();
        pending.Push(new Box(0, a.Length, 0, b.Length, true));
        while (pending.TryPop(out Box box))
        {
            cancellationToken.ThrowIfCancellationRequested();
            Process(a, b, aChanged, bChanged, box);
        }

        LastWork = workLimit - remainingWork;
        return isExact;
    }

    private void Process(ReadOnlySpan<int> a, ReadOnlySpan<int> b, Span<bool> aChanged, Span<bool> bChanged, Box box)
    {
        Box trimmed = TrimCommonEnds(a, b, box);
        if (trimmed.ALength == 0 || trimmed.BLength == 0)
        {
            MarkAllChanged(aChanged, bChanged, trimmed);
            return;
        }

        if (trimmed.ALength == SingleElement || trimmed.BLength == SingleElement)
        {
            MatchSingle(a, b, aChanged, bChanged, trimmed);
            return;
        }

        if (trimmed.IsBounded && remainingWork <= 0)
        {
            Fallback(a, b, aChanged, bChanged, trimmed);
            return;
        }

        ReadOnlySpan<int> aPart = a[trimmed.ALow..trimmed.AHigh];
        ReadOnlySpan<int> bPart = b[trimmed.BLow..trimmed.BHigh];
        SplitOutcome outcome = FindSplit(aPart, bPart, trimmed.IsBounded, out int splitA, out int splitB);
        if (outcome == SplitOutcome.BudgetSpent)
        {
            Fallback(a, b, aChanged, bChanged, trimmed);
            return;
        }

        if (outcome == SplitOutcome.NothingShared)
        {
            MarkAllChanged(aChanged, bChanged, trimmed);
            return;
        }

        pending.Push(new Box(trimmed.ALow, trimmed.ALow + splitA, trimmed.BLow, trimmed.BLow + splitB, trimmed.IsBounded));
        pending.Push(new Box(trimmed.ALow + splitA, trimmed.AHigh, trimmed.BLow + splitB, trimmed.BHigh, trimmed.IsBounded));
    }

    private SplitOutcome FindSplit(ReadOnlySpan<int> a, ReadOnlySpan<int> b, bool isBounded, out int splitA, out int splitB)
    {
        int length = TextDiffMiddleSnake.BufferLength(a.Length, b.Length);
        EnsureCapacity(length);
        TextDiffMiddleSnake search = new(a, b, forward, reverse);
        splitA = 0;
        splitB = 0;
        for (int d = 0; d < search.MaxRounds; d++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (isBounded && remainingWork - search.Work <= 0)
            {
                remainingWork -= search.Work;
                return SplitOutcome.BudgetSpent;
            }

            if (search.AdvanceForward(d) || search.AdvanceReverse(d))
            {
                remainingWork -= search.Work;
                splitA = search.SplitA;
                splitB = search.SplitB;
                EnsureProgress(splitA, splitB, a.Length, b.Length);
                return SplitOutcome.Found;
            }
        }

        // Any shared element makes D at most n + m - 2, which meets before the last round, so only disjoint inputs get here.
        remainingWork -= search.Work;
        return SplitOutcome.NothingShared;
    }

    private static void EnsureProgress(int splitA, int splitB, int aLength, int bLength)
    {
        bool atStart = splitA == 0 && splitB == 0;
        bool atEnd = splitA == aLength && splitB == bLength;
        if (atStart || atEnd)
        {
            throw new InvalidOperationException("The Myers split point does not divide the problem.");
        }
    }

    private void Fallback(ReadOnlySpan<int> a, ReadOnlySpan<int> b, Span<bool> aChanged, Span<bool> bChanged, Box box)
    {
        isExact = false;
        List<(int A, int B)> anchors = TextDiffPatience.FindAnchors(a[box.ALow..box.AHigh], b[box.BLow..box.BHigh], cancellationToken);
        int aCursor = box.ALow;
        int bCursor = box.BLow;
        foreach ((int anchorA, int anchorB) in anchors)
        {
            ResolveGap(a, b, aChanged, bChanged, new Box(aCursor, box.ALow + anchorA, bCursor, box.BLow + anchorB, false));
            aCursor = box.ALow + anchorA + 1;
            bCursor = box.BLow + anchorB + 1;
        }

        ResolveGap(a, b, aChanged, bChanged, new Box(aCursor, box.AHigh, bCursor, box.BHigh, false));
    }

    private void ResolveGap(ReadOnlySpan<int> a, ReadOnlySpan<int> b, Span<bool> aChanged, Span<bool> bChanged, Box gap)
    {
        if (gap.ALength + gap.BLength <= maxExactGapLength)
        {
            pending.Push(gap);
            return;
        }

        MarkAllChanged(aChanged, bChanged, TrimCommonEnds(a, b, gap));
    }

    private static Box TrimCommonEnds(ReadOnlySpan<int> a, ReadOnlySpan<int> b, Box box)
    {
        int prefix = a[box.ALow..box.AHigh].CommonPrefixLength(b[box.BLow..box.BHigh]);
        int aLow = box.ALow + prefix;
        int bLow = box.BLow + prefix;
        int aHigh = box.AHigh;
        int bHigh = box.BHigh;
        while (aLow < aHigh && bLow < bHigh && a[aHigh - 1] == b[bHigh - 1])
        {
            aHigh--;
            bHigh--;
        }

        return new Box(aLow, aHigh, bLow, bHigh, box.IsBounded);
    }

    private static void MarkAllChanged(Span<bool> aChanged, Span<bool> bChanged, Box box)
    {
        aChanged[box.ALow..box.AHigh].Fill(true);
        bChanged[box.BLow..box.BHigh].Fill(true);
    }

    /// <summary>Solves a box with one element on a side exactly: at most that element can match.</summary>
    private static void MatchSingle(ReadOnlySpan<int> a, ReadOnlySpan<int> b, Span<bool> aChanged, Span<bool> bChanged, Box box)
    {
        MarkAllChanged(aChanged, bChanged, box);
        if (box.ALength == SingleElement)
        {
            int match = b[box.BLow..box.BHigh].IndexOf(a[box.ALow]);
            if (match >= 0)
            {
                aChanged[box.ALow] = false;
                bChanged[box.BLow + match] = false;
            }

            return;
        }

        int matchInA = a[box.ALow..box.AHigh].IndexOf(b[box.BLow]);
        if (matchInA >= 0)
        {
            aChanged[box.ALow + matchInA] = false;
            bChanged[box.BLow] = false;
        }
    }

    private void EnsureCapacity(int length)
    {
        if (forward.Length >= length)
        {
            return;
        }

        int capacity = Math.Max(length, forward.Length * 2);
        forward = new int[capacity];
        reverse = new int[capacity];
    }

    private enum SplitOutcome
    {
        Found,
        BudgetSpent,
        NothingShared
    }

    /// <summary>Half-open index ranges of both sequences; unbounded boxes ignore the work budget because they are small.</summary>
    private readonly record struct Box(int ALow, int AHigh, int BLow, int BHigh, bool IsBounded)
    {
        public int ALength => AHigh - ALow;

        public int BLength => BHigh - BLow;
    }
}
