using cScratch.Core.Tools.Encodings;
using cScratch.Core.Tools.UnicodeEscapes;

namespace cScratch.Tests.Tools.UnicodeEscapes;

public sealed class UnicodeEscapeDecodeTests
{
    [Theory]
    [InlineData("U+0041", "A")]
    [InlineData("u+0041", "A")]
    [InlineData("U+00e9", "\u00E9")]
    [InlineData("U+1F600", UnicodeEscapeTestHost.Emoji)]
    [InlineData("U+01F600", UnicodeEscapeTestHost.Emoji)]
    [InlineData("U+10FFFF", UnicodeEscapeTestHost.LastCodePoint)]
    [InlineData("U+0000", "\0")]
    [InlineData("U+D7FF", "\uD7FF")]
    [InlineData("U+E000", "\uE000")]
    [InlineData("U+FFFF", "\uFFFF")]
    public void ToText_UnicodeNotation_ReadsFourToSixDigits(string escapes, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Decode(escapes));
    }

    [Theory]
    [InlineData(@"\u0041", "A")]
    [InlineData(@"\u00e9", "\u00E9")]
    [InlineData(@"\u00E9", "\u00E9")]
    [InlineData(@"\uD83D\uDE00", UnicodeEscapeTestHost.Emoji)]
    [InlineData(@"\ud83d\ude00", UnicodeEscapeTestHost.Emoji)]
    [InlineData(@"\uDBFF\uDFFF", UnicodeEscapeTestHost.LastCodePoint)]
    [InlineData(@"\uD800\uDC00", "\U00010000")]
    [InlineData(@"\u0000", "\0")]
    public void ToText_Utf16Units_ReadsFourDigitsAndCombinesSurrogatePairs(string escapes, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Decode(escapes));
    }

    [Theory]
    [InlineData(@"\u{41}", "A")]
    [InlineData(@"\u{e9}", "\u00E9")]
    [InlineData(@"\u{1F600}", UnicodeEscapeTestHost.Emoji)]
    [InlineData(@"\u{000041}", "A")]
    [InlineData(@"\u{10FFFF}", UnicodeEscapeTestHost.LastCodePoint)]
    [InlineData(@"\u{0}", "\0")]
    public void ToText_BracedCodePoint_ReadsOneToSixDigits(string escapes, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Decode(escapes));
    }

    [Theory]
    [InlineData(@"\U00000041", "A")]
    [InlineData(@"\U0001F600", UnicodeEscapeTestHost.Emoji)]
    [InlineData(@"\U0001f600", UnicodeEscapeTestHost.Emoji)]
    [InlineData(@"\U0010FFFF", UnicodeEscapeTestHost.LastCodePoint)]
    [InlineData(@"\U00000000", "\0")]
    public void ToText_Utf32CodePoint_ReadsEightDigits(string escapes, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Decode(escapes));
    }

    [Theory]
    [InlineData("&#x41;", "A")]
    [InlineData("&#X41;", "A")]
    [InlineData("&#x1f600;", UnicodeEscapeTestHost.Emoji)]
    [InlineData("&#x10FFFF;", UnicodeEscapeTestHost.LastCodePoint)]
    [InlineData("&#65;", "A")]
    [InlineData("&#128512;", UnicodeEscapeTestHost.Emoji)]
    [InlineData("&#1114111;", UnicodeEscapeTestHost.LastCodePoint)]
    [InlineData("&#0000065;", "A")]
    [InlineData("&#0;", "\0")]
    public void ToText_Entities_ReadHexAndDecimal(string escapes, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Decode(escapes));
    }

    [Theory]
    [InlineData("U+41")]
    [InlineData("U+041")]
    [InlineData("U+")]
    [InlineData("U+ZZZZ")]
    [InlineData(@"\u41")]
    [InlineData(@"\u004")]
    [InlineData(@"\uZZZZ")]
    [InlineData(@"\u")]
    [InlineData(@"\u{}")]
    [InlineData(@"\u{41")]
    [InlineData(@"\u{41 }")]
    [InlineData(@"\u{ZZ}")]
    [InlineData(@"\u{1234567}")]
    [InlineData(@"\U0041")]
    [InlineData(@"\U0000004")]
    [InlineData(@"\x41")]
    [InlineData("&#65")]
    [InlineData("&#x41")]
    [InlineData("&#;")]
    [InlineData("&#x;")]
    [InlineData("&#xZZ;")]
    [InlineData("&#-65;")]
    [InlineData("&amp;")]
    [InlineData("&")]
    [InlineData("&#")]
    [InlineData(@"C:\users\dave")]
    [InlineData("Hello, world.")]
    public void ToText_TextThatIsNotAnEscape_IsLeftUntouched(string text)
    {
        UnicodeEscapeDecoding result = UnicodeEscapeTestHost.Converter.ToText(text);

        Assert.Equal(text, result.Text);
        Assert.Equal(0, result.EscapeCount);
    }

    [Fact]
    public void ToText_LongerHexRunThanSixDigits_TakesSixAndKeepsTheRest()
    {
        Assert.Equal("\u4100" + "0", UnicodeEscapeTestHost.Decode("U+0041000"));
    }

    [Fact]
    public void ToText_MixedNotationsAndText_ReplacesOnlyTheEscapes()
    {
        string result = UnicodeEscapeTestHost.Decode(@"Hello U+0041, \u0042, &#x43; and \u{44}, \U00000045 &#70;!");

        Assert.Equal("Hello A, B, C and D, EF!", result);
    }

    [Fact]
    public void ToText_CountsEveryEscape()
    {
        UnicodeEscapeDecoding result = UnicodeEscapeTestHost.Converter.ToText(@"U+0041 \uD83D\uDE00 &#66; x");

        Assert.Equal(3, result.EscapeCount);
    }

    [Theory]
    [InlineData("U+0048 U+0069", "Hi")]
    [InlineData("U+0048\tU+0069", "Hi")]
    [InlineData("U+0048\r\n U+0069", "Hi")]
    [InlineData("U+0048   U+0069", "Hi")]
    [InlineData("U+0048U+0069", "Hi")]
    [InlineData(@"U+0048 \u0069 &#x21; \u{3F}", "Hi!?")]
    [InlineData(@"\uD83D\uDE00 \uD83D\uDE01", UnicodeEscapeTestHost.Emoji + "\U0001F601")]
    [InlineData("U+0041 U+0020 U+0042", "A B")]
    public void ToText_WhitespaceBetweenTwoEscapes_IsDropped(string escapes, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Decode(escapes));
    }

    [Theory]
    [InlineData("U+0041 is A", "A is A")]
    [InlineData("a U+0041 b", "a A b")]
    [InlineData("U+0041 ", "A ")]
    [InlineData(" U+0041", " A")]
    [InlineData("U+0041 x U+0042", "A x B")]
    [InlineData("U+0041\nplain\nU+0042", "A\nplain\nB")]
    [InlineData("  U+0041  ", "  A  ")]
    [InlineData("x  y", "x  y")]
    public void ToText_WhitespaceNextToOtherText_IsKept(string escapes, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Decode(escapes));
    }

    [Fact]
    public void ToText_PairHalvesSeparatedByWhitespace_AreNotCombined()
    {
        Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode(@"\uD83D \uDE00"));
    }

    [Fact]
    public void ToText_LoneSurrogateCharacterInTheText_IsKept()
    {
        UnicodeEscapeDecoding result = UnicodeEscapeTestHost.Converter.ToText("a\ud800b U+0041");

        Assert.Equal("a\ud800b A", result.Text);
    }

    [Fact]
    public void ToText_EscapeNextToExistingPair_KeepsThePair()
    {
        string result = UnicodeEscapeTestHost.Decode(UnicodeEscapeTestHost.Emoji + "U+0041" + UnicodeEscapeTestHost.Emoji);

        Assert.Equal(UnicodeEscapeTestHost.Emoji + "A" + UnicodeEscapeTestHost.Emoji, result);
    }

    [Fact]
    public void ToText_EmptyText_GivesEmptyResult()
    {
        UnicodeEscapeDecoding result = UnicodeEscapeTestHost.Converter.ToText(string.Empty);

        Assert.Equal(string.Empty, result.Text);
        Assert.Equal(0, result.EscapeCount);
    }

    [Fact]
    public void ToText_NullText_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UnicodeEscapeTestHost.Converter.ToText(null!));
    }

    [Fact]
    public void ToText_VeryLongDigitRunInAnEntity_IsReadInOnePass()
    {
        string zeros = new('0', 1_000_000);

        Assert.Equal("\u0001", UnicodeEscapeTestHost.Decode("&#" + zeros + "1;"));
    }

    [Fact]
    public void ToText_LongTextWithoutEscapes_IsReadInOnePass()
    {
        string text = string.Concat(Enumerable.Repeat("&#1 \\u12 U+1 &#x ", 100_000));

        Assert.Equal(text, UnicodeEscapeTestHost.Decode(text));
    }

    [Fact]
    public void ToText_LongWhitespaceRunBetweenEscapes_IsDroppedInOnePass()
    {
        string spaces = new(' ', 1_000_000);

        Assert.Equal("AB", UnicodeEscapeTestHost.Decode("U+0041" + spaces + "U+0042"));
    }
}
