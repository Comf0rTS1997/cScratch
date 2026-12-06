using cScratch.Core.Diff;

namespace cScratch.Tests.Diff;

public sealed class TextDifferTests
{
    private const TextDiffSegmentKind Same = TextDiffSegmentKind.Unchanged;
    private const TextDiffSegmentKind Added = TextDiffSegmentKind.Inserted;
    private const TextDiffSegmentKind Removed = TextDiffSegmentKind.Deleted;

    private readonly TextDiffer differ = new();

    [Fact]
    public void Diff_IdenticalTexts_AreIdenticalWithNumberedUnchangedRows()
    {
        TextDiffResult result = Diff("a\nb\nc", "a\nb\nc", TextDiffTestOptions.Exact);

        Assert.True(result.IsIdentical);
        Assert.False(result.IsApproximate);
        Assert.Equal("UUU", TextDiffTestOptions.KindsOf(result));
        Assert.Equal([1, 2, 3], result.Rows.Select(row => row.LeftLineNumber ?? 0));
        Assert.Equal([1, 2, 3], result.Rows.Select(row => row.RightLineNumber ?? 0));
        Assert.Equal(new TextDiffStatistics(0, 0, 0, 3, 0, 0), result.Statistics);
    }

    [Fact]
    public void Diff_BothEmpty_HasNoRowsAndIsIdentical()
    {
        TextDiffResult result = Diff(string.Empty, string.Empty, TextDiffTestOptions.Exact);

        Assert.Empty(result.Rows);
        Assert.True(result.IsIdentical);
    }

    [Fact]
    public void Diff_EmptyAgainstText_InsertsEveryLine()
    {
        TextDiffResult result = Diff(string.Empty, "ab\nc", TextDiffTestOptions.Exact);

        Assert.Equal("II", TextDiffTestOptions.KindsOf(result));
        Assert.All(result.Rows, row => Assert.Null(row.LeftLineNumber));
        Assert.All(result.Rows, row => Assert.Null(row.LeftText));
        Assert.Equal(["ab", "c"], result.Rows.Select(row => row.RightText));
        Assert.Equal(new TextDiffStatistics(2, 0, 0, 0, 3, 0), result.Statistics);
        Assert.False(result.IsIdentical);
    }

    [Fact]
    public void Diff_TextAgainstEmpty_DeletesEveryLine()
    {
        TextDiffResult result = Diff("ab\nc", string.Empty, TextDiffTestOptions.Exact);

        Assert.Equal("DD", TextDiffTestOptions.KindsOf(result));
        Assert.All(result.Rows, row => Assert.Null(row.RightLineNumber));
        Assert.Equal(new TextDiffStatistics(0, 2, 0, 0, 0, 3), result.Statistics);
    }

    [Theory]
    [InlineData("b\nc", "a\nb\nc", "IUU")]
    [InlineData("a\nc", "a\nb\nc", "UIU")]
    [InlineData("a\nb\n", "a\nb\nc\n", "UUIU")]
    [InlineData("a\nb\nc", "b\nc", "DUU")]
    [InlineData("a\nb\nc", "a\nc", "UDU")]
    [InlineData("a\nb\nc\n", "a\nb\n", "UUDU")]
    public void Diff_InsertOrDeleteAtStartMiddleAndEnd_ProducesExpectedRows(string left, string right, string expectedKinds)
    {
        TextDiffResult result = Diff(left, right, TextDiffTestOptions.Exact);

        Assert.Equal(expectedKinds, TextDiffTestOptions.KindsOf(result));
        Assert.False(result.IsApproximate);
    }

    [Fact]
    public void Diff_InsertAtStart_NumbersEachSideIndependently()
    {
        TextDiffResult result = Diff("b\nc", "a\nb\nc", TextDiffTestOptions.Exact);

        Assert.Equal([null, 1, 2], result.Rows.Select(row => row.LeftLineNumber));
        Assert.Equal([1, 2, 3], result.Rows.Select(row => row.RightLineNumber));
    }

    [Fact]
    public void Diff_ModifiedLine_HighlightsChangedCharacters()
    {
        TextDiffResult result = Diff("a\nthe quick fox\nc", "a\nthe quick box\nc", TextDiffTestOptions.Exact);

        Assert.Equal("UMU", TextDiffTestOptions.KindsOf(result));
        TextDiffRow row = result.Rows[1];
        Assert.Equal([new(0, 10, Same), new(10, 1, Removed), new(11, 2, Same)], row.LeftSegments);
        Assert.Equal([new(0, 10, Same), new(10, 1, Added), new(11, 2, Same)], row.RightSegments);
        Assert.Equal(new TextDiffStatistics(0, 0, 1, 2, 1, 1), result.Statistics);
        Assert.Equal(2, result.Statistics.CharactersChanged);
    }

