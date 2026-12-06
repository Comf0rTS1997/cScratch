using System.Buffers.Binary;
using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

public sealed class BarcodeGeneratorTests
{
    private const int ParallelRuns = 24;
    private const int LongTextLength = 400;
    private const int SmallModuleSize = 2;
    private const int UInt32Length = 4;

    private static readonly BarcodeColor Red = new(200, 10, 20, byte.MaxValue);
    private static readonly BarcodeColor Yellow = new(250, 240, 10, byte.MaxValue);
    private static readonly BarcodeColor ClearWhite = new(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MinValue);

    private readonly BarcodeGenerator generator = new();
    private readonly BarcodeReader reader = new();

    public static TheoryData<BarcodeFormat> SquareFormats()
    {
        return new TheoryData<BarcodeFormat>
        {
            BarcodeFormat.QrCode,
            BarcodeFormat.DataMatrix,
            BarcodeFormat.Aztec,
        };
    }

    public static TheoryData<BarcodeFormat> ErrorCorrectingFormats()
    {
        return new TheoryData<BarcodeFormat>
        {
            BarcodeFormat.QrCode,
            BarcodeFormat.Aztec,
            BarcodeFormat.Pdf417,
        };
    }

    [Theory]
    [MemberData(nameof(BarcodeTestSamples.GeneratableFormats), MemberType = typeof(BarcodeTestSamples))]
    public void GeneratePng_HasSignatureAndHeaderMatchingThePixels(BarcodeFormat format)
    {
        byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(format));

        BarcodeImage image = BarcodeTestImages.DecodePng(png);

