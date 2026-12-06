using cScratch.Core.Tools.ByteText;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Tests.Tools.ByteText;

public sealed class ByteTextDecodeTests
{
    private const int Utf8 = ByteTextEncodingCatalog.Utf8CodePage;

    [Theory]
    [InlineData("4869")]
    [InlineData("48 69")]
    [InlineData("48 69 ")]
    [InlineData("0x48 0x69")]
    [InlineData("0X48 0x69")]
    [InlineData("0x4869")]
    [InlineData("48 0x69")]
    [InlineData("  4\t8\r\n6 9\n")]
    [InlineData("0x4 0x8 0x6 0x9")]
    public void ToText_Hex_IgnoresWhitespaceAndPrefixes(string byteText)
    {
        Assert.Equal("Hi", ByteTextTestHost.ToText(byteText, Utf8, ByteTextInputFormat.Hex));
    }

    [Theory]
    [InlineData("c3a9")]
    [InlineData("C3A9")]
    [InlineData("C3 a9")]
    public void ToText_Hex_AcceptsEitherCase(string byteText)
    {
        Assert.Equal("é", ByteTextTestHost.ToText(byteText, Utf8, ByteTextInputFormat.Hex));
    }

    [Theory]
    [InlineData("01001000 01101001")]
    [InlineData("0100100001101001")]
    [InlineData("01001000\n01101001\t")]
    [InlineData("  0100 1000\r\n0110 1001  ")]
    [InlineData("0 1 0 0 1 0 0 0 0 1 1 0 1 0 0 1")]
    public void ToText_Binary_IgnoresWhitespaceAndGrouping(string byteText)
    {
        Assert.Equal("Hi", ByteTextTestHost.ToText(byteText, Utf8, ByteTextInputFormat.Binary));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public void ToText_NoDigits_GivesEmptyTextWithoutError(string byteText)
    {
        Assert.Equal(string.Empty, ByteTextTestHost.ToText(byteText, Utf8, ByteTextInputFormat.Hex));
        Assert.Equal(string.Empty, ByteTextTestHost.ToText(byteText, Utf8, ByteTextInputFormat.Binary));
    }

    [Fact]
    public void ToText_Hex_BadCharacter_NamesCharacterAndPosition()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText("48 zz", Utf8, ByteTextInputFormat.Hex));

        Assert.Contains("'z'", exception.Message);
        Assert.Contains("position 4", exception.Message);
    }

    [Fact]
    public void ToText_Hex_PrefixInsideAGroup_IsABadCharacter()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText("480x69", Utf8, ByteTextInputFormat.Hex));

        Assert.Contains("'x'", exception.Message);
        Assert.Contains("position 4", exception.Message);
    }

    [Fact]
    public void ToText_Hex_NonAsciiCharacter_GivesItsCodePoint()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText("48é", Utf8, ByteTextInputFormat.Hex));

        Assert.Contains("U+00E9", exception.Message);
        Assert.Contains("position 3", exception.Message);
    }

    [Fact]
    public void ToText_Hex_OddDigitCount_Throws()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText("486", Utf8, ByteTextInputFormat.Hex));

        Assert.Contains("3 hex digits", exception.Message);
    }

    [Fact]
    public void ToText_Binary_BadCharacter_NamesCharacterAndPosition()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText("0100 2000", Utf8, ByteTextInputFormat.Binary));

        Assert.Contains("'2'", exception.Message);
        Assert.Contains("position 6", exception.Message);
    }

    [Fact]
    public void ToText_Binary_HexDigitIsABadCharacter()
    {
        Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText("0100100a", Utf8, ByteTextInputFormat.Binary));
    }

    [Theory]
    [InlineData("0100100", "7 bits")]
    [InlineData("01001000 011", "11 bits")]
    [InlineData("0", "1 bits")]
    public void ToText_Binary_NotAMultipleOfEight_Throws(string byteText, string expected)
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText(byteText, Utf8, ByteTextInputFormat.Binary));

        Assert.Contains(expected, exception.Message);
    }

    [Fact]
    public void ToText_Binary_BadCharacterIsReportedBeforeTheBitCount()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText("010x", Utf8, ByteTextInputFormat.Binary));

        Assert.Contains("'x'", exception.Message);
    }

    [Theory]
    [InlineData(ByteTextEncodingCatalog.Utf16LittleEndianCodePage, "41", 2)]
    [InlineData(ByteTextEncodingCatalog.Utf16BigEndianCodePage, "00 41 00", 2)]
    [InlineData(ByteTextEncodingCatalog.Utf32LittleEndianCodePage, "41 00 00", 4)]
    [InlineData(ByteTextEncodingCatalog.Utf32BigEndianCodePage, "00 00 00 41 00", 4)]
    public void ToText_PartialCodeUnit_Throws(int codePage, string byteText, int unit)
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText(byteText, codePage, ByteTextInputFormat.Hex));

        Assert.Contains($"multiple of {unit} bytes", exception.Message);
    }

    [Fact]
    public void ToText_InvalidUtf8_NamesTheByte()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText("41 42 ff 43", Utf8, ByteTextInputFormat.Hex));

        Assert.Contains("Byte 3", exception.Message);
        Assert.Contains("UTF-8", exception.Message);
    }

    [Fact]
    public void ToText_TruncatedUtf8Sequence_Throws()
    {
        Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText("c3", Utf8, ByteTextInputFormat.Hex));
    }

    [Fact]
    public void ToText_AsciiByteAboveSeven_Throws()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(
            () => ByteTextTestHost.ToText("41 80", ByteTextEncodingCatalog.AsciiCodePage, ByteTextInputFormat.Hex));

        Assert.Contains("ASCII", exception.Message);
    }

    [Theory]
    [InlineData(ByteTextEncodingCatalog.Utf16LittleEndianCodePage, "00 d8")]
    [InlineData(ByteTextEncodingCatalog.Utf16BigEndianCodePage, "d8 00")]
    [InlineData(ByteTextEncodingCatalog.Utf32LittleEndianCodePage, "00 d8 00 00")]
    public void ToText_UnpairedSurrogate_Throws(int codePage, string byteText)
    {
        Assert.Throws<ToolEncodingException>(() => ByteTextTestHost.ToText(byteText, codePage, ByteTextInputFormat.Hex));
    }

    [Fact]
    public void ToText_Windows1252_DecodesItsOwnMapping()
    {
        Assert.Equal("€", ByteTextTestHost.ToText("80", ByteTextEncodingCatalog.Windows1252CodePage, ByteTextInputFormat.Hex));
    }

    [Fact]
    public void ToText_Latin1_DecodesEveryByte()
    {
        Assert.Equal("ÿ", ByteTextTestHost.ToText("11111111", ByteTextEncodingCatalog.Latin1CodePage, ByteTextInputFormat.Binary));
    }

    [Fact]
    public void ToText_ShiftJis_DecodesDoubleByteCharacters()
    {
        string result = ByteTextTestHost.ToText("93fa 967b 8cea", ByteTextTestHost.ShiftJisCodePage, ByteTextInputFormat.Hex);

        Assert.Equal("日本語", result);
    }

    [Fact]
    public void ToText_SurrogatePairInUtf16_DecodesToOneCharacter()
    {
        Assert.Equal("\U0001F600", ByteTextTestHost.ToText("3d d8 00 de", ByteTextEncodingCatalog.Utf16LittleEndianCodePage, ByteTextInputFormat.Hex));
    }
}