    [Fact]
    public void Diff_WordGranularity_HighlightsWholeWords()
    {
        TextDiffResult result = Diff("alpha beta gamma", "alpha delta gamma", TextDiffTestOptions.Words);

        TextDiffRow row = Assert.Single(result.Rows);
        Assert.Equal(TextDiffRowKind.Modified, row.Kind);
        Assert.Equal([new(0, 6, Same), new(6, 4, Removed), new(10, 6, Same)], row.LeftSegments);
        Assert.Equal([new(0, 6, Same), new(6, 5, Added), new(11, 6, Same)], row.RightSegments);
    }

    [Fact]
    public void Diff_CharacterGranularity_SplitsInsideWords()
    {
        TextDiffResult result = Diff("alpha beta gamma", "alpha delta gamma", TextDiffTestOptions.Exact);

        TextDiffRow row = Assert.Single(result.Rows);
        Assert.Contains(new TextDiffSegment(6, 1, Removed), row.LeftSegments);
        Assert.True(row.RightSegments.Count > 3);
    }

    [Fact]
    public void Diff_IgnoreWhitespace_TreatsTrimmedAndCollapsedLinesAsEqual()
    {
        const string left = "a  b\n  c\nd";
        const string right = "a b\nc  \nd";

        Assert.True(Diff(left, right, TextDiffTestOptions.IgnoreWhitespace).IsIdentical);
        Assert.False(Diff(left, right, TextDiffTestOptions.Exact).IsIdentical);
    }

    [Fact]
    public void Diff_IgnoreWhitespace_DoesNotHighlightWhitespaceInModifiedLines()
    {
        TextDiffResult result = Diff("x  =  1", " x = 2", TextDiffTestOptions.IgnoreWhitespace);

        TextDiffRow row = Assert.Single(result.Rows);
        Assert.Equal([new(0, 6, Same), new(6, 1, Removed)], row.LeftSegments);
        Assert.Equal([new(0, 5, Same), new(5, 1, Added)], row.RightSegments);
    }

    [Fact]
    public void Diff_IgnoreCase_TreatsCaseVariantsAsEqualButKeepsBothTexts()
    {
        TextDiffResult result = Diff("Hello\nWORLD", "hello\nworld", TextDiffTestOptions.IgnoreCase);

        Assert.True(result.IsIdentical);
        Assert.Equal("Hello", result.Rows[0].LeftText);
        Assert.Equal("hello", result.Rows[0].RightText);
    }

    [Fact]
    public void Diff_IgnoreCase_HighlightsOnlyRealChanges()
    {
        TextDiffResult result = Diff("Hello World", "hello world!", TextDiffTestOptions.IgnoreCase);

        TextDiffRow row = Assert.Single(result.Rows);
        Assert.Equal([new(0, 11, Same)], row.LeftSegments);
        Assert.Equal([new(0, 11, Same), new(11, 1, Added)], row.RightSegments);
    }

    [Theory]
    [InlineData("a\r\nb\r\nc", "a\nb\nc")]
    [InlineData("a\rb\rc", "a\nb\nc")]
    public void Diff_IgnoreLineEndings_TreatsTerminatorsAsEqual(string left, string right)
    {
        Assert.True(Diff(left, right, TextDiffTestOptions.IgnoreLineEndings).IsIdentical);
    }

    [Fact]
    public void Diff_CrlfAgainstLf_ModifiesOnlyTheLineEndings()
    {
        TextDiffResult result = Diff("a\r\nb\r\nc", "a\nb\nc", TextDiffTestOptions.Exact);

        Assert.Equal("MMU", TextDiffTestOptions.KindsOf(result));
        Assert.Equal(TextDiffLineEnding.CarriageReturnLineFeed, result.Rows[0].LeftLineEnding);
        Assert.Equal(TextDiffLineEnding.LineFeed, result.Rows[0].RightLineEnding);
        Assert.Equal([new(0, 1, Same)], result.Rows[0].LeftSegments);
        Assert.Equal(0, result.Statistics.CharactersChanged);
    }

    [Fact]
    public void Diff_AddedTrailingNewline_ShowsEndingChangeAndEmptyLastLine()
    {
        TextDiffResult result = Diff("a\nb", "a\nb\n", TextDiffTestOptions.Exact);

        Assert.Equal("UMI", TextDiffTestOptions.KindsOf(result));
        Assert.Equal(TextDiffLineEnding.None, result.Rows[1].LeftLineEnding);
        Assert.Equal(TextDiffLineEnding.LineFeed, result.Rows[1].RightLineEnding);
        Assert.Equal(string.Empty, result.Rows[2].RightText);
        Assert.Equal(3, result.Rows[2].RightLineNumber);
    }

