using cScratch.Core.FileDrop;

namespace cScratch.Tests.FileDrop;

public sealed class FileDropTextJoinerTests
{
    private const int Roomy = 1000;

    [Fact]
    public void Constructor_NegativeLimit_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FileDropTextJoiner(-1));
    }

    [Fact]
    public void TryAppend_NullText_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new FileDropTextJoiner(Roomy).TryAppend(null!));
    }

    [Fact]
    public void Text_NothingAppended_IsEmpty()
    {
        Assert.Equal(string.Empty, new FileDropTextJoiner(Roomy).Text);
    }

    [Fact]
    public void TryAppend_OneText_IsKeptAsIs()
    {
        FileDropTextJoiner joiner = new(Roomy);

        Assert.True(joiner.TryAppend("alpha"));
        Assert.Equal("alpha", joiner.Text);
    }

    [Fact]
    public void TryAppend_EarlierTextWithoutFinalBreak_AddsOneBreak()
    {
        FileDropTextJoiner joiner = new(Roomy);

        joiner.TryAppend("alpha");
        joiner.TryAppend("beta");

        Assert.Equal("alpha\nbeta", joiner.Text);
    }

    [Theory]
    [InlineData("alpha\n")]
    [InlineData("alpha\r\n")]
    [InlineData("alpha\r")]
    public void TryAppend_EarlierTextEndingInABreak_AddsNoBreak(string first)
    {
        FileDropTextJoiner joiner = new(Roomy);

        joiner.TryAppend(first);
        joiner.TryAppend("beta");

        Assert.Equal("alpha\nbeta", joiner.Text);
    }

    [Fact]
    public void TryAppend_EarlierTextEndingInABlankLine_KeepsTheBlankLine()
    {
        FileDropTextJoiner joiner = new(Roomy);

        joiner.TryAppend("alpha\n\n");
        joiner.TryAppend("beta");

        Assert.Equal("alpha\n\nbeta", joiner.Text);
    }

    [Fact]
    public void TryAppend_LineBreaksOfAnyKind_BecomeLineFeeds()
    {
        FileDropTextJoiner joiner = new(Roomy);

        joiner.TryAppend("a\r\nb\rc");
        joiner.TryAppend("d\r\ne");

        Assert.Equal("a\nb\nc\nd\ne", joiner.Text);
    }

    [Fact]
    public void TryAppend_CarriageReturnEndingThenLineFeedStart_KeepsBothBreaks()
    {
        FileDropTextJoiner joiner = new(Roomy);

        joiner.TryAppend("alpha\r");
        joiner.TryAppend("\nbeta");

        Assert.Equal("alpha\n\nbeta", joiner.Text);
    }

    [Fact]
    public void TryAppend_EmptyTexts_AddNothing()
    {
        FileDropTextJoiner joiner = new(Roomy);

        Assert.True(joiner.TryAppend(string.Empty));
        joiner.TryAppend("alpha");
        Assert.True(joiner.TryAppend(string.Empty));
        joiner.TryAppend("beta");
        Assert.True(joiner.TryAppend(string.Empty));

        Assert.Equal("alpha\nbeta", joiner.Text);
    }

    [Fact]
    public void TryAppend_TextThatFitsExactly_IsAdded()
    {
        FileDropTextJoiner joiner = new(10);

        Assert.True(joiner.TryAppend("alpha"));
        Assert.True(joiner.TryAppend("beta"));

        Assert.Equal("alpha\nbeta", joiner.Text);
    }

    [Fact]
    public void TryAppend_SeparatorCountsTowardsTheLimit()
    {
        FileDropTextJoiner joiner = new(9);

        joiner.TryAppend("alpha");

        Assert.False(joiner.TryAppend("beta"));
        Assert.Equal("alpha", joiner.Text);
    }

    [Fact]
    public void TryAppend_TextOverTheLimit_IsRefusedWhole()
    {
        FileDropTextJoiner joiner = new(8);

        Assert.False(joiner.TryAppend("abcdefghi"));
        Assert.Equal(string.Empty, joiner.Text);
    }

    [Fact]
    public void TryAppend_AfterARefusal_RefusesEvenATextThatWouldFit()
    {
        FileDropTextJoiner joiner = new(8);

        joiner.TryAppend("alpha");
        Assert.False(joiner.TryAppend("long text"));

        Assert.False(joiner.TryAppend("b"));
        Assert.False(joiner.TryAppend(string.Empty));
        Assert.Equal("alpha", joiner.Text);
    }

    [Fact]
    public void TryAppend_LimitCountsTheNormalizedText()
    {
        FileDropTextJoiner joiner = new(3);

        Assert.True(joiner.TryAppend("a\r\nb"));
        Assert.Equal("a\nb", joiner.Text);
    }
}
