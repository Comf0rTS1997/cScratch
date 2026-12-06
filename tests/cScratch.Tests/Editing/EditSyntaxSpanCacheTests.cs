using cScratch.Core.Editing;
using cScratch.Core.Syntax;

namespace cScratch.Tests.Editing;

public sealed class EditSyntaxSpanCacheTests
{
    private const string Word = "key";
    private const string LineText = "some key here\n";

    [Fact]
    public void GetSpans_EmptyDocument_ReturnsNothingWithoutLexing()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);

        IReadOnlyList<SyntaxSpan> spans = new EditSyntaxSpanCache().GetSpans(highlighter, CreateDocument(string.Empty), 0, 0);

        Assert.Empty(spans);
        Assert.Equal(0, highlighter.CallCount);
    }

    [Fact]
    public void GetSpans_ReturnsTheSpansInDocumentCoordinates()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument("a key\nkey b\nkey");

        IReadOnlyList<SyntaxSpan> spans = new EditSyntaxSpanCache().GetSpans(highlighter, document, 0, document.Length);

        Assert.Equal([Keyword(2), Keyword(6), Keyword(12)], spans);
    }

    [Fact]
    public void GetSpans_ClipsToTheRequestedRange()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument("a key\nkey b\nkey");

        IReadOnlyList<SyntaxSpan> spans = new EditSyntaxSpanCache().GetSpans(highlighter, document, 4, 8);

        Assert.Equal([new SyntaxSpan(4, 1, SyntaxTokenType.Keyword), new SyntaxSpan(6, 2, SyntaxTokenType.Keyword)], spans);
    }

    [Fact]
    public void GetSpans_RangeBeyondTheText_IsClamped()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument("a key");

        IReadOnlyList<SyntaxSpan> spans = new EditSyntaxSpanCache().GetSpans(highlighter, document, -5, 500);

        Assert.Equal([Keyword(2)], spans);
    }

    [Fact]
    public void GetSpans_SameViewAgain_LexesOnlyOnce()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument("a key\nkey b\nkey");
        EditSyntaxSpanCache cache = new();

        cache.GetSpans(highlighter, document, 0, 5);
        cache.GetSpans(highlighter, document, 0, 5);

        Assert.Equal(1, highlighter.CallCount);
    }

    [Fact]
    public void GetSpans_ScrollingInsideTheWindow_DoesNotLexAgain()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument(CreateLines(300));
        EditSyntaxSpanCache cache = new();
        int lineLength = LineText.Length;

        cache.GetSpans(highlighter, document, 100 * lineLength, 110 * lineLength);
        IReadOnlyList<SyntaxSpan> spans = cache.GetSpans(highlighter, document, 130 * lineLength, 140 * lineLength);

        Assert.Equal(1, highlighter.CallCount);
        Assert.Equal(10, spans.Count);
        Assert.All(spans, span => Assert.InRange(span.Start, 130 * lineLength, 140 * lineLength));
    }

    [Fact]
    public void GetSpans_ScrollingOutOfTheWindow_LexesAgain()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument(CreateLines(300));
        EditSyntaxSpanCache cache = new();
        int lineLength = LineText.Length;

        cache.GetSpans(highlighter, document, 100 * lineLength, 110 * lineLength);
        IReadOnlyList<SyntaxSpan> spans = cache.GetSpans(highlighter, document, 200 * lineLength, 210 * lineLength);

        Assert.Equal(2, highlighter.CallCount);
        Assert.Equal(10, spans.Count);
    }

    [Fact]
    public void GetSpans_AfterAnEdit_LexesAgainAndFollowsTheText()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument("a key");
        EditSyntaxSpanCache cache = new();
        cache.GetSpans(highlighter, document, 0, document.Length);

        document.ApplyProgrammatic([new EditChange(0, string.Empty, "key ")], EditSelection.Caret(4));
        IReadOnlyList<SyntaxSpan> spans = cache.GetSpans(highlighter, document, 0, document.Length);

        Assert.Equal(2, highlighter.CallCount);
        Assert.Equal([Keyword(0), Keyword(6)], spans);
    }

    [Fact]
    public void GetSpans_OtherHighlighter_LexesAgain()
    {
        EditDocument document = CreateDocument("a key");
        EditSyntaxCountingHighlighter first = new(Word);
        EditSyntaxCountingHighlighter second = new("a");
        EditSyntaxSpanCache cache = new();

        cache.GetSpans(first, document, 0, document.Length);
        IReadOnlyList<SyntaxSpan> spans = cache.GetSpans(second, document, 0, document.Length);

        Assert.Equal(1, second.CallCount);
        Assert.Equal([Keyword(0, 1)], spans);
    }

    [Fact]
    public void Invalidate_ForcesTheNextCallToLex()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument("a key");
        EditSyntaxSpanCache cache = new();
        cache.GetSpans(highlighter, document, 0, document.Length);

        cache.Invalidate();
        cache.GetSpans(highlighter, document, 0, document.Length);

        Assert.Equal(2, highlighter.CallCount);
    }

    [Fact]
    public void GetSpans_SingleHugeLine_LexesOnlyACappedWindow()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument(new string('x', 100_000));

        new EditSyntaxSpanCache().GetSpans(highlighter, document, 0, document.Length);

        Assert.InRange(highlighter.LongestText, 1, EditSyntaxSpanCache.MaxVisibleCharacters + EditSyntaxSpanCache.MaxMarginCharacters);
    }

    [Fact]
    public void GetSpans_ViewInsideAHugeLine_LexesOnlyAMarginAroundIt()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument(new string('x', 1_000_000));

        new EditSyntaxSpanCache().GetSpans(highlighter, document, 500_000, 501_000);

        int expected = 1_000 + (2 * EditSyntaxSpanCache.MaxMarginCharacters) + EditSyntaxSpanCache.MaxContextCharacters;
        Assert.True(highlighter.LongestText <= expected, $"Lexed {highlighter.LongestText} characters.");
    }

    [Fact]
    public void GetSpans_TokenStartingAboveTheWindow_ColoursItsVisiblePart()
    {
        string text = string.Concat(Enumerable.Repeat("plain\n", 100)) + "/* start\n" + string.Concat(Enumerable.Repeat("inside\n", 400)) + "*/ end";
        EditDocument document = CreateDocument(text);
        int visibleStart = document.Lines.GetLineStart(300);
        int visibleEnd = document.Lines.GetLineStart(310);

        IReadOnlyList<SyntaxSpan> spans = new EditSyntaxSpanCache().GetSpans(new SyntaxLexer(), document, visibleStart, visibleEnd);

        Assert.Equal([new SyntaxSpan(visibleStart, visibleEnd - visibleStart, SyntaxTokenType.Comment)], spans);
    }

    [Fact]
    public void GetSpans_ManyMatchesInAMegabyteText_ReturnsOnlyTheViewedOnes()
    {
        EditSyntaxCountingHighlighter highlighter = new(Word);
        EditDocument document = CreateDocument(CreateLines(100_000));
        int lineLength = LineText.Length;

        IReadOnlyList<SyntaxSpan> spans = new EditSyntaxSpanCache().GetSpans(highlighter, document, 50_000 * lineLength, 50_030 * lineLength);

        Assert.Equal(30, spans.Count);
        Assert.True(highlighter.LongestText < document.Length / 10);
    }

    private static string CreateLines(int count)
    {
        return string.Concat(Enumerable.Repeat(LineText, count));
    }

    private static SyntaxSpan Keyword(int start)
    {
        return Keyword(start, Word.Length);
    }

    private static SyntaxSpan Keyword(int start, int length)
    {
        return new SyntaxSpan(start, length, SyntaxTokenType.Keyword);
    }

    private static EditDocument CreateDocument(string text)
    {
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, TimeProvider.System));
        document.Reset(text);
        return document;
    }
}
