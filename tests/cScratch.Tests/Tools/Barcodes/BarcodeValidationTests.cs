using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

public sealed class BarcodeValidationTests
{
    private const int OverflowLength = 5000;
    private const int OverMaxModuleSize = BarcodeLimits.MaxModuleSize + 1;
    private const int OverMaxMargin = BarcodeLimits.MaxMargin + 1;
    private const int UnderMinLinearHeight = BarcodeLimits.MinLinearHeight - 1;
    private const int OverMaxLinearHeight = BarcodeLimits.MaxLinearHeight + 1;
    private const int CodeThatFillsTheImageLimit = 80;

    private readonly BarcodeGenerator generator = new();

    public static TheoryData<BarcodeFormat, string> ValidTexts()
    {
        return new TheoryData<BarcodeFormat, string>
        {
            { BarcodeFormat.Ean8, "96385074" },
            { BarcodeFormat.Ean8, "9638507" },
            { BarcodeFormat.Ean13, "5901234123457" },
            { BarcodeFormat.Ean13, "590123412345" },
            { BarcodeFormat.UpcA, "036000291452" },
            { BarcodeFormat.UpcA, "03600029145" },
            { BarcodeFormat.UpcE, "04252614" },
            { BarcodeFormat.UpcE, "0425261" },
            { BarcodeFormat.UpcE, "1234565" },
            { BarcodeFormat.Itf, "1234" },
            { BarcodeFormat.Msi, "1234567" },
            { BarcodeFormat.Code39, "ABC-123 $/+%." },
            { BarcodeFormat.Code93, "ABC-123 $/+%." },
            { BarcodeFormat.Codabar, "A123B" },
            { BarcodeFormat.Codabar, "c-$:/.+9d" },
            { BarcodeFormat.Codabar, "123" },
            { BarcodeFormat.Code128, "Hello, World ~ 42!" },
            { BarcodeFormat.Plessey, "1A2B3C" },
            { BarcodeFormat.QrCode, "héllo 世界" },
            { BarcodeFormat.Aztec, "héllo 世界" },
            { BarcodeFormat.Pdf417, "héllo 世界" },
            { BarcodeFormat.DataMatrix, "héllo" },
        };
    }

    public static TheoryData<BarcodeFormat, string, string> InvalidTexts()
    {
        return new TheoryData<BarcodeFormat, string, string>
        {
            { BarcodeFormat.QrCode, string.Empty, "Enter some text" },
            { BarcodeFormat.Code128, string.Empty, "Enter some text" },
            { BarcodeFormat.Ean13, string.Empty, "Enter some text" },
            { BarcodeFormat.Ean13, "12345", "EAN-13 needs 12 or 13 digits, but the text has 5" },
            { BarcodeFormat.Ean13, "12345678901A", "EAN-13 accepts the digits 0-9 only" },
            { BarcodeFormat.Ean13, "5901234123458", "The check digit of EAN-13 should be 7, not 8" },
            { BarcodeFormat.Ean8, "123456", "EAN-8 needs 7 or 8 digits, but the text has 6" },
            { BarcodeFormat.Ean8, "96385075", "The check digit of EAN-8 should be 4, not 5" },
            { BarcodeFormat.UpcA, "0360002914", "UPC-A needs 11 or 12 digits, but the text has 10" },
            { BarcodeFormat.UpcA, "036000291453", "The check digit of UPC-A should be 2, not 3" },
            { BarcodeFormat.UpcE, "042526", "UPC-E needs 7 or 8 digits, but the text has 6" },
            { BarcodeFormat.UpcE, "2234567", "UPC-E must start with the number system digit 0 or 1, not 2" },
            { BarcodeFormat.UpcE, "04252615", "The check digit of UPC-E should be 4, not 5" },
            { BarcodeFormat.UpcE, "12345657", "The check digit of UPC-E should be 6, not 7" },
            { BarcodeFormat.Itf, "123", "ITF needs an even number of digits, but the text has 3" },
            { BarcodeFormat.Itf, "12AB", "ITF accepts the digits 0-9 only" },
            { BarcodeFormat.Msi, "12-34", "MSI accepts the digits 0-9 only" },
            { BarcodeFormat.Code39, "abc", "Code 39 has no lowercase letters; use uppercase" },
            { BarcodeFormat.Code39, "A*B", "Code 39 can't encode '*'" },
            { BarcodeFormat.Code93, "hello", "Code 93 has no lowercase letters; use uppercase" },
            { BarcodeFormat.Code93, "A_B", "Code 93 can't encode '_'" },
            { BarcodeFormat.Codabar, "A123", "start and stop letters (A-D) must come as a pair" },
            { BarcodeFormat.Codabar, "A123E", "start and stop letters (A-D) must come as a pair" },
            { BarcodeFormat.Codabar, "AB", "needs at least one character between the start and stop letters" },
            { BarcodeFormat.Codabar, "12X4", "Codabar can't encode 'X'" },
            { BarcodeFormat.Code128, "héllo", "Code 128 can't encode 'é'" },
            { BarcodeFormat.Code128, "tab\there", "Code 128 can't encode U+0009" },
            { BarcodeFormat.Plessey, "xyz", "Plessey has no lowercase letters; use uppercase" },
            { BarcodeFormat.Plessey, "12G4", "Plessey can't encode 'G'" },
            { BarcodeFormat.DataMatrix, "世界", "Data Matrix can't encode '世'" },
        };
    }

