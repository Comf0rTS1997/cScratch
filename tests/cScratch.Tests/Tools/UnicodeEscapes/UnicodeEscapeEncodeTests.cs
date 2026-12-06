using cScratch.Core.Tools.UnicodeEscapes;

namespace cScratch.Tests.Tools.UnicodeEscapes;

public sealed class UnicodeEscapeEncodeTests
{
    private const string Sample = "Aé\U0001F600";

    [Theory]
    [InlineData(UnicodeEscapeFormat.UnicodeNotation, "U+0041 U+00E9 U+1F600")]
    [InlineData(UnicodeEscapeFormat.Utf16CodeUnits, "\\u0041 \\u00E9 \\uD83D\\uDE00")]
    [InlineData(UnicodeEscapeFormat.BracedCodePoint, "\\u{41} \\u{E9} \\u{1F600}")]
    [InlineData(UnicodeEscapeFormat.Utf32CodePoint, "\\U00000041 \\U000000E9 \\U0001F600")]
    [InlineData(UnicodeEscapeFormat.HexEntity, "&#x41; &#xE9; &#x1F600;")]
    [InlineData(UnicodeEscapeFormat.DecimalEntity, "&#65; &#233; &#128512;")]
    [InlineData(UnicodeEscapeFormat.CssEscape, "\\41 \\E9 \\1F600")]
    public void ToEscapes_SeparatedWithSpaces_SpellsEachFormat(UnicodeEscapeFormat format, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Encode(Sample, format, true, false));
    }

    [Theory]
    [InlineData(UnicodeEscapeFormat.UnicodeNotation, "U+0041U+00E9U+1F600")]
    [InlineData(UnicodeEscapeFormat.Utf16CodeUnits, "\\u0041\\u00E9\\uD83D\\uDE00")]
    [InlineData(UnicodeEscapeFormat.BracedCodePoint, "\\u{41}\\u{E9}\\u{1F600}")]
    [InlineData(UnicodeEscapeFormat.Utf32CodePoint, "\\U00000041\\U000000E9\\U0001F600")]
    [InlineData(UnicodeEscapeFormat.HexEntity, "&#x41;&#xE9;&#x1F600;")]
    [InlineData(UnicodeEscapeFormat.DecimalEntity, "&#65;&#233;&#128512;")]
    [InlineData(UnicodeEscapeFormat.CssEscape, "\\41\\E9\\1F600")]
    public void ToEscapes_Concatenated_SpellsEachFormatWithoutSeparators(UnicodeEscapeFormat format, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Encode(Sample, format, false, false));
    }

    [Fact]
    public void ToEscapes_DefaultOverload_SeparatesAndEscapesEverything()
    {
        Assert.Equal("U+0048 U+0069", UnicodeEscapeTestHost.Encode("Hi", UnicodeEscapeFormat.UnicodeNotation));
    }

    [Theory]
    [InlineData(UnicodeEscapeFormat.UnicodeNotation, "\0", "U+0000")]
    [InlineData(UnicodeEscapeFormat.UnicodeNotation, "\U0000FFFF", "U+FFFF")]
    [InlineData(UnicodeEscapeFormat.UnicodeNotation, "\U00010000", "U+10000")]
    [InlineData(UnicodeEscapeFormat.UnicodeNotation, UnicodeEscapeTestHost.LastCodePoint, "U+10FFFF")]
    [InlineData(UnicodeEscapeFormat.Utf16CodeUnits, "\0", "\\u0000")]
    [InlineData(UnicodeEscapeFormat.Utf16CodeUnits, "\U0000FFFF", "\\uFFFF")]
    [InlineData(UnicodeEscapeFormat.Utf16CodeUnits, "\U00010000", "\\uD800\\uDC00")]
    [InlineData(UnicodeEscapeFormat.Utf16CodeUnits, UnicodeEscapeTestHost.LastCodePoint, "\\uDBFF\\uDFFF")]
    [InlineData(UnicodeEscapeFormat.BracedCodePoint, UnicodeEscapeTestHost.LastCodePoint, "\\u{10FFFF}")]
    [InlineData(UnicodeEscapeFormat.Utf32CodePoint, UnicodeEscapeTestHost.LastCodePoint, "\\U0010FFFF")]
    [InlineData(UnicodeEscapeFormat.HexEntity, UnicodeEscapeTestHost.LastCodePoint, "&#x10FFFF;")]
    [InlineData(UnicodeEscapeFormat.DecimalEntity, UnicodeEscapeTestHost.LastCodePoint, "&#1114111;")]
    [InlineData(UnicodeEscapeFormat.CssEscape, UnicodeEscapeTestHost.LastCodePoint, "\\10FFFF")]
    public void ToEscapes_RangeBoundaries_AreSpelledInFull(UnicodeEscapeFormat format, string text, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Encode(text, format));
    }

    [Theory]
    [InlineData(UnicodeEscapeFormat.UnicodeNotation, "U+1F600")]
    [InlineData(UnicodeEscapeFormat.Utf16CodeUnits, "\\uD83D\\uDE00")]
    [InlineData(UnicodeEscapeFormat.BracedCodePoint, "\\u{1F600}")]
    [InlineData(UnicodeEscapeFormat.Utf32CodePoint, "\\U0001F600")]
    [InlineData(UnicodeEscapeFormat.HexEntity, "&#x1F600;")]
    [InlineData(UnicodeEscapeFormat.DecimalEntity, "&#128512;")]
    [InlineData(UnicodeEscapeFormat.CssEscape, "\\1F600")]
    public void ToEscapes_SurrogatePair_IsOneEscapeNeverSplitBySeparator(UnicodeEscapeFormat format, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Encode(UnicodeEscapeTestHost.Emoji, format, true, false));
    }

    [Fact]
    public void ToEscapes_ZeroWidthJoinerSequence_KeepsEveryCodePoint()
    {
        string family = "\U0001F468\U0000200D\U0001F469\U0000200D\U0001F467";

        string result = UnicodeEscapeTestHost.Encode(family, UnicodeEscapeFormat.UnicodeNotation);

        Assert.Equal("U+1F468 U+200D U+1F469 U+200D U+1F467", result);
    }

    [Fact]
    public void ToEscapes_EmptyText_GivesEmptyResult()
    {
        foreach (UnicodeEscapeFormat format in Enum.GetValues<UnicodeEscapeFormat>())
        {
            Assert.Equal(string.Empty, UnicodeEscapeTestHost.Encode(string.Empty, format));
        }
    }

    [Fact]
    public void ToEscapes_NullText_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UnicodeEscapeTestHost.Converter.ToEscapes(null!, UnicodeEscapeFormat.UnicodeNotation, true, false));
    }

    [Fact]
    public void ToEscapes_UnknownFormat_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UnicodeEscapeTestHost.Encode("a", (UnicodeEscapeFormat)99));
    }

    [Theory]
    [InlineData(UnicodeEscapeFormat.UnicodeNotation, "Hello, U+00E9!")]
    [InlineData(UnicodeEscapeFormat.Utf16CodeUnits, "Hello, \\u00E9!")]
    [InlineData(UnicodeEscapeFormat.BracedCodePoint, "Hello, \\u{E9}!")]
    [InlineData(UnicodeEscapeFormat.Utf32CodePoint, "Hello, \\U000000E9!")]
    [InlineData(UnicodeEscapeFormat.HexEntity, "Hello, &#xE9;!")]
    [InlineData(UnicodeEscapeFormat.DecimalEntity, "Hello, &#233;!")]
    [InlineData(UnicodeEscapeFormat.CssEscape, "Hello, \\E9!")]
    public void ToEscapes_OnlyNonAscii_KeepsPrintableAsciiAsItself(UnicodeEscapeFormat format, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Encode("Hello, é!", format, true, true));
    }

    [Fact]
    public void ToEscapes_OnlyNonAscii_EscapesControlCharactersAndDelete()
    {
        string result = UnicodeEscapeTestHost.Encode("a\tb\r\nc\U0000007F\0", UnicodeEscapeFormat.Utf16CodeUnits, false, true);

        Assert.Equal("a\\u0009b\\u000D\\u000Ac\\u007F\\u0000", result);
    }

    [Fact]
    public void ToEscapes_OnlyNonAscii_KeepsEveryPrintableAsciiCharacter()
    {
        string printable = string.Concat(Enumerable.Range(' ', '~' - ' ' + 1).Select(code => (char)code));

        Assert.Equal(printable, UnicodeEscapeTestHost.Encode(printable, UnicodeEscapeFormat.Utf16CodeUnits, true, true));
    }

    [Fact]
    public void ToEscapes_OnlyNonAscii_EscapesSupplementaryAndNoBreakSpace()
    {
        string result = UnicodeEscapeTestHost.Encode("a\U000000A0" + UnicodeEscapeTestHost.Emoji + "b", UnicodeEscapeFormat.BracedCodePoint, false, true);

        Assert.Equal("a\\u{A0}\\u{1F600}b", result);
    }

    [Fact]
    public void ToEscapes_SeparatorsOnlyGoBetweenEscapes_NotBesideKeptText()
    {
        string result = UnicodeEscapeTestHost.Encode("é€xé", UnicodeEscapeFormat.Utf16CodeUnits, true, true);

        Assert.Equal("\\u00E9 \\u20ACx\\u00E9", result);
    }

    [Fact]
    public void ToEscapes_LoneHighSurrogate_IsWrittenAsItsCodeUnit()
    {
        Assert.Equal("U+0061 U+D800 U+0062", UnicodeEscapeTestHost.Encode("a\ud800b", UnicodeEscapeFormat.UnicodeNotation));
    }

    [Fact]
    public void ToEscapes_LoneLowSurrogate_IsWrittenAsItsCodeUnit()
    {
        Assert.Equal("\\u0061\\uDC00\\u0062", UnicodeEscapeTestHost.Encode("a\udc00b", UnicodeEscapeFormat.Utf16CodeUnits, false, false));
    }

    [Fact]
    public void ToEscapes_ReversedPair_IsTwoLoneSurrogates()
    {
        Assert.Equal("U+DE00 U+D83D", UnicodeEscapeTestHost.Encode("\ude00\ud83d", UnicodeEscapeFormat.UnicodeNotation));
    }

    [Fact]
    public void ToEscapes_HighSurrogateBeforePlainCharacter_DoesNotSwallowIt()
    {
        Assert.Equal("U+D83D U+0041", UnicodeEscapeTestHost.Encode("\ud83dA", UnicodeEscapeFormat.UnicodeNotation));
    }

    [Theory]
    [InlineData(UnicodeEscapeFormat.BracedCodePoint, "\\u{D800}")]
    [InlineData(UnicodeEscapeFormat.Utf32CodePoint, "\\U0000D800")]
    [InlineData(UnicodeEscapeFormat.HexEntity, "&#xD800;")]
    [InlineData(UnicodeEscapeFormat.DecimalEntity, "&#55296;")]
    [InlineData(UnicodeEscapeFormat.CssEscape, "\\D800")]
    public void ToEscapes_LoneSurrogate_KeepsItsValueInEveryFormat(UnicodeEscapeFormat format, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Encode("\ud800", format));
    }

    [Fact]
    public void ToEscapes_OnlyNonAscii_LoneSurrogateIsStillEscaped()
    {
        Assert.Equal("aU+D800", UnicodeEscapeTestHost.Encode("a\ud800", UnicodeEscapeFormat.UnicodeNotation, true, true));
    }

    [Fact]
    public void ToEscapes_Css_AddsASpaceOnlyWhenTheNextCharacterWouldExtendTheEscape()
    {
        string result = UnicodeEscapeTestHost.Encode("éa éz\U000000F6", UnicodeEscapeFormat.CssEscape, false, true);

        Assert.Equal("\\E9 a \\E9z\\F6", result);
    }

    [Fact]
    public void ToEscapes_Css_KeepsASpaceThatTheEscapeWouldOtherwiseSwallow()
    {
        Assert.Equal("\\E9  x", UnicodeEscapeTestHost.Encode("é x", UnicodeEscapeFormat.CssEscape, false, true));
    }

    [Fact]
    public void ToEscapes_Css_SeparatorSpaceDoublesAsTheTerminator()
    {
        string result = UnicodeEscapeTestHost.Encode("é€" + UnicodeEscapeTestHost.Emoji, UnicodeEscapeFormat.CssEscape, true, false);

        Assert.Equal("\\E9 \\20AC \\1F600", result);
    }

    [Fact]
    public void ToEscapes_UnicodeNotation_EscapesAHexDigitThatFollowsAnEscape()
    {
        string result = UnicodeEscapeTestHost.Encode("éaéz", UnicodeEscapeFormat.UnicodeNotation, false, true);

        Assert.Equal("U+00E9U+0061U+00E9z", result);
    }

    [Fact]
    public void ToEscapes_UnicodeNotation_KeepsAHexDigitThatFollowsKeptText()
    {
        Assert.Equal("abU+00E9", UnicodeEscapeTestHost.Encode("abé", UnicodeEscapeFormat.UnicodeNotation, true, true));
    }

    [Theory]
    [InlineData("é é", "U+00E9 U+0020 U+00E9")]
    [InlineData("é x", "U+00E9 x")]
    [InlineData("é ", "U+00E9 ")]
    [InlineData("a é", "a U+00E9")]
    [InlineData("é  x", "U+00E9 U+0020 x")]
    [InlineData("é \t", "U+00E9 U+0020 U+0009")]
    public void ToEscapes_OnlyNonAscii_EscapesASpaceThatTheReaderWouldDrop(string text, string expected)
    {
        Assert.Equal(expected, UnicodeEscapeTestHost.Encode(text, UnicodeEscapeFormat.UnicodeNotation, true, true));
    }
}
