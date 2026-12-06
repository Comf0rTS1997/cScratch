using cScratch.Core.Search;

namespace cScratch.Tests.Search;

public sealed class FuseQueryTests
{
    private const int NoLimit = int.MaxValue;
    private const int WordLength = 10;
    private const int WordsPastOneMask = 8;

    [Fact]
    public void SplitWords_SplitsOnAnyWhitespaceAndDropsEmptyPieces()
    {
        string[] words = FuseQuery.SplitWords("  json \t format\nplease  ", NoLimit);

        Assert.Equal(["json", "format", "please"], words);
    }

    [Fact]
    public void SplitWords_WithLimit_KeepsTheUnsplitRestInTheLastPiece()
    {
        string[] words = FuseQuery.SplitWords("a b c d", 3);

        Assert.Equal(["a", "b", "c d"], words);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t \n")]
    public void Create_QueryWithoutWords_ReturnsNull(string query)
    {
        Assert.Null(FuseQuery.Create(query));
    }

    [Fact]
    public void Create_SingleWord_HasOneLoweredTokenAndNoPhrase()
    {
        FuseQuery? query = FuseQuery.Create(" JSON ");

        Assert.NotNull(query);
        Assert.Equal(["json"], query.Tokens.Select(token => token.Text));
        Assert.Null(query.Phrase);
    }

    [Fact]
    public void Create_SeveralWords_ScoresInAFixedOrderButKeepsTheQueryOrderPhrase()
    {
        FuseQuery? forward = FuseQuery.Create("Json  FORMAT");
        FuseQuery? backward = FuseQuery.Create("format json");

        Assert.NotNull(forward);
        Assert.NotNull(backward);
        Assert.Equal(["format", "json"], forward.Tokens.Select(token => token.Text));
        Assert.Equal(["format", "json"], backward.Tokens.Select(token => token.Text));
        Assert.Equal("json format", forward.Phrase?.Text);
        Assert.Equal("format json", backward.Phrase?.Text);
    }

    [Fact]
    public void Create_RepeatedWordsDifferingInCase_KeepOneToken()
    {
        FuseQuery? query = FuseQuery.Create("json JSON Json");

        Assert.NotNull(query);
        Assert.Equal(["json"], query.Tokens.Select(token => token.Text));
        Assert.Null(query.Phrase);
    }

    [Fact]
    public void Create_PhraseLongerThanOneMask_HasNoPhraseButKeepsEveryToken()
    {
        string[] words = [.. Enumerable.Range(0, WordsPastOneMask).Select(index => new string((char)('a' + index), WordLength))];

        FuseQuery? query = FuseQuery.Create(string.Join(' ', words));

        Assert.NotNull(query);
        Assert.Equal(WordsPastOneMask, query.Tokens.Count);
        Assert.True(string.Join(' ', words).Length > FusePattern.MaxLength);
        Assert.Null(query.Phrase);
    }

    [Fact]
    public void Create_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => FuseQuery.Create((string)null!));
        Assert.Throws<ArgumentNullException>(() => FuseQuery.Create((IReadOnlyList<string>)null!));
        Assert.Throws<ArgumentNullException>(() => FuseQuery.SplitWords(null!, NoLimit));
    }
}