    public static TheoryData<BarcodeFormat> FormatsThatCannotBeGenerated()
    {
        return new TheoryData<BarcodeFormat>
        {
            BarcodeFormat.MaxiCode,
            BarcodeFormat.Rss14,
            BarcodeFormat.RssExpanded,
        };
    }

    public static TheoryData<BarcodeFormat> TwoDimensionalFormats()
    {
        return new TheoryData<BarcodeFormat>
        {
            BarcodeFormat.QrCode,
            BarcodeFormat.DataMatrix,
            BarcodeFormat.Aztec,
            BarcodeFormat.Pdf417,
        };
    }

    [Theory]
    [MemberData(nameof(ValidTexts))]
    public void Validate_ValidText_ReportsNothing(BarcodeFormat format, string text)
    {
        IReadOnlyList<string> problems = generator.Validate(BarcodeTestSamples.Request(format, text));

        Assert.Empty(problems);
    }

    [Theory]
    [MemberData(nameof(InvalidTexts))]
    public void Validate_InvalidText_NamesTheProblem(BarcodeFormat format, string text, string expectedFragment)
    {
        IReadOnlyList<string> problems = generator.Validate(BarcodeTestSamples.Request(format, text));

        Assert.Contains(problems, problem => problem.Contains(expectedFragment, StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(FormatsThatCannotBeGenerated))]
    public void Validate_ReadOnlyFormat_SaysItCanOnlyBeRead(BarcodeFormat format)
    {
        IReadOnlyList<string> problems = generator.Validate(BarcodeTestSamples.Request(format, "12345"));

        string problem = Assert.Single(problems);
        Assert.Contains("can only be read, not generated", problem, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(TwoDimensionalFormats))]
    public void Validate_TextBeyondTheCapacity_ReportsTheOverflow(BarcodeFormat format)
    {
        IReadOnlyList<string> problems = generator.Validate(BarcodeTestSamples.Request(format, new string('a', OverflowLength)));

        string problem = Assert.Single(problems);
        Assert.Contains(new BarcodeCatalog().Get(format).DisplayName, problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(OverMaxModuleSize)]
    public void Validate_ModuleSizeOutOfRange_IsReported(int moduleSize)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.QrCode) with { ModuleSize = moduleSize };

        IReadOnlyList<string> problems = generator.Validate(request);

        Assert.Contains(problems, problem => problem.StartsWith($"Module size must be {BarcodeLimits.MinModuleSize} to {BarcodeLimits.MaxModuleSize}", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(OverMaxMargin)]
    public void Validate_MarginOutOfRange_IsReported(int margin)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.QrCode) with { Margin = margin };

        IReadOnlyList<string> problems = generator.Validate(request);

        Assert.Contains(problems, problem => problem.StartsWith($"Margin must be {BarcodeLimits.MinMargin} to {BarcodeLimits.MaxMargin}", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(UnderMinLinearHeight)]
    [InlineData(OverMaxLinearHeight)]
    public void Validate_LinearHeightOutOfRange_IsReported(int height)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.Code128) with { LinearHeight = height };

        IReadOnlyList<string> problems = generator.Validate(request);

        Assert.Contains(problems, problem => problem.StartsWith($"Height must be {BarcodeLimits.MinLinearHeight} to {BarcodeLimits.MaxLinearHeight}", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_LinearHeightIsIgnoredForMatrixCodes()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.QrCode) with { LinearHeight = 0 };

        Assert.Empty(generator.Validate(request));
    }

    [Fact]
    public void Validate_SameDarkAndLightColour_IsReported()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.QrCode) with { Light = BarcodeColor.Black };

        IReadOnlyList<string> problems = generator.Validate(request);

        Assert.Contains(problems, problem => problem.Contains("must differ", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_ImageBeyondTheSideLimit_IsReported()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.Code128, new string('A', CodeThatFillsTheImageLimit)) with { ModuleSize = BarcodeLimits.MaxModuleSize };

        IReadOnlyList<string> problems = generator.Validate(request);

        string problem = Assert.Single(problems);
        Assert.Contains($"over the limit of {BarcodeLimits.MaxImageSide}", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_SeveralProblems_AreAllReported()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.Ean13, "12345") with { ModuleSize = 0, Margin = -1 };

        IReadOnlyList<string> problems = generator.Validate(request);

        Assert.Equal(3, problems.Count);
    }

    [Fact]
    public void Validate_NullRequest_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => generator.Validate(null!));
    }
}
