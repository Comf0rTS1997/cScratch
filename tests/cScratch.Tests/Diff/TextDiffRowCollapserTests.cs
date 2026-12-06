using cScratch.Core.Diff;

namespace cScratch.Tests.Diff;

public sealed class TextDiffRowCollapserTests
{
    private const int LineCount = 20;
    private const int ChangedLine = 10;
    private const int Context = TextDiffRowCollapser.DefaultContextLines;

    private readonly TextDiffer differ = new();

    [Fact]
    public void CollapseUnchanged_KeepsContextAroundTheChange()
    {
        TextDiffResult result = DiffWithChangesAt(ChangedLine);

        IReadOnlyList<TextDiffRow> rows = TextDiffRowCollapser.CollapseUnchanged(result.Rows, Context);

        Assert.Equal("CUUUMUUUC", string.Concat(rows.Select(row => TextDiffTestOptions.KindLetter(row.Kind))));
        AssertPlaceholder(rows[0], 0, 6, 1);
        Assert.Equal([7, 8, 9], rows.Skip(1).Take(Context).Select(row => row.LeftLineNumber ?? 0));
        Assert.Equal([11, 12, 13], rows.Skip(5).Take(Context).Select(row => row.LeftLineNumber ?? 0));
        AssertPlaceholder(rows[8], 13, 7, 14);
    }

    [Fact]
    public void CollapseUnchanged_PlaceholderIndexPointsAtTheFirstHiddenRow()
    {
        TextDiffResult result = DiffWithChangesAt(ChangedLine);

        IReadOnlyList<TextDiffRow> rows = TextDiffRowCollapser.CollapseUnchanged(result.Rows, Context);

        TextDiffRow placeholder = rows[^1];
        TextDiffRow firstHidden = result.Rows[placeholder.CollapsedFirstRowIndex ?? -1];
        Assert.Equal(firstHidden.LeftLineNumber, placeholder.LeftLineNumber);
        Assert.Equal(firstHidden.RightLineNumber, placeholder.RightLineNumber);
        Assert.Null(placeholder.LeftText);
        Assert.Null(placeholder.RightText);
        Assert.Empty(placeholder.LeftSegments);
    }

    [Fact]
    public void CollapseUnchanged_RunHidingOneLine_StaysExpanded()
    {
        // Lines 3 and 11 change, leaving seven unchanged lines between them: three, one hidden, three.
        TextDiffResult result = DiffWithChangesAt(3, 11);

        IReadOnlyList<TextDiffRow> rows = TextDiffRowCollapser.CollapseUnchanged(result.Rows, Context);

        Assert.Equal(7, CountUnchangedBetweenChanges(rows));
    }

    [Fact]
    public void CollapseUnchanged_RunHidingTwoLines_Collapses()
    {
        TextDiffResult result = DiffWithChangesAt(3, 12);

        IReadOnlyList<TextDiffRow> rows = TextDiffRowCollapser.CollapseUnchanged(result.Rows, Context);

        TextDiffRow placeholder = Assert.Single(rows, row => row.Kind == TextDiffRowKind.Collapsed && row.LeftLineNumber == 7);
        Assert.Equal(2, placeholder.CollapsedLineCount);
    }

    [Fact]
    public void CollapseUnchanged_IdenticalTexts_BecomeOnePlaceholder()
    {
        TextDiffResult result = DiffWithChangesAt();

        TextDiffRow placeholder = Assert.Single(TextDiffRowCollapser.CollapseUnchanged(result.Rows, Context));

        AssertPlaceholder(placeholder, 0, LineCount, 1);
    }

    [Fact]
    public void CollapseUnchanged_ZeroContext_HidesEveryUnchangedRow()
    {
        TextDiffResult result = DiffWithChangesAt(ChangedLine);

        IReadOnlyList<TextDiffRow> rows = TextDiffRowCollapser.CollapseUnchanged(result.Rows, 0);

        Assert.Equal("CMC", string.Concat(rows.Select(row => TextDiffTestOptions.KindLetter(row.Kind))));
    }

    [Fact]
    public void CollapseUnchanged_NegativeContext_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TextDiffRowCollapser.CollapseUnchanged([], -1));
    }

    private TextDiffResult DiffWithChangesAt(params int[] changedLines)
    {
        IEnumerable<int> numbers = Enumerable.Range(1, LineCount);
        string left = string.Join('\n', numbers.Select(number => $"line {number}"));
        string right = string.Join('\n', numbers.Select(number => changedLines.Contains(number) ? $"line {number} changed" : $"line {number}"));
        return differ.Diff(left, right, TextDiffTestOptions.Exact, CancellationToken.None);
    }

    private static int CountUnchangedBetweenChanges(IReadOnlyList<TextDiffRow> rows)
    {
        int first = rows.ToList().FindIndex(row => row.Kind == TextDiffRowKind.Modified);
        int last = rows.ToList().FindLastIndex(row => row.Kind == TextDiffRowKind.Modified);
        return rows.Skip(first + 1).Take(last - first - 1).Count(row => row.Kind == TextDiffRowKind.Unchanged);
    }

    private static void AssertPlaceholder(TextDiffRow row, int firstHiddenRowIndex, int hiddenCount, int firstLineNumber)
    {
        Assert.Equal(TextDiffRowKind.Collapsed, row.Kind);
        Assert.Equal(firstHiddenRowIndex, row.CollapsedFirstRowIndex);
        Assert.Equal(hiddenCount, row.CollapsedLineCount);
        Assert.Equal(firstLineNumber, row.LeftLineNumber);
        Assert.Equal(firstLineNumber, row.RightLineNumber);
    }
}
