namespace cScratch.Core.Diff;

/// <summary>One side-by-side display row; line text is sliced from the source on read so huge diffs stay compact.</summary>
public sealed class TextDiffRow
{
    private const int NoLine = -1;

    private readonly TextDiffLineTable? leftLines;
    private readonly TextDiffLineTable? rightLines;
    private readonly int leftIndex;
    private readonly int rightIndex;

    private TextDiffRow(
        TextDiffRowKind kind,
        TextDiffLineTable? leftLines,
        int leftIndex,
        TextDiffLineTable? rightLines,
        int rightIndex,
        TextDiffSegment[] leftSegments,
        TextDiffSegment[] rightSegments)
    {
        Kind = kind;
        this.leftLines = leftLines;
        this.leftIndex = leftIndex;
        this.rightLines = rightLines;
        this.rightIndex = rightIndex;
        LeftSegments = leftSegments;
        RightSegments = rightSegments;
    }

    public TextDiffRowKind Kind { get; }

    /// <summary>1-based left line number; for a collapsed row, the first hidden left line.</summary>
    public int? LeftLineNumber => leftIndex == NoLine ? null : leftIndex + 1;

    /// <summary>1-based right line number; for a collapsed row, the first hidden right line.</summary>
    public int? RightLineNumber => rightIndex == NoLine ? null : rightIndex + 1;

    /// <summary>Left line without its line ending, or null when the row has no left line; allocates on every read.</summary>
    public string? LeftText => leftLines?.GetText(leftIndex);

    /// <summary>Right line without its line ending, or null when the row has no right line; allocates on every read.</summary>
    public string? RightText => rightLines?.GetText(rightIndex);

    /// <summary>Terminator after the left line; a modified row with equal texts but different endings changed only its ending.</summary>
    public TextDiffLineEnding LeftLineEnding => leftLines?.GetLineEnding(leftIndex) ?? TextDiffLineEnding.None;

    /// <summary>Terminator after the right line, or None when the row has no right line.</summary>
    public TextDiffLineEnding RightLineEnding => rightLines?.GetLineEnding(rightIndex) ?? TextDiffLineEnding.None;

    /// <summary>Contiguous segments covering the whole left text of a modified row; empty for every other kind.</summary>
    public IReadOnlyList<TextDiffSegment> LeftSegments { get; }

    /// <summary>Contiguous segments covering the whole right text of a modified row; empty for every other kind.</summary>
    public IReadOnlyList<TextDiffSegment> RightSegments { get; }

    /// <summary>Number of unchanged rows a collapsed placeholder hides; zero for every other kind.</summary>
    public int CollapsedLineCount { get; private init; }

    /// <summary>Index in the uncollapsed row list of the first hidden row, so the UI can expand it; null unless collapsed.</summary>
    public int? CollapsedFirstRowIndex { get; private init; }

    internal static TextDiffRow Unchanged(TextDiffLineTable left, int leftIndex, TextDiffLineTable right, int rightIndex)
    {
        return new TextDiffRow(TextDiffRowKind.Unchanged, left, leftIndex, right, rightIndex, [], []);
    }

    internal static TextDiffRow Deleted(TextDiffLineTable left, int leftIndex)
    {
        return new TextDiffRow(TextDiffRowKind.Deleted, left, leftIndex, null, NoLine, [], []);
    }

    internal static TextDiffRow Inserted(TextDiffLineTable right, int rightIndex)
    {
        return new TextDiffRow(TextDiffRowKind.Inserted, null, NoLine, right, rightIndex, [], []);
    }

    internal static TextDiffRow Modified(TextDiffLineTable left, int leftIndex, TextDiffLineTable right, int rightIndex, TextDiffInlineChange change)
    {
        return new TextDiffRow(TextDiffRowKind.Modified, left, leftIndex, right, rightIndex, change.Left, change.Right);
    }

    internal static TextDiffRow Collapsed(TextDiffRow firstHidden, int firstHiddenRowIndex, int hiddenCount)
    {
        return new TextDiffRow(TextDiffRowKind.Collapsed, null, firstHidden.leftIndex, null, firstHidden.rightIndex, [], [])
        {
            CollapsedLineCount = hiddenCount,
            CollapsedFirstRowIndex = firstHiddenRowIndex
        };
    }
}