    [Fact]
    public void Diff_AddedTrailingNewlineIgnoringLineEndings_OnlyInsertsTheEmptyLine()
    {
        TextDiffResult result = Diff("a\nb", "a\nb\n", TextDiffTestOptions.IgnoreLineEndings);

        Assert.Equal("UUI", TextDiffTestOptions.KindsOf(result));
    }

    [Fact]
    public void Diff_SingleLineInputs_AlwaysProduceOneModifiedRow()
    {
        TextDiffResult result = Diff("foo", "bar", TextDiffTestOptions.Exact);

        TextDiffRow row = Assert.Single(result.Rows);
        Assert.Equal(TextDiffRowKind.Modified, row.Kind);
        Assert.Equal([new(0, 3, Removed)], row.LeftSegments);
        Assert.Equal([new(0, 3, Added)], row.RightSegments);
    }

    [Fact]
    public void Diff_SimilarSingleLines_KeepTheSharedPrefix()
    {
        TextDiffResult result = Diff("hello world", "hello there", TextDiffTestOptions.Exact);

        TextDiffRow row = Assert.Single(result.Rows);
        Assert.Equal(new TextDiffSegment(0, 6, Same), row.LeftSegments[0]);
        Assert.Equal(new TextDiffSegment(0, 6, Same), row.RightSegments[0]);
    }

    [Fact]
    public void Diff_DissimilarLinesInsideLargerText_ShowAsDeleteAndInsert()
    {
        TextDiffResult result = Diff("a\nfoo\nz", "a\nxyzzy\nz", TextDiffTestOptions.Exact);

        Assert.Equal("UDIU", TextDiffTestOptions.KindsOf(result));
    }

    [Fact]
    public void Diff_InsertionNextToEdit_PairsTheEditedLine()
    {
        TextDiffResult result = Diff("a\nkeep this line\nz", "a\nbrand new\nkeep this line!\nz", TextDiffTestOptions.Exact);

        Assert.Equal("UIMU", TextDiffTestOptions.KindsOf(result));
        Assert.Equal("keep this line!", result.Rows[2].RightText);
    }

    [Theory]
    [InlineData(TextDiffGranularity.Character)]
    [InlineData(TextDiffGranularity.Word)]
    public void Diff_SurrogatePairsSharingAHighSurrogate_StayWhole(TextDiffGranularity granularity)
    {
        const string left = "a\U0001F600b";
        const string right = "a\U0001F601b";
        TextDiffOptions options = new(false, false, false, granularity);

        TextDiffRow row = Assert.Single(Diff(left, right, options).Rows);

        Assert.Equal([new(0, 1, Same), new(1, 2, Removed), new(3, 1, Same)], row.LeftSegments);
        Assert.Equal([new(0, 1, Same), new(1, 2, Added), new(3, 1, Same)], row.RightSegments);
    }

    [Fact]
    public void Diff_CoarseHighlightOfLongLines_KeepsSurrogatePairsWhole()
    {
        TextDiffer coarse = new(TextDiffLimits.Default with { MaxInlineLineLength = 0 });

        TextDiffResult result = coarse.Diff("a\U0001F600b", "a\U0001F601b", TextDiffTestOptions.Exact, CancellationToken.None);

        TextDiffRow row = Assert.Single(result.Rows);
        Assert.True(result.IsApproximate);
        Assert.Equal([new(0, 1, Same), new(1, 2, Removed), new(3, 1, Same)], row.LeftSegments);
    }

    [Fact]
    public void Diff_ExhaustedLineBudget_FallsBackAndFlagsTheResult()
    {
        TextDiffer starved = new(TextDiffLimits.Default with { MaxLineWork = 0 });
        const string left = "1\n2\n3\n4\n5\n6\n2\n3";
        const string right = "3\n2\n6\n5\n4\n3\n1\n2";

        TextDiffResult result = starved.Diff(left, right, TextDiffTestOptions.Exact, CancellationToken.None);

        Assert.True(result.IsApproximate);
        Assert.Equal(8, result.Rows.Count(row => row.LeftLineNumber is not null));
        Assert.Equal(8, result.Rows.Count(row => row.RightLineNumber is not null));
    }

    [Fact]
    public void Diff_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => differ.Diff(null!, string.Empty, TextDiffTestOptions.Exact, CancellationToken.None));
        Assert.Throws<ArgumentNullException>(() => differ.Diff(string.Empty, null!, TextDiffTestOptions.Exact, CancellationToken.None));
        Assert.Throws<ArgumentNullException>(() => differ.Diff(string.Empty, string.Empty, null!, CancellationToken.None));
    }

    [Fact]
    public void Diff_CancelledToken_Throws()
    {
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => differ.Diff("a", "b", TextDiffTestOptions.Exact, cancellation.Token));
    }

    private TextDiffResult Diff(string left, string right, TextDiffOptions options)
    {
        return differ.Diff(left, right, options, CancellationToken.None);
    }
}
