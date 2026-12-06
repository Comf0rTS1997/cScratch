using System.Diagnostics;
using System.Text;
using cScratch.Core.Syntax;

namespace cScratch.Tests.Syntax;

public sealed class SyntaxLexerTests
{
    private const int OneMegabyte = 1024 * 1024;
    private const int LargeInputBudgetSeconds = 5;
    private const string Md5Hash = "68934a3e9455fa72420237eb05902327";

    // The template literal body of Test.js, as the script would produce it at runtime.
    private static readonly string showcaseText = string.Join(
        '\n',
        "Hello, World! Let's try some syntax highlighting shall we?",
        "",
        "var test: String? = \"Toast\"",
        "",
        "{",
        "    \"name\": \"cScratch\",",
        "    \"type\": \"software\",",
        "    \"info\": {",
        "        \"tags\": [\"software\", \"editor\"]",
        "    },",
        "    \"useful\": false,",
        "    \"version\": 1.2345e-10",
        "}",
        "",
        "The MD5 of `truth` is " + Md5Hash,
        "    ",
        "SELECT \"Hello\" FROM table LIMIT 2",
        "",
        "/*",
        " haha you can't see me \U0001F47B",
        "*/",
        "    ",
        "if(false) return;  // this doesn't work",
        "    ",
        "This line was added on Fri, 19 Jun 2020 01:01:30 GMT",
        "    ",
        "<div class=\"hello\">World</div>",
        "    ",
        "",
        "\"This is quote-unquote \\\"escaped\\\" if you will.\"",
        "");

    private readonly SyntaxLexer lexer = new();

    [Fact]
    public void Highlight_EmptyText_ReturnsNoSpans()
    {
        Assert.Empty(lexer.Highlight(string.Empty));
    }

    [Fact]
    public void Highlight_JsonObject_ColorsLabelsStringsNumbersAndBooleans()
    {
        const string text = """{"name": "cScratch", "count": 42, "ok": true, "off": false}""";

        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight(text);

        AssertSpan(text, spans, "\"name\"", SyntaxTokenType.Extra);
        AssertSpan(text, spans, "\"count\"", SyntaxTokenType.Extra);
        AssertSpan(text, spans, "\"cScratch\"", SyntaxTokenType.String);
        AssertSpan(text, spans, "42", SyntaxTokenType.Number);
        AssertSpan(text, spans, "true", SyntaxTokenType.Keyword);
        AssertSpan(text, spans, "false", SyntaxTokenType.Keyword);
        Assert.Equal(8, spans.Count);
    }

    [Fact]
    public void Highlight_LineCommentContainingQuote_IsOneCommentSpan()
    {
        const string text = "// comment with \"quote\"";

        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight(text);

        Assert.Equal([new SyntaxSpan(0, text.Length, SyntaxTokenType.Comment)], spans);
    }

    [Fact]
    public void Highlight_LineComment_StopsAtCarriageReturnLikeIcu()
    {
        const string text = "// note\rvar x";

        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight(text);

        Assert.Equal([new SyntaxSpan(0, 7, SyntaxTokenType.Comment), new SyntaxSpan(8, 3, SyntaxTokenType.Attribute)], spans);
    }

    [Fact]
    public void Highlight_BlockCommentSpanningLines_IsOneCommentSpan()
    {
        const string comment = "/* one\r\ntwo */";
        const string text = "a " + comment + " b";

        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight(text);

        Assert.Equal([new SyntaxSpan(2, comment.Length, SyntaxTokenType.Comment)], spans);
    }

    [Fact]
    public void Highlight_UnterminatedBlockComment_StopsBeforeFinalLineBreakLikeIcu()
    {
        const string text = "x /* open\r";

        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight(text);

        Assert.Equal([new SyntaxSpan(2, 7, SyntaxTokenType.Comment)], spans);
    }

    [Fact]
    public void Highlight_ControlWords_AreAttributes()
    {
        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight("if (x) return");

        Assert.Equal([new SyntaxSpan(0, 2, SyntaxTokenType.Attribute), new SyntaxSpan(7, 6, SyntaxTokenType.Attribute)], spans);
    }

