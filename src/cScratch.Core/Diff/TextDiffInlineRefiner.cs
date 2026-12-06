namespace cScratch.Core.Diff;

/// <summary>Finds the changed characters or words inside paired lines, within per-pair and total work caps.</summary>
internal sealed class TextDiffInlineRefiner
{
    private readonly TextDiffLineTable left;
    private readonly TextDiffLineTable right;
    private readonly TextDiffTokenizer tokenizer;
    private readonly TextDiffMyers myers;
    private readonly TextDiffLimits limits;
    private readonly TextDiffTokenList leftTokens = new();
    private readonly TextDiffTokenList rightTokens = new();
    private readonly List<TextDiffSegment> segments = [];
    private bool[] leftChanged = [];
    private bool[] rightChanged = [];
    private long remainingWork;

    public TextDiffInlineRefiner(TextDiffLineTable left, TextDiffLineTable right, TextDiffTokenizer tokenizer, TextDiffMyers myers, TextDiffLimits limits)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(tokenizer);
        ArgumentNullException.ThrowIfNull(myers);
        ArgumentNullException.ThrowIfNull(limits);

        this.left = left;
        this.right = right;
        this.tokenizer = tokenizer;
        this.myers = myers;
        this.limits = limits;
        remainingWork = limits.MaxInlineTotalWork;
    }

    /// <summary>True once any pair got a coarser highlight than a full token diff.</summary>
    public bool IsApproximate { get; private set; }

    public TextDiffInlineChange Refine(int leftLine, int rightLine)
    {
        int leftLength = left.GetContentLength(leftLine);
        int rightLength = right.GetContentLength(rightLine);
        bool tooLong = leftLength > limits.MaxInlineLineLength || rightLength > limits.MaxInlineLineLength;
        if (tooLong || remainingWork <= 0)
        {
            IsApproximate = true;
            return RefineByCommonEnds(left.GetContent(leftLine), right.GetContent(rightLine));
        }

        tokenizer.BeginPair();
        tokenizer.Tokenize(left.Text, left.GetStart(leftLine), leftLength, leftTokens);
        tokenizer.Tokenize(right.Text, right.GetStart(rightLine), rightLength, rightTokens);
        Span<bool> leftFlags = Rent(ref leftChanged, leftTokens.Count);
        Span<bool> rightFlags = Rent(ref rightChanged, rightTokens.Count);
        long workLimit = Math.Min(limits.MaxInlineLineWork, remainingWork);
        bool isExact = myers.Diff(leftTokens.Ids, rightTokens.Ids, leftFlags, rightFlags, workLimit);
        remainingWork -= myers.LastWork;
        IsApproximate |= !isExact;
        return new TextDiffInlineChange(
            BuildSegments(leftTokens, leftFlags, leftLength, TextDiffSegmentKind.Deleted),
            BuildSegments(rightTokens, rightFlags, rightLength, TextDiffSegmentKind.Inserted));
    }

    /// <summary>Coarse fallback that marks everything between the common prefix and suffix, keeping surrogate pairs whole.</summary>
    private TextDiffInlineChange RefineByCommonEnds(ReadOnlySpan<char> leftText, ReadOnlySpan<char> rightText)
    {
        int prefix = leftText.CommonPrefixLength(rightText);
        if (prefix > 0 && char.IsHighSurrogate(leftText[prefix - 1]))
        {
            prefix--;
        }

        int maxSuffix = Math.Min(leftText.Length, rightText.Length) - prefix;
        int suffix = 0;
        while (suffix < maxSuffix && leftText[^(suffix + 1)] == rightText[^(suffix + 1)])
        {
            suffix++;
        }

        if (suffix > 0 && char.IsLowSurrogate(leftText[^suffix]))
        {
            suffix--;
        }

        return new TextDiffInlineChange(
            BuildEnds(leftText.Length, prefix, suffix, TextDiffSegmentKind.Deleted),
            BuildEnds(rightText.Length, prefix, suffix, TextDiffSegmentKind.Inserted));
    }

    private TextDiffSegment[] BuildEnds(int length, int prefix, int suffix, TextDiffSegmentKind changedKind)
    {
        segments.Clear();
        Append(0, prefix, TextDiffSegmentKind.Unchanged);
        Append(prefix, length - prefix - suffix, changedKind);
        Append(length - suffix, suffix, TextDiffSegmentKind.Unchanged);
        return segments.ToArray();
    }

    private TextDiffSegment[] BuildSegments(TextDiffTokenList tokens, ReadOnlySpan<bool> changed, int lineLength, TextDiffSegmentKind changedKind)
    {
        segments.Clear();
        int cursor = 0;
        for (int token = 0; token < tokens.Count; token++)
        {
            int start = tokens.StartAt(token);
            Append(cursor, start - cursor, TextDiffSegmentKind.Unchanged);
            Append(start, tokens.LengthAt(token), changed[token] ? changedKind : TextDiffSegmentKind.Unchanged);
            cursor = start + tokens.LengthAt(token);
        }

        Append(cursor, lineLength - cursor, TextDiffSegmentKind.Unchanged);
        return segments.ToArray();
    }

    /// <summary>Appends a contiguous segment, merging it into the previous one when the kinds match.</summary>
    private void Append(int offset, int length, TextDiffSegmentKind kind)
    {
        if (length == 0)
        {
            return;
        }

        if (segments.Count > 0 && segments[^1].Kind == kind)
        {
            TextDiffSegment previous = segments[^1];
            segments[^1] = previous with { Length = previous.Length + length };
            return;
        }

        segments.Add(new TextDiffSegment(offset, length, kind));
    }

    private static Span<bool> Rent(ref bool[] buffer, int length)
    {
        if (buffer.Length < length)
        {
            buffer = new bool[Math.Max(length, buffer.Length * 2)];
        }

        return buffer.AsSpan(0, length);
    }
}
