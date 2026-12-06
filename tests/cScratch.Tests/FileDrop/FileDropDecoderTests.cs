using System.Text;
using cScratch.Core.FileDrop;
using cScratch.Core.Tools.ByteText;

namespace cScratch.Tests.FileDrop;

public sealed class FileDropDecoderTests
{
    private const int Windows1251CodePage = 1251;
    private const int Windows1252CodePage = ByteTextEncodingCatalog.Windows1252CodePage;

    private static readonly byte[] utf8Mark = [0xEF, 0xBB, 0xBF];
    private static readonly byte[] utf16LittleEndianMark = [0xFF, 0xFE];
    private static readonly byte[] utf16BigEndianMark = [0xFE, 0xFF];
    private static readonly byte[] utf32LittleEndianMark = [0xFF, 0xFE, 0x00, 0x00];
    private static readonly byte[] utf32BigEndianMark = [0x00, 0x00, 0xFE, 0xFF];

    private static readonly Encoding utf32LittleEndian = new UTF32Encoding(false, false);
    private static readonly Encoding utf32BigEndian = new UTF32Encoding(true, false);

    [Fact]
    public void Constructor_NullEncoding_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new FileDropDecoder(null!));
    }

    [Fact]
    public void NullSymbol_IsTheUnicodeSymbolForNull()
    {
        Assert.Equal('␀', FileDropDecoder.NullSymbol);
    }

    [Fact]
    public void Decode_Utf8Mark_DropsTheMark()
    {
        Assert.Equal("héllo", CreateDecoder().Decode(Join(utf8Mark, Encoding.UTF8.GetBytes("héllo"))));
    }

    [Fact]
    public void Decode_Utf16LittleEndianMark_DropsTheMark()
    {
        Assert.Equal("héllo", CreateDecoder().Decode(Join(utf16LittleEndianMark, Encoding.Unicode.GetBytes("héllo"))));
    }

    [Fact]
    public void Decode_Utf16BigEndianMark_DropsTheMark()
    {
        Assert.Equal("héllo", CreateDecoder().Decode(Join(utf16BigEndianMark, Encoding.BigEndianUnicode.GetBytes("héllo"))));
    }

    [Fact]
    public void Decode_Utf32LittleEndianMark_IsNotTakenForUtf16()
    {
        Assert.Equal("héllo", CreateDecoder().Decode(Join(utf32LittleEndianMark, utf32LittleEndian.GetBytes("héllo"))));
    }

    [Fact]
    public void Decode_Utf32BigEndianMark_DropsTheMark()
    {
        Assert.Equal("héllo", CreateDecoder().Decode(Join(utf32BigEndianMark, utf32BigEndian.GetBytes("héllo"))));
    }

    [Theory]
    [MemberData(nameof(MarksWithoutContent))]
    public void Decode_MarkOnly_GivesEmptyText(byte[] mark)
    {
        Assert.Equal(string.Empty, CreateDecoder().Decode(mark));
    }

    [Fact]
    public void Decode_PlainUtf8_DecodesAsUtf8()
    {
        Assert.Equal("héllo ✓ 😀", CreateDecoder().Decode(Encoding.UTF8.GetBytes("héllo ✓ 😀")));
    }

    [Fact]
    public void Decode_PlainUtf8_KeepsLineBreaksAsTheyAre()
    {
        Assert.Equal("a\r\nb\nc", CreateDecoder().Decode(Encoding.UTF8.GetBytes("a\r\nb\nc")));
    }

    [Fact]
    public void Decode_InvalidUtf8_UsesTheLegacyEncoding()
    {
        byte[] bytes = [0x63, 0x61, 0x66, 0xE9];

        Assert.Equal("café", CreateDecoder().Decode(bytes));
    }

    [Fact]
    public void Decode_InvalidUtf8_UsesTheEncodingItWasGiven()
    {
        byte[] bytes = [0xC0];
        FileDropDecoder cyrillic = new(GetCodePage(Windows1251CodePage));
        FileDropDecoder western = new(GetCodePage(Windows1252CodePage));

        Assert.Equal("А", cyrillic.Decode(bytes));
        Assert.Equal("À", western.Decode(bytes));
    }

    [Fact]
    public void Decode_TruncatedUtf8Sequence_UsesTheLegacyEncoding()
    {
        byte[] bytes = [0x61, 0xC3];

        Assert.Equal("aÃ", CreateDecoder().Decode(bytes));
    }

    [Fact]
    public void Decode_Empty_IsEmptyText()
    {
        Assert.Equal(string.Empty, CreateDecoder().Decode([]));
    }

    [Fact]
    public void Decode_BinaryBytes_DecodeInsteadOfBeingRefused()
    {
        byte[] bytes = [0x4D, 0x5A, 0x01, 0xE9, 0xFF];

        Assert.Equal("MZ\u0001éÿ", CreateDecoder().Decode(bytes));
    }

    [Fact]
    public void Decode_ZeroBytesInUtf8_BecomeTheNullSymbol()
    {
        Assert.Equal("MZ␀\u0001", CreateDecoder().Decode([0x4D, 0x5A, 0x00, 0x01]));
    }

    [Fact]
    public void Decode_ZeroBytesInLegacyText_BecomeTheNullSymbol()
    {
        Assert.Equal("MZ␀é␀", CreateDecoder().Decode([0x4D, 0x5A, 0x00, 0xE9, 0x00]));
    }

    [Fact]
    public void Decode_ZeroCharactersBehindAMark_BecomeTheNullSymbol()
    {
        Assert.Equal("a␀b", CreateDecoder().Decode(Join(utf16LittleEndianMark, Encoding.Unicode.GetBytes("a\0b"))));
        Assert.Equal("a␀b", CreateDecoder().Decode(Join(utf8Mark, Encoding.UTF8.GetBytes("a\0b"))));
        Assert.Equal("a␀b", CreateDecoder().Decode(Join(utf32BigEndianMark, utf32BigEndian.GetBytes("a\0b"))));
    }

    [Fact]
    public void Decode_NoZeroCharacter_LeavesTheTextAlone()
    {
        Assert.DoesNotContain(FileDropDecoder.NullSymbol, CreateDecoder().Decode(Encoding.UTF8.GetBytes("plain text")));
    }

    [Fact]
    public void Decode_Utf16WithoutMarkAndWithNonAscii_IsLegacyGibberishWithTheNullSymbol()
    {
        string decoded = CreateDecoder().Decode(Encoding.Unicode.GetBytes("héllo"));

        Assert.Equal("h␀é␀l␀l␀o␀", decoded);
    }

    [Fact]
    public void Decode_Utf16WithoutMarkAndAsciiOnly_IsUtf8WithTheNullSymbol()
    {
        Assert.Equal("h␀i␀", CreateDecoder().Decode(Encoding.Unicode.GetBytes("hi")));
    }

    public static TheoryData<byte[]> MarksWithoutContent()
    {
        return new TheoryData<byte[]>
        {
            utf8Mark,
            utf16LittleEndianMark,
            utf16BigEndianMark,
            utf32LittleEndianMark,
            utf32BigEndianMark
        };
    }

    private static FileDropDecoder CreateDecoder()
    {
        return new FileDropDecoder(GetCodePage(Windows1252CodePage));
    }

    // The provider is used directly, so no test depends on the process-wide registration.
    private static Encoding GetCodePage(int codePage)
    {
        return CodePagesEncodingProvider.Instance.GetEncoding(codePage) ?? throw new InvalidOperationException($"Code page {codePage} is not available.");
    }

    private static byte[] Join(byte[] first, byte[] second)
    {
        return [.. first, .. second];
    }
}
