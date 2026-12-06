using cScratch.Core.Syntax;

namespace cScratch.Tests.Syntax;

public sealed class SyntaxTokenResolverTests
{
    private const int TextLength = 10;

    [Fact]
    public void Resolve_GreedyToken_DisablesLaterTokenStartingInsideIt()
    {
        SyntaxToken[] tokens =
        [
            new(0, 5, SyntaxTokenType.String, true),
            new(3, 5, SyntaxTokenType.Comment, false)
        ];

        IReadOnlyList<SyntaxSpan> spans = SyntaxTokenResolver.Resolve(tokens, TextLength);

        Assert.Equal([new SyntaxSpan(0, 5, SyntaxTokenType.String)], spans);
    }

    [Fact]
    public void Resolve_GreedyToken_KeepsTokenStartingAtItsEnd()
    {
        SyntaxToken[] tokens =
        [
            new(0, 3, SyntaxTokenType.String, true),
            new(3, 2, SyntaxTokenType.Number, false)
        ];

        IReadOnlyList<SyntaxSpan> spans = SyntaxTokenResolver.Resolve(tokens, TextLength);

        Assert.Equal([new SyntaxSpan(0, 3, SyntaxTokenType.String), new SyntaxSpan(3, 2, SyntaxTokenType.Number)], spans);
    }

    [Fact]
    public void Resolve_NonGreedyToken_LetsLaterRulesPaintOverIt()
    {
        SyntaxToken[] tokens =
        [
            new(0, 5, SyntaxTokenType.Attribute, false),
            new(2, 2, SyntaxTokenType.String, true)
        ];

        IReadOnlyList<SyntaxSpan> spans = SyntaxTokenResolver.Resolve(tokens, TextLength);

        SyntaxSpan[] expected =
        [
            new(0, 2, SyntaxTokenType.Attribute),
            new(2, 2, SyntaxTokenType.String),
            new(4, 1, SyntaxTokenType.Attribute)
        ];
        Assert.Equal(expected, spans);
    }

    [Fact]
    public void Resolve_DisabledToken_NeverBecomesCurrent()
    {
        SyntaxToken[] tokens =
        [
            new(0, 4, SyntaxTokenType.String, true),
            new(2, 6, SyntaxTokenType.Comment, true),
            new(5, 2, SyntaxTokenType.Number, false)
        ];

        IReadOnlyList<SyntaxSpan> spans = SyntaxTokenResolver.Resolve(tokens, TextLength);

        Assert.Equal([new SyntaxSpan(0, 4, SyntaxTokenType.String), new SyntaxSpan(5, 2, SyntaxTokenType.Number)], spans);
    }

    [Fact]
    public void Resolve_SameStart_EarlierGreedyRuleWins()
    {
        SyntaxToken[] tokens =
        [
            new(0, 6, SyntaxTokenType.Extra, true),
            new(0, 6, SyntaxTokenType.String, true)
        ];

        IReadOnlyList<SyntaxSpan> spans = SyntaxTokenResolver.Resolve(tokens, TextLength);

        Assert.Equal([new SyntaxSpan(0, 6, SyntaxTokenType.Extra)], spans);
    }

    [Fact]
    public void Resolve_SameStart_EarlierNonGreedyRuleIsPaintedOver()
    {
        SyntaxToken[] tokens =
        [
            new(0, 6, SyntaxTokenType.Attribute, false),
            new(0, 6, SyntaxTokenType.String, true)
        ];

        IReadOnlyList<SyntaxSpan> spans = SyntaxTokenResolver.Resolve(tokens, TextLength);

        Assert.Equal([new SyntaxSpan(0, 6, SyntaxTokenType.String)], spans);
    }

    [Fact]
    public void Resolve_LaterGeneratedTokenOutOfStartOrder_StillPaintsLast()
    {
        SyntaxToken[] tokens =
        [
            new(4, 2, SyntaxTokenType.Number, false),
            new(0, 8, SyntaxTokenType.Comment, false)
        ];

        IReadOnlyList<SyntaxSpan> spans = SyntaxTokenResolver.Resolve(tokens, TextLength);

        Assert.Equal([new SyntaxSpan(0, 8, SyntaxTokenType.Comment)], spans);
    }

    [Fact]
    public void Resolve_AdjacentRunsOfOneTypeMergeAndGapsAreOmitted()
    {
        SyntaxToken[] tokens =
        [
            new(0, 2, SyntaxTokenType.Number, false),
            new(2, 2, SyntaxTokenType.Number, false),
            new(6, 1, SyntaxTokenType.Keyword, false)
        ];

        IReadOnlyList<SyntaxSpan> spans = SyntaxTokenResolver.Resolve(tokens, TextLength);

        Assert.Equal([new SyntaxSpan(0, 4, SyntaxTokenType.Number), new SyntaxSpan(6, 1, SyntaxTokenType.Keyword)], spans);
    }

    [Fact]
    public void Resolve_NoTokens_ReturnsNoSpans()
    {
        Assert.Empty(SyntaxTokenResolver.Resolve([], TextLength));
    }
}
