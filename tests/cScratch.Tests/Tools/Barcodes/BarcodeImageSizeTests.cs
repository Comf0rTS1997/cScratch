using System.Globalization;
using System.Xml;
using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

public sealed class BarcodeImageSizeTests
{
    private const int SmallMargin = 2;
    private const int MatrixWidth = 400;
    private const int MatrixHeight = 300;
    private const int LinearWidth = 500;
    private const int LinearImageHeight = 150;
    private const int TooSmallSide = BarcodeLimits.MinImageSide;
    private const int RoundTripSide = 1000;
    private const int RoundTripLinearHeight = 200;
    private const string SvgNamespace = "http://www.w3.org/2000/svg";

    private readonly BarcodeGenerator generator = new();
    private readonly BarcodeReader reader = new();

    public static TheoryData<BarcodeFormat> MatrixFormats()
    {
        return new TheoryData<BarcodeFormat>
        {
            BarcodeFormat.QrCode,
            BarcodeFormat.DataMatrix,
            BarcodeFormat.Aztec,
            BarcodeFormat.Pdf417,
        };
    }

    public static TheoryData<BarcodeFormat> LinearFormats()
    {
        return new TheoryData<BarcodeFormat>
        {
            BarcodeFormat.Code128,
            BarcodeFormat.Ean13,
            BarcodeFormat.Itf,
        };
    }

