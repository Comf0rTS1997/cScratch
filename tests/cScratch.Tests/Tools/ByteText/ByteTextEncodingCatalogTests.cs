using System.Text;
using cScratch.Core.Tools.ByteText;

namespace cScratch.Tests.Tools.ByteText;

public sealed class ByteTextEncodingCatalogTests
{
    private static readonly int[] CommonCodePages =
    [
        ByteTextEncodingCatalog.Utf8CodePage,
        ByteTextEncodingCatalog.Utf16LittleEndianCodePage,
        ByteTextEncodingCatalog.Utf16BigEndianCodePage,
        ByteTextEncodingCatalog.Utf32LittleEndianCodePage,
        ByteTextEncodingCatalog.Utf32BigEndianCodePage,
        ByteTextEncodingCatalog.AsciiCodePage,
        ByteTextEncodingCatalog.Latin1CodePage,
        ByteTextEncodingCatalog.Windows1252CodePage,
    ];

    public static TheoryData<int> AllCodePages()
    {
        TheoryData<int> data = [];
        foreach (ByteTextEncoding encoding in ByteTextTestHost.Catalog.Encodings)
        {
            data.Add(encoding.CodePage);
        }

        return data;
    }

    [Fact]
    public void Encodings_ListsTheCommonOnesFirstInOrder()
    {
        IEnumerable<int> firstCodePages = ByteTextTestHost.Catalog.Encodings.Take(CommonCodePages.Length).Select(encoding => encoding.CodePage);

        Assert.Equal(CommonCodePages, firstCodePages);
    }

    [Fact]
    public void Encodings_SortsTheRestByDisplayName()
    {
        IEnumerable<string> rest = ByteTextTestHost.Catalog.Encodings.Skip(CommonCodePages.Length).Select(encoding => encoding.DisplayName);

        Assert.Equal(rest.OrderBy(name => name, StringComparer.OrdinalIgnoreCase), rest);
    }

    [Fact]
    public void Encodings_HaveNoDuplicatesAndOfferTheCodePages()
    {
        IReadOnlyList<ByteTextEncoding> encodings = ByteTextTestHost.Catalog.Encodings;

        Assert.Equal(encodings.Count, encodings.Select(encoding => encoding.CodePage).Distinct().Count());
        Assert.Equal(encodings.Count, encodings.Select(encoding => encoding.DisplayName).Distinct().Count());
        Assert.Contains(encodings, encoding => encoding.CodePage == ByteTextTestHost.ShiftJisCodePage);
        Assert.True(encodings.Count > CommonCodePages.Length + 20);
    }

    [Fact]
    public void Encodings_LeaveOutUtf7()
    {
        Assert.DoesNotContain(ByteTextTestHost.Catalog.Encodings, encoding => encoding.CodePage == ByteTextTestHost.Utf7CodePage);
    }

    [Theory]
    [MemberData(nameof(AllCodePages))]
    public void CreateStrict_EveryEncodingThrowsInsteadOfSubstituting(int codePage)
    {
        Encoding strict = ByteTextTestHost.Catalog.CreateStrict(ByteTextTestHost.Encoding(codePage));

        Assert.Equal(codePage, strict.CodePage);
        Assert.IsType<EncoderExceptionFallback>(strict.EncoderFallback);
        Assert.IsType<DecoderExceptionFallback>(strict.DecoderFallback);
    }

    [Fact]
    public void CodeUnitBytes_IsTheUnitOfTheUnicodeEncodingsAndOneForTheRest()
    {
        Assert.Equal(2, ByteTextTestHost.Encoding(ByteTextEncodingCatalog.Utf16BigEndianCodePage).CodeUnitBytes);
        Assert.Equal(4, ByteTextTestHost.Encoding(ByteTextEncodingCatalog.Utf32LittleEndianCodePage).CodeUnitBytes);
        Assert.Equal(1, ByteTextTestHost.Encoding(ByteTextEncodingCatalog.Utf8CodePage).CodeUnitBytes);
        Assert.Equal(1, ByteTextTestHost.Encoding(ByteTextTestHost.ShiftJisCodePage).CodeUnitBytes);
    }

    [Fact]
    public void IndexOf_UnknownCodePage_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ByteTextTestHost.Catalog.IndexOf(ByteTextTestHost.Utf7CodePage));
    }
}
