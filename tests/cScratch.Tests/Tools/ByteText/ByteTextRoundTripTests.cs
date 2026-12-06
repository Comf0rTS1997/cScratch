using cScratch.Core.Tools.ByteText;

namespace cScratch.Tests.Tools.ByteText;

public sealed class ByteTextRoundTripTests
{
    private const string Unicode = "Aé€\U0001F600日本 line\r\nbreak\ttab";
    private const string Western = "Aéü 1+1=2\r\n";

    public static TheoryData<int, string> EncodingSamples()
    {
        return new TheoryData<int, string>
        {
            { ByteTextEncodingCatalog.Utf8CodePage, Unicode },
            { ByteTextEncodingCatalog.Utf16LittleEndianCodePage, Unicode },
            { ByteTextEncodingCatalog.Utf16BigEndianCodePage, Unicode },
            { ByteTextEncodingCatalog.Utf32LittleEndianCodePage, Unicode },
            { ByteTextEncodingCatalog.Utf32BigEndianCodePage, Unicode },
            { ByteTextEncodingCatalog.AsciiCodePage, "Plain ASCII\r\n\ttext ~!" },
            { ByteTextEncodingCatalog.Latin1CodePage, Western },
            { ByteTextEncodingCatalog.Windows1252CodePage, Western + "€“" },
            { ByteTextTestHost.ShiftJisCodePage, "日本語 ABC テスト" },
        };
    }

    [Theory]
    [MemberData(nameof(EncodingSamples))]
    public void HexRoundTrip_RestoresTheText(int codePage, string text)
    {
        foreach (ByteTextOutputFormat format in new[] { ByteTextOutputFormat.HexLower, ByteTextOutputFormat.HexUpper })
        {
            foreach (bool group in new[] { true, false })
            {
                string spelled = ByteTextTestHost.ToByteText(text, codePage, format, group);

                Assert.Equal(text, ByteTextTestHost.ToText(spelled, codePage, ByteTextInputFormat.Hex));
            }
        }
    }

    [Theory]
    [MemberData(nameof(EncodingSamples))]
    public void BinaryRoundTrip_RestoresTheText(int codePage, string text)
    {
        foreach (bool group in new[] { true, false })
        {
            string spelled = ByteTextTestHost.ToByteText(text, codePage, ByteTextOutputFormat.Binary, group);

            Assert.Equal(text, ByteTextTestHost.ToText(spelled, codePage, ByteTextInputFormat.Binary));
        }
    }

    [Fact]
    public void ToByteText_GroupedAndContinuousOnlyDifferByTheSpaces()
    {
        string grouped = ByteTextTestHost.ToByteText(Unicode, ByteTextEncodingCatalog.Utf8CodePage, ByteTextOutputFormat.Binary, true);
        string continuous = ByteTextTestHost.ToByteText(Unicode, ByteTextEncodingCatalog.Utf8CodePage, ByteTextOutputFormat.Binary, false);

        Assert.Equal(continuous, grouped.Replace(" ", string.Empty));
        Assert.All(grouped.Split(' '), group => Assert.Equal(8, group.Length));
    }

    [Fact]
    public void ToText_LargeInput_RoundTripsInOnePass()
    {
        string text = string.Concat(Enumerable.Repeat(Unicode, 5_000));

        string spelled = ByteTextTestHost.ToByteText(text, ByteTextEncodingCatalog.Utf8CodePage, ByteTextOutputFormat.Binary, true);

        Assert.Equal(text, ByteTextTestHost.ToText(spelled, ByteTextEncodingCatalog.Utf8CodePage, ByteTextInputFormat.Binary));
    }
}