    public static TheoryData<BarcodeFormat> RoundTripFormats()
    {
        return new TheoryData<BarcodeFormat>
        {
            BarcodeFormat.QrCode,
            BarcodeFormat.DataMatrix,
            BarcodeFormat.Aztec,
            BarcodeFormat.Pdf417,
            BarcodeFormat.Code128,
            BarcodeFormat.Ean13,
            BarcodeFormat.Itf,
        };
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.Pdf417)]
    [InlineData(BarcodeFormat.Code128)]
    [InlineData(BarcodeFormat.Ean13)]
    public void GeneratePng_AutoSize_DrawsFromModuleSizeMarginAndBarHeight(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format);
        bool linear = IsLinear(format);
        (int columns, int rows) = ReadGrid(format);

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        int margin = BarcodeTestSamples.Margin * BarcodeTestSamples.ModuleSize;
        int scaleY = linear ? BarcodeTestSamples.LinearHeight : BarcodeTestSamples.ModuleSize;
        Assert.Equal((columns * BarcodeTestSamples.ModuleSize) + (2 * margin), image.Width);
        Assert.Equal((rows * scaleY) + (2 * margin), image.Height);
        AssertDrawnAs(request, image, BarcodeTestSamples.ModuleSize, scaleY);
    }

    [Theory]
    [MemberData(nameof(MatrixFormats))]
    public void GeneratePng_WidthAndHeightSet_ProducesThatExactSizeAtTheLargestCrispScale(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = SizedRequest(format) with { ImageWidth = MatrixWidth, ImageHeight = MatrixHeight };
        (int columns, int rows) = ReadGrid(format);
        int unitsX = columns + (2 * SmallMargin);
        int unitsY = rows + (2 * SmallMargin);
        int scale = Math.Min(MatrixWidth / unitsX, MatrixHeight / unitsY);

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        Assert.True(scale >= 1);
        Assert.True(((scale + 1) * unitsX > MatrixWidth) || ((scale + 1) * unitsY > MatrixHeight));
        Assert.Equal(MatrixWidth, image.Width);
        Assert.Equal(MatrixHeight, image.Height);
        AssertDrawnAs(request, image, scale, scale);
    }

    [Theory]
    [MemberData(nameof(MatrixFormats))]
    public void GeneratePng_OnlyWidthSet_HeightFollowsTheCodesAspect(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = SizedRequest(format) with { ImageWidth = MatrixWidth };
        (int columns, int rows) = ReadGrid(format);
        int unitsX = columns + (2 * SmallMargin);
        int unitsY = rows + (2 * SmallMargin);
        int expectedHeight = (int)Math.Round(MatrixWidth * (double)unitsY / unitsX, MidpointRounding.AwayFromZero);

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        Assert.Equal(MatrixWidth, image.Width);
        Assert.Equal(expectedHeight, image.Height);
        AssertDrawnAs(request, image, MatrixWidth / unitsX, MatrixWidth / unitsX);
    }

    [Theory]
    [MemberData(nameof(MatrixFormats))]
    public void GeneratePng_OnlyHeightSet_WidthFollowsTheCodesAspect(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = SizedRequest(format) with { ImageHeight = MatrixHeight };
        (int columns, int rows) = ReadGrid(format);
        int unitsX = columns + (2 * SmallMargin);
        int unitsY = rows + (2 * SmallMargin);
        int expectedWidth = (int)Math.Round(MatrixHeight * (double)unitsX / unitsY, MidpointRounding.AwayFromZero);

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        Assert.Equal(expectedWidth, image.Width);
        Assert.Equal(MatrixHeight, image.Height);
        AssertDrawnAs(request, image, MatrixHeight / unitsY, MatrixHeight / unitsY);
    }

    [Fact]
    public void GeneratePng_OnlyWidthSetForSquareCode_GivesASquareImage()
    {
        BarcodeGenerateRequest request = SizedRequest(BarcodeFormat.QrCode) with { ImageWidth = MatrixWidth };

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        Assert.Equal(MatrixWidth, image.Width);
        Assert.Equal(MatrixWidth, image.Height);
    }

    [Theory]
    [MemberData(nameof(LinearFormats))]
    public void GeneratePng_LinearWidthAndHeightSet_ProducesThatExactSizeWithTheHeightAsBarHeight(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = SizedRequest(format) with { ImageWidth = LinearWidth, ImageHeight = LinearImageHeight };
        (int columns, _) = ReadGrid(format);
        int scaleX = LinearWidth / (columns + (2 * SmallMargin));

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        int barHeight = LinearImageHeight - (2 * SmallMargin * scaleX);
        Assert.Equal(LinearWidth, image.Width);
        Assert.Equal(LinearImageHeight, image.Height);
        AssertDrawnAs(request, image, scaleX, barHeight);
    }

    [Theory]
    [MemberData(nameof(LinearFormats))]
    public void GeneratePng_LinearOnlyWidthSet_KeepsTheBarHeightOption(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = SizedRequest(format) with { ImageWidth = LinearWidth };
        (int columns, _) = ReadGrid(format);
        int scaleX = LinearWidth / (columns + (2 * SmallMargin));

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        Assert.Equal(LinearWidth, image.Width);
        Assert.Equal(BarcodeTestSamples.LinearHeight + (2 * SmallMargin * scaleX), image.Height);
        AssertDrawnAs(request, image, scaleX, BarcodeTestSamples.LinearHeight);
    }

    [Theory]
    [MemberData(nameof(LinearFormats))]
    public void GeneratePng_LinearOnlyHeightSet_KeepsTheModuleSizeOption(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = SizedRequest(format) with { ImageHeight = LinearImageHeight };
        (int columns, _) = ReadGrid(format);

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        int barHeight = LinearImageHeight - (2 * SmallMargin * BarcodeTestSamples.ModuleSize);
        Assert.Equal((columns + (2 * SmallMargin)) * BarcodeTestSamples.ModuleSize, image.Width);
        Assert.Equal(LinearImageHeight, image.Height);
        AssertDrawnAs(request, image, BarcodeTestSamples.ModuleSize, barHeight);
    }

    [Fact]
    public void GeneratePng_SizeSet_IgnoresTheModuleSizeOption()
    {
        BarcodeGenerateRequest small = SizedRequest(BarcodeFormat.QrCode) with { ImageWidth = MatrixWidth, ImageHeight = MatrixHeight };
        BarcodeGenerateRequest large = small with { ModuleSize = BarcodeLimits.MaxModuleSize };

        Assert.Equal(generator.GeneratePng(small), generator.GeneratePng(large));
    }

    [Fact]
    public void GeneratePng_CodeFillsTheImageExactly_DrawsAtOnePixelPerModule()
    {
        (int columns, int rows) = ReadGrid(BarcodeFormat.QrCode);
        int side = columns + (2 * SmallMargin);
        BarcodeGenerateRequest request = SizedRequest(BarcodeFormat.QrCode) with { ImageWidth = side, ImageHeight = side };

        BarcodeImage image = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        Assert.Equal(columns, rows);
        Assert.Equal(side, image.Width);
        Assert.Equal(side, image.Height);
        AssertDrawnAs(request, image, 1, 1);
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.Code128)]
    public void SizeDecidesModuleSize_FollowsWhichSidesAreSet(BarcodeFormat format)
    {
        BarcodeGenerateRequest auto = SizedRequest(format);
        bool linear = IsLinear(format);

        Assert.False(auto.SizeDecidesModuleSize);
        Assert.False(auto.SizeDecidesLinearHeight);
        Assert.True((auto with { ImageWidth = MatrixWidth }).SizeDecidesModuleSize);
        Assert.Equal(!linear, (auto with { ImageHeight = MatrixHeight }).SizeDecidesModuleSize);
        Assert.Equal(linear, (auto with { ImageHeight = MatrixHeight }).SizeDecidesLinearHeight);
    }

    [Fact]
    public void Validate_MatrixCodeTooSmallForOnePixelPerModule_ReportsTheMinimumSize()
    {
        (int columns, int rows) = ReadGrid(BarcodeFormat.QrCode);
        BarcodeGenerateRequest request = SizedRequest(BarcodeFormat.QrCode) with { ImageWidth = TooSmallSide, ImageHeight = TooSmallSide };

        IReadOnlyList<string> problems = generator.Validate(request);

        string problem = Assert.Single(problems);
        Assert.Contains($"{columns + (2 * SmallMargin)} x {rows + (2 * SmallMargin)} pixels", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_OnlyOneSideTooSmall_ReportsTheMinimumSize()
    {
        BarcodeGenerateRequest request = SizedRequest(BarcodeFormat.QrCode) with { ImageWidth = MatrixWidth, ImageHeight = TooSmallSide };

        IReadOnlyList<string> problems = generator.Validate(request);

        Assert.Contains("needs an image at least", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_LinearCodeTooNarrow_ReportsTheMinimumWidth()
    {
        (int columns, _) = ReadGrid(BarcodeFormat.Ean13);
        BarcodeGenerateRequest request = SizedRequest(BarcodeFormat.Ean13) with { ImageWidth = TooSmallSide };

        IReadOnlyList<string> problems = generator.Validate(request);

        string problem = Assert.Single(problems);
        Assert.Contains($"at least {columns + (2 * SmallMargin)} pixels wide", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_LinearCodeTooShortForTheMarginsAndMinimumBars_ReportsTheMinimumHeight()
    {
        (int columns, _) = ReadGrid(BarcodeFormat.Ean13);
        int scaleX = LinearWidth / (columns + (2 * SmallMargin));
        BarcodeGenerateRequest request = SizedRequest(BarcodeFormat.Ean13) with { ImageWidth = LinearWidth, ImageHeight = TooSmallSide };

        IReadOnlyList<string> problems = generator.Validate(request);

        int minimumHeight = (2 * SmallMargin * scaleX) + BarcodeLimits.MinLinearHeight;
        Assert.True(TooSmallSide < minimumHeight);
        string problem = Assert.Single(problems);
        Assert.Contains($"at least {minimumHeight} pixels tall", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void GeneratePng_ImageTooSmall_ThrowsABarcodeException()
    {
        BarcodeGenerateRequest request = SizedRequest(BarcodeFormat.QrCode) with { ImageWidth = TooSmallSide, ImageHeight = TooSmallSide };

        Assert.Throws<BarcodeException>(() => generator.GeneratePng(request));
        Assert.Throws<BarcodeException>(() => generator.GenerateSvg(request));
    }

    [Theory]
    [InlineData(BarcodeLimits.MinImageSide - 1)]
    [InlineData(BarcodeLimits.MaxImageSide + 1)]
    public void Validate_WidthOrHeightOutOfRange_IsReported(int side)
    {
        BarcodeGenerateRequest request = SizedRequest(BarcodeFormat.QrCode) with { ImageWidth = side, ImageHeight = side };

        IReadOnlyList<string> problems = generator.Validate(request);

        string range = $"must be {BarcodeLimits.MinImageSide} to {BarcodeLimits.MaxImageSide}";
        Assert.Contains(problems, problem => problem.StartsWith("Image width " + range, StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.StartsWith("Image height " + range, StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_SizeSetWithinTheLimits_HasNoProblems()
    {
        BarcodeGenerateRequest request = SizedRequest(BarcodeFormat.QrCode) with { ImageWidth = BarcodeLimits.MaxImageSide, ImageHeight = BarcodeLimits.MaxImageSide };

        Assert.Empty(generator.Validate(request));
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.Code128)]
    public void GenerateSvg_SizeSet_UsesThatSizeForTheAttributesAndTheViewBox(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = SizedRequest(format) with { ImageWidth = LinearWidth, ImageHeight = LinearImageHeight * 2 };

        XmlElement root = Parse(generator.GenerateSvg(request)).DocumentElement!;

        Assert.Equal(SvgNamespace, root.NamespaceURI);
        Assert.Equal(LinearWidth.ToString(CultureInfo.InvariantCulture), root.GetAttribute("width"));
        Assert.Equal((LinearImageHeight * 2).ToString(CultureInfo.InvariantCulture), root.GetAttribute("height"));
        Assert.Equal($"0 0 {LinearWidth} {LinearImageHeight * 2}", root.GetAttribute("viewBox"));
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode, MatrixWidth, MatrixHeight)]
    [InlineData(BarcodeFormat.Pdf417, MatrixWidth, MatrixHeight)]
    [InlineData(BarcodeFormat.Ean13, LinearWidth, LinearImageHeight)]
    public void GenerateSvg_SizeSet_DrawsTheSameCodeAreaAsThePng(BarcodeFormat format, int width, int height)
    {
        BarcodeGenerateRequest request = SizedRequest(format) with { ImageWidth = width, ImageHeight = height };
        BarcodeImage png = BarcodeTestImages.DecodePng(generator.GeneratePng(request));
        XmlDocument svg = Parse(generator.GenerateSvg(request));

        Assert.Equal(FindDarkPixelBounds(png), FindDarkRectBounds(svg));
    }

    [Fact]
    public void GenerateSvg_SizeSet_KeepsEveryRectangleInsideTheImage()
    {
        BarcodeGenerateRequest request = SizedRequest(BarcodeFormat.QrCode) with { ImageWidth = MatrixWidth, ImageHeight = MatrixHeight };

        XmlDocument svg = Parse(generator.GenerateSvg(request));

        foreach (XmlElement rect in svg.GetElementsByTagName("rect").Cast<XmlElement>())
        {
            Assert.InRange(ReadInt(rect, "x") + ReadInt(rect, "width"), 0, MatrixWidth);
            Assert.InRange(ReadInt(rect, "y") + ReadInt(rect, "height"), 0, MatrixHeight);
        }
    }

    [Theory]
    [MemberData(nameof(RoundTripFormats))]
    public void GeneratedPng_SizeSet_ReadsBackToTheSameText(BarcodeFormat format)
    {
        int height = IsLinear(format) ? RoundTripLinearHeight : RoundTripSide;
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format) with { ImageWidth = RoundTripSide, ImageHeight = height };

        byte[] png = generator.GeneratePng(request);

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));
        Assert.Equal(format, result.Format);
        Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.Code128)]
    public void GeneratedPng_OnlyWidthSet_ReadsBackToTheSameText(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format) with { ImageWidth = RoundTripSide };

        byte[] png = generator.GeneratePng(request);

        BarcodeReadResult result = Assert.Single(reader.Read(BarcodeTestImages.DecodePng(png), CancellationToken.None));
        Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
    }

    private static BarcodeGenerateRequest SizedRequest(BarcodeFormat format)
    {
        return BarcodeTestSamples.Request(format) with { Margin = SmallMargin };
    }

    private static bool IsLinear(BarcodeFormat format)
    {
        return new BarcodeCatalog().Get(format).Dimension == BarcodeDimension.Linear;
    }

    private (int Columns, int Rows) ReadGrid(BarcodeFormat format)
    {
        BarcodeImage grid = RenderGrid(format);
        return (grid.Width, IsLinear(format) ? 1 : grid.Height);
    }

    private BarcodeImage RenderGrid(BarcodeFormat format)
    {
        BarcodeGenerateRequest unit = BarcodeTestSamples.Request(format) with { ModuleSize = 1, Margin = 0, LinearHeight = BarcodeLimits.MinLinearHeight };
        return BarcodeTestImages.DecodePng(generator.GeneratePng(unit));
    }

    private void AssertDrawnAs(BarcodeGenerateRequest request, BarcodeImage image, int scaleX, int scaleY)
    {
        bool linear = IsLinear(request.Format);
        BarcodeImage grid = RenderGrid(request.Format);
        int columns = grid.Width;
        int rows = linear ? 1 : grid.Height;
        int originX = (image.Width - (columns * scaleX)) / 2;
        int originY = (image.Height - (rows * scaleY)) / 2;
        Assert.True(originX >= request.Margin * scaleX);
        Assert.True(originY >= request.Margin * (linear ? scaleX : scaleY));
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                int column = x - originX;
                int row = y - originY;
                bool inside = column >= 0 && row >= 0 && column < columns * scaleX && row < rows * scaleY;
                BarcodeColor expected = inside ? BarcodeTestImages.GetPixel(grid, column / scaleX, linear ? 0 : row / scaleY) : request.Light;
                if (expected != BarcodeTestImages.GetPixel(image, x, y))
                {
                    Assert.Fail($"Pixel {x},{y} is not drawn as module {column / scaleX},{row / scaleY} at {scaleX} x {scaleY} pixels per module.");
                }
            }
        }
    }

    private static (int Left, int Top, int Right, int Bottom) FindDarkPixelBounds(BarcodeImage image)
    {
        int left = image.Width;
        int top = image.Height;
        int right = 0;
        int bottom = 0;
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (BarcodeTestImages.GetPixel(image, x, y) != BarcodeColor.Black)
                {
                    continue;
                }

                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x + 1);
                bottom = Math.Max(bottom, y + 1);
            }
        }

        return (left, top, right, bottom);
    }

    private static (int Left, int Top, int Right, int Bottom) FindDarkRectBounds(XmlDocument svg)
    {
        XmlElement[] darkRects = [.. svg.GetElementsByTagName("rect").Cast<XmlElement>().Skip(1)];
        return (
            darkRects.Min(rect => ReadInt(rect, "x")),
            darkRects.Min(rect => ReadInt(rect, "y")),
            darkRects.Max(rect => ReadInt(rect, "x") + ReadInt(rect, "width")),
            darkRects.Max(rect => ReadInt(rect, "y") + ReadInt(rect, "height")));
    }

    private static int ReadInt(XmlElement element, string attribute)
    {
        return element.HasAttribute(attribute) ? int.Parse(element.GetAttribute(attribute), CultureInfo.InvariantCulture) : 0;
    }

    private static XmlDocument Parse(string svg)
    {
        var document = new XmlDocument();
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit };
        using var stringReader = new StringReader(svg);
        using var xmlReader = XmlReader.Create(stringReader, settings);
        document.Load(xmlReader);
        return document;
    }
}
