using cScratch.Core.Tools.ByteText;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Tests.Tools.ByteText;

public sealed class ByteTextEncodeTests
{
    private const string Emoji = "\U0001F600";

    [Theory]
    [InlineData(ByteTextOutputFormat.HexLower, true, "c3 a9 41")]
    [InlineData(ByteTextOutputFormat.HexLower, false, "c3a941")]
    [InlineData(ByteTextOutputFormat.HexUpper, true, "C3 A9 41")]
    [InlineData(ByteTextOutputFormat.HexUpper, false, "C3A941")]
    [InlineData(ByteTextOutputFormat.Binary, true, "11000011 10101001 01000001")]
    [InlineData(ByteTextOutputFormat.Binary, false, "110000111010100101000001")]
    public void ToByteText_SpellsEachFormatGroupedAndContinuous(ByteTextOutputFormat format, bool group, string expected)
    {
        string result = ByteTextTestHost.ToByteText("éA", ByteTextEncodingCatalog.Utf8CodePage, format, group);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ToByteText_Binary_MatchesTheDocumentedExample()
    {
        string result = ByteTextTestHost.ToByteText("Hi", ByteTextEncodingCatalog.Utf8CodePage, ByteTextOutputFormat.Binary, true);

        Assert.Equal("01001000 01101001", result);
    }

    [Theory]
    [InlineData(ByteTextEncodingCatalog.Utf8CodePage, "f0 9f 98 80")]
    [InlineData(ByteTextEncodingCatalog.Utf16LittleEndianCodePage, "3d d8 00 de")]
    [InlineData(ByteTextEncodingCatalog.Utf16BigEndianCodePage, "d8 3d de 00")]
    [InlineData(ByteTextEncodingCatalog.Utf32LittleEndianCodePage, "00 f6 01 00")]
    [InlineData(ByteTextEncodingCatalog.Utf32BigEndianCodePage, "00 01 f6 00")]
    public void ToByteText_SurrogatePair_EncodesAsOneCharacter(int codePage, string expected)
    {
        string result = ByteTextTestHost.ToByteText(Emoji, codePage, ByteTextOutputFormat.HexLower, true);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(ByteTextEncodingCatalog.Utf8CodePage, "41")]
    [InlineData(ByteTextEncodingCatalog.Utf16LittleEndianCodePage, "41 00")]
    [InlineData(ByteTextEncodingCatalog.Utf16BigEndianCodePage, "00 41")]
    [InlineData(ByteTextEncodingCatalog.Utf32LittleEndianCodePage, "41 00 00 00")]
    [InlineData(ByteTextEncodingCatalog.Utf32BigEndianCodePage, "00 00 00 41")]
    public void ToByteText_WritesNoByteOrderMark(int codePage, string expected)
    {
        string result = ByteTextTestHost.ToByteText("A", codePage, ByteTextOutputFormat.HexLower, true);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ToByteText_Windows1252_UsesItsOwnMapping()
    {
        string result = ByteTextTestHost.ToByteText("€", ByteTextEncodingCatalog.Windows1252CodePage, ByteTextOutputFormat.HexLower, false);

        Assert.Equal("80", result);
    }

    [Fact]
    public void ToByteText_ShiftJis_EncodesDoubleByteCharacters()
    {
        string result = ByteTextTestHost.ToByteText("日本語", ByteTextTestHost.ShiftJisCodePage, ByteTextOutputFormat.HexLower, true);

        Assert.Equal("93 fa 96 7b 8c ea", result);
    }

    [Theory]
    [InlineData(ByteTextOutputFormat.HexLower)]
    [InlineData(ByteTextOutputFormat.HexUpper)]
    [InlineData(ByteTextOutputFormat.Binary)]
    public void ToByteText_EmptyText_GivesEmptyResult(ByteTextOutputFormat format)
    {
        Assert.Equal(string.Empty, ByteTextTestHost.ToByteText(string.Empty, ByteTextEncodingCatalog.Utf8CodePage, format, true));
    }

    [Fact]
    public void ToByteText_AsciiCannotRepresentAccent_NamesCharacterAndPosition()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(
            () => ByteTextTestHost.ToByteText("abé", ByteTextEncodingCatalog.AsciiCodePage, ByteTextOutputFormat.HexLower, true));

        Assert.Contains("Character 3", exception.Message);
        Assert.Contains("U+00E9", exception.Message);
        Assert.Contains("ASCII", exception.Message);
    }

    [Fact]
    public void ToByteText_Latin1CannotRepresentEuroSign_Throws()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(
            () => ByteTextTestHost.ToByteText("€", ByteTextEncodingCatalog.Latin1CodePage, ByteTextOutputFormat.HexLower, true));

        Assert.Contains("U+20AC", exception.Message);
    }

    [Fact]
    public void ToByteText_AsciiCannotRepresentSurrogatePair_NamesTheWholeCodePoint()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(
            () => ByteTextTestHost.ToByteText("a" + Emoji, ByteTextEncodingCatalog.AsciiCodePage, ByteTextOutputFormat.HexLower, true));

        Assert.Contains("Character 2", exception.Message);
        Assert.Contains("U+1F600", exception.Message);
    }

    [Theory]
    [InlineData(ByteTextEncodingCatalog.Utf8CodePage)]
    [InlineData(ByteTextEncodingCatalog.Utf16LittleEndianCodePage)]
    [InlineData(ByteTextEncodingCatalog.Utf32BigEndianCodePage)]
    public void ToByteText_LoneSurrogate_ThrowsInsteadOfSubstituting(int codePage)
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(
            () => ByteTextTestHost.ToByteText("a\ud800b", codePage, ByteTextOutputFormat.HexLower, true));

        Assert.Contains("U+D800", exception.Message);
    }

    [Fact]
    public void ToByteText_ShiftJisCannotRepresentEmoji_Throws()
    {
        Assert.Throws<ToolEncodingException>(
            () => ByteTextTestHost.ToByteText(Emoji, ByteTextTestHost.ShiftJisCodePage, ByteTextOutputFormat.HexLower, true));
    }
}
