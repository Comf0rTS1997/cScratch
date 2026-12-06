using cScratch.Core.Tools.Encodings;

namespace cScratch.Tests.Tools.Encodings;

public sealed class ToolEncodingConverterTests
{
    private static readonly byte[] SampleBytes = [0x00, 0xfb, 0xff, 0x10];

    [Theory]
    [InlineData("00fbff10")]
    [InlineData("00 FB ff 10")]
    [InlineData("0x00fbff10")]
    [InlineData("  00fb\r\nff10  ")]
    public void ParseHex_AcceptsCaseWhitespaceAndPrefix(string text)
    {
        Assert.Equal(SampleBytes, ToolEncodingConverter.ParseHex(text));
    }

    [Fact]
    public void ParseHex_OddDigitCount_Throws()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ToolEncodingConverter.ParseHex("abc"));

        Assert.Contains("even number", exception.Message);
    }

    [Fact]
    public void ParseHex_NonHexCharacter_NamesTheCharacter()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ToolEncodingConverter.ParseHex("0g"));

        Assert.Contains("'g'", exception.Message);
    }

    [Theory]
    [InlineData("APv/EA==")]
    [InlineData("APv/EA")]
    [InlineData("APv_EA")]
    [InlineData("AP v/\nEA==")]
    public void ParseBase64_AcceptsStandardUrlSafeAndUnpadded(string text)
    {
        Assert.Equal(SampleBytes, ToolEncodingConverter.ParseBase64(text));
    }

    [Theory]
    [InlineData("A")]
    [InlineData("AP*/EA==")]
    [InlineData("APv/EA===")]
    public void ParseBase64_Malformed_Throws(string text)
    {
        Assert.Throws<ToolEncodingException>(() => ToolEncodingConverter.ParseBase64(text));
    }

    [Theory]
    [InlineData(ToolEncodingFormat.HexLower, "00fbff10")]
    [InlineData(ToolEncodingFormat.HexUpper, "00FBFF10")]
    [InlineData(ToolEncodingFormat.Base64, "APv/EA==")]
    [InlineData(ToolEncodingFormat.Base64Url, "APv_EA")]
    public void Format_WritesEachByteFormat(ToolEncodingFormat format, string expected)
    {
        Assert.Equal(expected, ToolEncodingConverter.Format(SampleBytes, format));
    }

    [Theory]
    [InlineData(ToolEncodingFormat.HexLower)]
    [InlineData(ToolEncodingFormat.HexUpper)]
    [InlineData(ToolEncodingFormat.Base64)]
    [InlineData(ToolEncodingFormat.Base64Url)]
    public void Parse_ReadsBackWhatFormatWrote(ToolEncodingFormat format)
    {
        string text = ToolEncodingConverter.Format(SampleBytes, format);

        Assert.Equal(SampleBytes, ToolEncodingConverter.Parse(text, format));
    }

    [Theory]
    [InlineData(ToolEncoding.Utf8, "c3a9")]
    [InlineData(ToolEncoding.Utf16LittleEndian, "e900")]
    [InlineData(ToolEncoding.Utf16BigEndian, "00e9")]
    [InlineData(ToolEncoding.Latin1, "e9")]
    public void GetBytes_EncodesTextInTheChosenCharset(ToolEncoding encoding, string expectedHex)
    {
        byte[] bytes = ToolEncodingConverter.GetBytes("é", encoding);

        Assert.Equal(expectedHex, Convert.ToHexStringLower(bytes));
        Assert.Equal("é", ToolEncodingConverter.GetString(bytes, encoding));
    }

    [Fact]
    public void GetBytes_HexAndBase64_DecodeInsteadOfEncoding()
    {
        Assert.Equal(SampleBytes, ToolEncodingConverter.GetBytes("00fbff10", ToolEncoding.Hex));
        Assert.Equal(SampleBytes, ToolEncodingConverter.GetBytes("APv/EA==", ToolEncoding.Base64));
    }

    [Fact]
    public void GetBytes_NonAsciiTextAsAscii_Throws()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ToolEncodingConverter.GetBytes("café", ToolEncoding.Ascii));

        Assert.Contains("ASCII", exception.Message);
    }

    [Fact]
    public void GetString_InvalidUtf8_Throws()
    {
        ToolEncodingException exception = Assert.Throws<ToolEncodingException>(() => ToolEncodingConverter.GetString([0xc3, 0x28], ToolEncoding.Utf8));

        Assert.Contains("UTF-8", exception.Message);
    }

    [Fact]
    public void GetString_OddLengthUtf16_Throws()
    {
        Assert.Throws<ToolEncodingException>(() => ToolEncodingConverter.GetString([0x41, 0x00, 0x42], ToolEncoding.Utf16LittleEndian));
    }

    [Fact]
    public void GetString_HexAndBase64_FormatTheBytes()
    {
        Assert.Equal("00fbff10", ToolEncodingConverter.GetString(SampleBytes, ToolEncoding.Hex));
        Assert.Equal("APv/EA==", ToolEncodingConverter.GetString(SampleBytes, ToolEncoding.Base64));
    }
}
