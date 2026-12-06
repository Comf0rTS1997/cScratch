using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

public sealed class BarcodeCatalogTests
{
    private static readonly IReadOnlyDictionary<BarcodeFormat, string> ExpectedNames = new Dictionary<BarcodeFormat, string>
    {
        [BarcodeFormat.QrCode] = "QR Code",
        [BarcodeFormat.DataMatrix] = "Data Matrix",
        [BarcodeFormat.Aztec] = "Aztec",
        [BarcodeFormat.Pdf417] = "PDF417",
        [BarcodeFormat.MaxiCode] = "MaxiCode",
        [BarcodeFormat.Code128] = "Code 128",
        [BarcodeFormat.Code39] = "Code 39",
        [BarcodeFormat.Code93] = "Code 93",
        [BarcodeFormat.Codabar] = "Codabar",
        [BarcodeFormat.Ean8] = "EAN-8",
        [BarcodeFormat.Ean13] = "EAN-13",
        [BarcodeFormat.UpcA] = "UPC-A",
        [BarcodeFormat.UpcE] = "UPC-E",
        [BarcodeFormat.Itf] = "ITF",
        [BarcodeFormat.Msi] = "MSI",
        [BarcodeFormat.Plessey] = "Plessey",
        [BarcodeFormat.Rss14] = "GS1 DataBar",
        [BarcodeFormat.RssExpanded] = "GS1 DataBar Expanded",
    };

    private static readonly BarcodeFormat[] MatrixFormats = [BarcodeFormat.QrCode, BarcodeFormat.DataMatrix, BarcodeFormat.Aztec, BarcodeFormat.Pdf417, BarcodeFormat.MaxiCode];
    private static readonly BarcodeFormat[] ReadOnlyFormats = [BarcodeFormat.MaxiCode, BarcodeFormat.Rss14, BarcodeFormat.RssExpanded];

    private readonly BarcodeCatalog catalog = new();

    [Fact]
    public void Formats_ListEveryFormatExactlyOnce()
    {
        BarcodeFormat[] listed = catalog.Formats.Select(descriptor => descriptor.Format).ToArray();

        Assert.Equal(Enum.GetValues<BarcodeFormat>().Order(), listed.Order());
        Assert.Equal(listed.Length, listed.Distinct().Count());
    }

    [Fact]
    public void Formats_UseTheExpectedDisplayNames()
    {
        foreach (BarcodeFormatDescriptor descriptor in catalog.Formats)
        {
            Assert.Equal(ExpectedNames[descriptor.Format], descriptor.DisplayName);
        }
    }

    [Fact]
    public void Formats_OnlyTheFormatsZxingCannotWriteAreReadOnly()
    {
        BarcodeFormat[] notGenerated = catalog.Formats.Where(descriptor => !descriptor.CanGenerate).Select(descriptor => descriptor.Format).ToArray();

        Assert.Equal(ReadOnlyFormats.Order(), notGenerated.Order());
    }

    [Fact]
    public void Formats_OnlyPlesseyCannotBeRead()
    {
        BarcodeFormat[] notRead = catalog.Formats.Where(descriptor => !descriptor.CanRead).Select(descriptor => descriptor.Format).ToArray();

        Assert.Equal([BarcodeFormat.Plessey], notRead);
    }

    [Fact]
    public void Formats_MatrixSymbologiesAreMatrixAndTheRestLinear()
    {
        foreach (BarcodeFormatDescriptor descriptor in catalog.Formats)
        {
            BarcodeDimension expected = MatrixFormats.Contains(descriptor.Format) ? BarcodeDimension.Matrix : BarcodeDimension.Linear;

            Assert.Equal(expected, descriptor.Dimension);
        }
    }

    [Fact]
    public void Formats_EveryFormatHasAnInputRule()
    {
        Assert.All(catalog.Formats, descriptor => Assert.False(string.IsNullOrWhiteSpace(descriptor.InputRule)));
    }

    [Fact]
    public void Get_ReturnsTheMatchingDescriptor()
    {
        BarcodeFormatDescriptor descriptor = catalog.Get(BarcodeFormat.Ean13);

        Assert.Equal(BarcodeFormat.Ean13, descriptor.Format);
        Assert.Equal("EAN-13", descriptor.DisplayName);
    }

    [Fact]
    public void Get_UnknownFormat_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Get((BarcodeFormat)int.MaxValue));
    }
}