        Assert.Equal(image.Width, (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(BarcodeTestImages.WidthOffset, UInt32Length)));
        Assert.Equal(image.Height, (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(BarcodeTestImages.HeightOffset, UInt32Length)));
    }

    [Theory]
    [MemberData(nameof(SquareFormats))]
    public void GeneratePng_SquareMatrixCode_IsAWholeNumberOfModulesWide(BarcodeFormat format)
    {
        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(BarcodeTestSamples.Request(format)));

        Assert.Equal(image.Width, image.Height);
        Assert.Equal(0, image.Width % BarcodeTestSamples.ModuleSize);
    }

    [Fact]
    public void GeneratePng_LinearCode_HeightIsTheBarHeightPlusTheMargins()
    {
        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(BarcodeTestSamples.Request(BarcodeFormat.Code128)));

        int margins = 2 * BarcodeTestSamples.Margin * BarcodeTestSamples.ModuleSize;
        Assert.Equal(BarcodeTestSamples.LinearHeight + margins, image.Height);
        Assert.Equal(0, image.Width % BarcodeTestSamples.ModuleSize);
    }

    [Fact]
    public void GeneratePng_ModuleSize_ScalesTheImage()
    {
        BarcodeGenerateRequest small = BarcodeTestSamples.Request(BarcodeFormat.QrCode) with { ModuleSize = SmallModuleSize, Margin = 0 };
        BarcodeGenerateRequest large = small with { ModuleSize = SmallModuleSize * 3 };

        BarcodeImage smallImage = BarcodeTestImages.DecodePng(generator.GeneratePng(small));
        BarcodeImage largeImage = BarcodeTestImages.DecodePng(generator.GeneratePng(large));

        Assert.Equal(smallImage.Width * 3, largeImage.Width);
    }

    [Fact]
    public void GeneratePng_Margin_AddsAQuietZoneOnEverySide()
    {
        BarcodeGenerateRequest none = BarcodeTestSamples.Request(BarcodeFormat.QrCode) with { Margin = 0 };
        BarcodeGenerateRequest padded = none with { Margin = BarcodeTestSamples.Margin };

        BarcodeImage noneImage = BarcodeTestImages.DecodePng(generator.GeneratePng(none));
        BarcodeImage paddedImage = BarcodeTestImages.DecodePng(generator.GeneratePng(padded));

        Assert.Equal(noneImage.Width + (2 * BarcodeTestSamples.Margin * BarcodeTestSamples.ModuleSize), paddedImage.Width);
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.Code128)]
    public void GeneratePng_UsesTheRequestedColours(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format) with { Dark = Red, Light = Yellow };

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        int quietZone = BarcodeTestSamples.Margin * BarcodeTestSamples.ModuleSize;
        Assert.Equal(Yellow, BarcodeTestImages.GetPixel(image, 0, 0));
        Assert.Equal(Red, BarcodeTestImages.GetPixel(image, quietZone, quietZone));
    }

    [Fact]
    public void GeneratePng_TransparentLightColour_KeepsItsAlpha()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.QrCode) with { Light = ClearWhite };

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        Assert.Equal(ClearWhite, BarcodeTestImages.GetPixel(image, 0, 0));
        Assert.Equal(BarcodeColor.Black, BarcodeTestImages.GetPixel(image, BarcodeTestSamples.Margin * BarcodeTestSamples.ModuleSize, BarcodeTestSamples.Margin * BarcodeTestSamples.ModuleSize));
    }

    [Theory]
    [MemberData(nameof(ErrorCorrectingFormats))]
    public void GeneratePng_HigherErrorCorrection_NeverShrinksTheCode(BarcodeFormat format)
    {
        string text = new('x', LongTextLength);
        BarcodeGenerateRequest low = BarcodeTestSamples.Request(format, text) with { ErrorCorrection = BarcodeErrorCorrection.Low };
        BarcodeGenerateRequest high = low with { ErrorCorrection = BarcodeErrorCorrection.High };

        BarcodeImage lowImage = BarcodeTestImages.DecodePng(generator.GeneratePng(low));
        BarcodeImage highImage = BarcodeTestImages.DecodePng(generator.GeneratePng(high));

        Assert.True(highImage.Width * highImage.Height >= lowImage.Width * lowImage.Height);
    }

    [Theory]
    [MemberData(nameof(ErrorCorrectingFormats))]
    public void GeneratePng_EveryErrorCorrectionLevel_ReadsBack(BarcodeFormat format)
    {
        foreach (BarcodeErrorCorrection level in Enum.GetValues<BarcodeErrorCorrection>())
        {
            BarcodeGenerateRequest request = BarcodeTestSamples.Request(format) with { ErrorCorrection = level };

            BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(generator.GeneratePng(request)), CancellationToken.None));

            Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
        }
    }

    [Fact]
    public void GeneratePng_SameRequest_GivesTheSameBytes()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.Aztec);

        Assert.Equal(generator.GeneratePng(request), generator.GeneratePng(request));
    }

    [Fact]
    public void GeneratePng_Plessey_ProducesAnImageEvenThoughItCannotBeReadBack()
    {
        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(BarcodeTestSamples.Request(BarcodeFormat.Plessey)));

        Assert.True(image.Width > 0);
        Assert.True(image.Width <= BarcodeLimits.MaxImageSide);
    }

    [Fact]
    public void GeneratePng_WrongCheckDigit_ThrowsWithTheExpectedDigit()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.Ean13, "5901234123458");

        BarcodeException exception = Assert.Throws<BarcodeException>(() => generator.GeneratePng(request));

        Assert.Contains("should be 7, not 8", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GeneratePng_ReadOnlyFormat_Throws()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.MaxiCode, "12345");

        BarcodeException exception = Assert.Throws<BarcodeException>(() => generator.GeneratePng(request));

        Assert.Contains("can only be read", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GeneratePng_TextTooLongForTheSymbol_ThrowsBarcodeException()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.QrCode, new string('a', 5000));

        Assert.Throws<BarcodeException>(() => generator.GeneratePng(request));
    }

    [Fact]
    public void GeneratePng_NullRequest_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => generator.GeneratePng(null!));
    }

    [Fact]
    public void GenerateSvg_InvalidRequest_ThrowsBarcodeException()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.Itf, "123");

        BarcodeException exception = Assert.Throws<BarcodeException>(() => generator.GenerateSvg(request));

        Assert.Contains("even number of digits", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SharedInstances_AreSafeToUseFromSeveralThreads()
    {
        Parallel.For(0, ParallelRuns, index =>
        {
            string text = $"parallel-{index}";
            byte[] png = generator.GeneratePng(BarcodeTestSamples.Request(BarcodeFormat.QrCode, text));

            BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));

            Assert.Equal(text, result.Text);
        });
    }
}