    [Fact]
    public void Highlight_Md5Hash_IsKeyword()
    {
        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight(Md5Hash);

        Assert.Equal([new SyntaxSpan(0, Md5Hash.Length, SyntaxTokenType.Keyword)], spans);
    }

    [Fact]
    public void Highlight_HtmlTag_KeepsStringBecauseTagRuleIsNotGreedy()
    {
        const string text = """<div class="a">""";

        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight(text);

        SyntaxSpan[] expected =
        [
            new(0, 11, SyntaxTokenType.Attribute),
            new(11, 3, SyntaxTokenType.String),
            new(14, 1, SyntaxTokenType.Attribute)
        ];
        Assert.Equal(expected, spans);
    }

    [Fact]
    public void Highlight_CommentMarkerInsideString_IsSuppressedByGreedyString()
    {
        const string text = """x = "a // b" """;

        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight(text);

        Assert.Equal([new SyntaxSpan(4, 8, SyntaxTokenType.String)], spans);
    }

    [Fact]
    public void Highlight_ShowcaseText_ColorsEachSample()
    {
        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight(showcaseText);

        AssertWellFormed(showcaseText, spans);
        AssertSpan(showcaseText, spans, "var", SyntaxTokenType.Attribute);
        AssertSpan(showcaseText, spans, "String", SyntaxTokenType.Keyword);
        AssertSpan(showcaseText, spans, "\"Toast\"", SyntaxTokenType.String);
        AssertSpan(showcaseText, spans, "\"name\"", SyntaxTokenType.Extra);
        AssertSpan(showcaseText, spans, "1.2345e-10", SyntaxTokenType.Number);
        AssertSpan(showcaseText, spans, "`truth`", SyntaxTokenType.String);
        AssertSpan(showcaseText, spans, Md5Hash, SyntaxTokenType.Keyword);
        AssertSpan(showcaseText, spans, "LIMIT", SyntaxTokenType.Attribute);
        AssertSpan(showcaseText, spans, "/*\n haha you can't see me \U0001F47B\n*/", SyntaxTokenType.Comment);
        AssertSpan(showcaseText, spans, "// this doesn't work", SyntaxTokenType.Comment);
        AssertSpan(showcaseText, spans, "Fri, 19 Jun 2020 01:01:30 GMT", SyntaxTokenType.Number);
        AssertSpan(showcaseText, spans, "</div>", SyntaxTokenType.Attribute);
        AssertSpan(showcaseText, spans, "\"This is quote-unquote \\\"escaped\\\" if you will.\"", SyntaxTokenType.String);
    }

    [Fact]
    public void Highlight_OneMegabyteInput_CompletesQuickly()
    {
        StringBuilder builder = new();
        while (builder.Length < OneMegabyte)
        {
            builder.Append(showcaseText);
        }

        string text = builder.ToString();

        Stopwatch stopwatch = Stopwatch.StartNew();
        IReadOnlyList<SyntaxSpan> spans = lexer.Highlight(text);
        stopwatch.Stop();

        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(LargeInputBudgetSeconds), $"Highlighting took {stopwatch.Elapsed}.");
        AssertWellFormed(text, spans);
        AssertSpan(text, spans, Md5Hash, SyntaxTokenType.Keyword);
    }

    private static void AssertSpan(string text, IReadOnlyList<SyntaxSpan> spans, string fragment, SyntaxTokenType type)
    {
        int start = text.IndexOf(fragment, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Fragment '{fragment}' is not in the text.");
        Assert.Contains(new SyntaxSpan(start, fragment.Length, type), spans);
    }

    private static void AssertWellFormed(string text, IReadOnlyList<SyntaxSpan> spans)
    {
        Assert.NotEmpty(spans);
        int previousEnd = 0;
        foreach (SyntaxSpan span in spans)
        {
            Assert.True(span.Length > 0, $"Empty span at {span.Start}.");
            Assert.True(span.Start >= previousEnd, $"Span at {span.Start} overlaps or is out of order.");
            previousEnd = span.Start + span.Length;
        }

        Assert.True(previousEnd <= text.Length, "Last span runs past the text.");
    }
}
