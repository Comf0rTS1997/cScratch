using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

public sealed class BarcodeRoundTripTests
{
    private const string UnicodeText = "héllo 世界";
    private const string MultiLineText = "line one\nline two\r\n\ttabbed";

    private readonly BarcodeGenerator generator = new();
    private readonly BarcodeReader reader = new();
    private readonly BarcodeCatalog catalog = new();

    public static TheoryData<BarcodeFormat> ReadableFormats()
    {
        var catalog = new BarcodeCatalog();
        var data = new TheoryData<BarcodeFormat>();
        foreach (BarcodeFormat format in BarcodeTestSamples.Texts.Keys.Where(format => catalog.Get(format).CanRead))
        {
            data.Add(format);
        }

        return data;
    }

    public static TheoryData<BarcodeFormat> UnicodeFormats()
    {
        return new TheoryData<BarcodeFormat>
        {
            BarcodeFormat.QrCode,
            BarcodeFormat.Aztec,
            BarcodeFormat.Pdf417,
        };
    }

    [Theory]
    [MemberData(nameof(ReadableFormats))]
    public void GeneratedPng_ReadsBackToTheSameFormatAndText(BarcodeFormat format)
    {
        byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(format));

        IReadOnlyList<BarcodeReadResult> results = reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None);

        BarcodeReadResult result = Assert.Single(results);
        Assert.Equal(format, result.Format);
        Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
    }

    [Fact]
    public void EveryGeneratableFormat_IsCoveredByASampleText()
    {
        BarcodeFormat[] generatable = catalog.Formats.Where(descriptor => descriptor.CanGenerate).Select(descriptor => descriptor.Format).ToArray();

        Assert.Equal(generatable.Order(), BarcodeTestSamples.Texts.Keys.Order());
    }

    [Theory]
    [MemberData(nameof(UnicodeFormats))]
    public void GeneratedPng_NonAsciiText_ReadsBackAsUtf8(BarcodeFormat format)
    {
        byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(format, UnicodeText));

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));

        Assert.Equal(format, result.Format);
        Assert.Equal(UnicodeText, result.Text);
    }

    [Fact]
    public void GeneratedPng_DataMatrixLatin1Text_ReadsBack()
    {
        const string latin1 = "héllo wörld";
        byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(BarcodeFormat.DataMatrix, latin1));

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));

        Assert.Equal(latin1, result.Text);
    }

    [Theory]
    [MemberData(nameof(UnicodeFormats))]
    public void GeneratedPng_MultiLineText_ReadsBackUnchanged(BarcodeFormat format)
    {
        byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(format, MultiLineText));

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));

        Assert.Equal(MultiLineText, result.Text);
    }

    [Theory]
    [InlineData(BarcodeFormat.Ean8, "1234567", "12345670")]
    [InlineData(BarcodeFormat.Ean13, "590123412345", "5901234123457")]
    [InlineData(BarcodeFormat.UpcA, "03600029145", "036000291452")]
    [InlineData(BarcodeFormat.UpcE, "0425261", "04252614")]
    public void GeneratedPng_CheckDigitLeftOut_IsAddedAndReadBack(BarcodeFormat format, string text, string expected)
    {
        byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(format, text));

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));

        Assert.Equal(format, result.Format);
        Assert.Equal(expected, result.Text);
    }

    [Theory]
    [InlineData("123456")]
    [InlineData("12345678901234")]
    [InlineData("12345678901234567890123456")]
    public void GeneratedPng_ItfOfSixOrMoreDigits_ReadsBack(string digits)
    {
        byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(BarcodeFormat.Itf, digits));

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));

        Assert.Equal(digits, result.Text);
    }

    [Fact]
    public void GeneratedPng_CodabarWithGuards_ReadsBackWithoutThem()
    {
        byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(BarcodeFormat.Codabar, "A12345B"));

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));

        Assert.Equal("12345", result.Text);
    }

    [Fact]
    public void GeneratedPng_Ean13StartingWithZero_ReadsBackAsUpcA()
    {
        byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(BarcodeFormat.Ean13, "0036000291452"));

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));

        Assert.Equal(BarcodeFormat.UpcA, result.Format);
        Assert.Equal("036000291452", result.Text);
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.Code128)]
    [InlineData(BarcodeFormat.Pdf417)]
    public void GeneratedPng_LightOnDark_ReadsBack(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format) with { Dark = BarcodeColor.White, Light = BarcodeColor.Black };

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(generator.GeneratePng(request)), CancellationToken.None));

        Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.Code128)]
    public void GeneratedPng_TransparentBackground_ReadsBackAsIfOnWhite(BarcodeFormat format)
    {
        var clear = new BarcodeColor(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MinValue);
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format) with { Light = clear };
        BarcodeImage premultiplied = BarcodeTestImages.Premultiply(BarcodeTestImages.DecodePng(generator.GeneratePng(request)));

        BarcodeReadResult result = Assert.Single(reader.Read(premultiplied, CancellationToken.None));

        Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.Code128)]
    public void GeneratedPng_ColouredCodeOnTransparentBackground_ReadsBack(BarcodeFormat format)
    {
        var clear = new BarcodeColor(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MinValue);
        var navy = new BarcodeColor(0, 0, 90, byte.MaxValue);
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format) with { Dark = navy, Light = clear };
        BarcodeImage premultiplied = BarcodeTestImages.Premultiply(BarcodeTestImages.DecodePng(generator.GeneratePng(request)));

        BarcodeReadResult result = Assert.Single(reader.Read(premultiplied, CancellationToken.None));

        Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
    }

    [Theory]
    [InlineData("12")]
    [InlineData("1234")]
    public void GeneratedPng_ItfShorterThanSixDigits_IsNotReadBack(string digits)
    {
        byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(BarcodeFormat.Itf, digits));

        Assert.Empty(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));
    }

    [Fact]
    public void GeneratedPng_LowestLinearHeight_ReadsBack()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.Code128) with { LinearHeight = BarcodeLimits.MinLinearHeight };

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(generator.GeneratePng(request)), CancellationToken.None));

        Assert.Equal(BarcodeTestSamples.Texts[BarcodeFormat.Code128], result.Text);
    }

    [Theory]
    [MemberData(nameof(ReadableFormats))]
    public void GeneratedPng_TurnedByEveryQuarterTurn_ReadsBack(BarcodeFormat format)
    {
        BarcodeImage turned = BarcodeTestImages.DecodePng(generator.GeneratePng(BarcodeTestSamples.Request(format)));
        for (int turn = 1; turn <= 3; turn++)
        {
            turned = BarcodeTestImages.RotateClockwise(turned);

            BarcodeReadResult result = Assert.Single(reader.Read(turned, CancellationToken.None));

            Assert.Equal(format, result.Format);
            Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
        }
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.DataMatrix)]
    [InlineData(BarcodeFormat.Aztec)]
    [InlineData(BarcodeFormat.Pdf417)]
    [InlineData(BarcodeFormat.Code128)]
    [InlineData(BarcodeFormat.Ean13)]
    public void GeneratedPng_AtTheSmallestWorkableModuleSize_ReadsBack(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format) with { ModuleSize = 2 };

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(generator.GeneratePng(request)), CancellationToken.None));

        Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
    }
}
