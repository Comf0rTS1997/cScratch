using cScratch.Core.Tools.Encodings;
using cScratch.Core.Tools.UnicodeEscapes;

namespace cScratch.Tests.Tools.UnicodeEscapes;

public sealed class UnicodeEscapeDecodeErrorTests
{
    private const string AboveRangeText = "above U+10FFFF";
    private const string SurrogateText = "surrogate code point";
    private const string HalfOfPairText = "surrogate pair";

    [Theory]
    [InlineData("U+110000")]
    [InlineData("U+FFFFFF")]
    [InlineData(@"\U00110000")]
    [InlineData(@"\U7FFFFFFF")]
    [InlineData(@"\UFFFFFFFF")]
    [InlineData(@"\u{110000}")]
    [InlineData(@"\u{FFFFFF}")]
    [InlineData("&#x110000;")]
    [InlineData("&#1114112;")]
    [InlineData("&#99999999999999999999999999;")]
    [InlineData("&#xFFFFFFFFFFFFFFFFFFFFFFFF;")]
    public void ToText_CodePointAboveTheRange_NamesPositionOne(string escapes)
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode(escapes));

        Assert.Contains(AboveRangeText, exception.Message);
        Assert.Contains("position 1 ", exception.Message);
    }

    [Theory]
    [InlineData("U+D800")]
    [InlineData("U+DBFF")]
    [InlineData("U+DC00")]
    [InlineData("U+DFFF")]
    [InlineData(@"\U0000D800")]
    [InlineData(@"\U0000DFFF")]
    [InlineData(@"\u{D800}")]
    [InlineData(@"\u{DFFF}")]
    [InlineData("&#xD800;")]
    [InlineData("&#xDFFF;")]
    [InlineData("&#55296;")]
    [InlineData("&#57343;")]
    public void ToText_SurrogateCodePoint_IsRejectedWithItsPosition(string escapes)
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode(escapes));

        Assert.Contains(SurrogateText, exception.Message);
        Assert.Contains("position 1 ", exception.Message);
    }

    [Theory]
    [InlineData(@"\uD800")]
    [InlineData(@"\uDBFF")]
    [InlineData(@"\uDC00")]
    [InlineData(@"\uDFFF")]
    [InlineData(@"\uD83DA")]
    [InlineData(@"\uD83D U+0041")]
    [InlineData(@"\uD83D\u{DE00}")]
    [InlineData(@"\uD83D\U0000DE00")]
    [InlineData(@"\uD83D\uD83D")]
    [InlineData(@"\uDE00\uD83D")]
    [InlineData(@"\uDE00\uDE00")]
    public void ToText_UnpairedSurrogateUnit_IsRejectedWithItsPosition(string escapes)
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode(escapes));

        Assert.Contains(HalfOfPairText, exception.Message);
        Assert.Contains("position 1 ", exception.Message);
    }

    [Fact]
    public void ToText_HighSurrogateAtTheEnd_ReportsItsPosition()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode(@"ab \uD83D"));

        Assert.Contains("position 4 ", exception.Message);
        Assert.Contains(@"\uD83D", exception.Message);
        Assert.Contains("starts a surrogate pair", exception.Message);
    }

    [Fact]
    public void ToText_LowSurrogateWithoutHighHalf_ReportsItsPosition()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode(@"ab\uDE00"));

        Assert.Contains("position 3 ", exception.Message);
        Assert.Contains("ends a surrogate pair", exception.Message);
    }

    [Fact]
    public void ToText_ErrorAfterValidEscapes_ReportsThePositionOfTheBadOne()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode("U+0041 U+0042 &#x110000;"));

        Assert.Contains("position 15 ", exception.Message);
        Assert.Contains("&#x110000;", exception.Message);
    }

    [Fact]
    public void ToText_PositionCountsUtf16CodeUnits_SoAnEmojiBeforeItCountsTwo()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode(UnicodeEscapeTestHost.Emoji + " U+110000"));

        Assert.Contains("position 4 ", exception.Message);
    }

    [Fact]
    public void ToText_ErrorInALaterLine_ReportsAPositionInTheWholeText()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode("one\r\ntwo\r\n\\u{D800}"));

        Assert.Contains("position 11 ", exception.Message);
    }

    [Fact]
    public void ToText_FirstBadEscapeWins()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode("U+D800 U+110000"));

        Assert.Contains("position 1 ", exception.Message);
        Assert.Contains(SurrogateText, exception.Message);
    }

    [Fact]
    public void ToText_BadEscapeAfterWhitespaceThatFollowsAnEscape_StillReportsItsOwnPosition()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode("U+0041   U+110000"));

        Assert.Contains("position 10 ", exception.Message);
    }

    [Fact]
    public void ToText_VeryLongEscape_IsQuotedInShortenedForm()
    {
        string digits = new('9', 5_000);

        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode("&#" + digits + ";"));

        Assert.True(exception.Message.Length < 200);
        Assert.Contains("...", exception.Message);
    }

    [Fact]
    public void ToText_NoEscapeFound_IsNotAnError()
    {
        UnicodeEscapeDecoding result = UnicodeEscapeTestHost.Converter.ToText("Nothing to decode here");

        Assert.Equal(0, result.EscapeCount);
        Assert.Equal("Nothing to decode here", result.Text);
    }
}
