using System.Globalization;
using System.Xml;
using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

public sealed class BarcodeSvgTests
{
    private const string SvgNamespace = "http://www.w3.org/2000/svg";
    private const int HalfAlpha = 128;

    private static readonly BarcodeColor Red = new(200, 10, 20, byte.MaxValue);
    private static readonly BarcodeColor Yellow = new(250, 240, 10, byte.MaxValue);

    private readonly BarcodeGenerator generator = new();

    [Theory]
    [MemberData(nameof(BarcodeTestSamples.GeneratableFormats), MemberType = typeof(BarcodeTestSamples))]
    public void GenerateSvg_IsWellFormedXmlWithAViewBoxMatchingThePng(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format);
        BarcodeImage png = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        XmlDocument document = Parse(generator.GenerateSvg(request));

        Assert.Equal("svg", document.DocumentElement!.LocalName);
        Assert.Equal(SvgNamespace, document.DocumentElement.NamespaceURI);
        Assert.Equal($"0 0 {png.Width} {png.Height}", document.DocumentElement.GetAttribute("viewBox"));
        Assert.Equal(png.Width.ToString(CultureInfo.InvariantCulture), document.DocumentElement.GetAttribute("width"));
        Assert.Equal(png.Height.ToString(CultureInfo.InvariantCulture), document.DocumentElement.GetAttribute("height"));
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.DataMatrix)]
    [InlineData(BarcodeFormat.Aztec)]
    [InlineData(BarcodeFormat.Pdf417)]
    [InlineData(BarcodeFormat.Code128)]
    [InlineData(BarcodeFormat.Ean13)]
    [InlineData(BarcodeFormat.Itf)]
    public void GenerateSvg_DrawsTheSamePixelsAsThePng(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format) with { Dark = Red, Light = Yellow };
        BarcodeImage png = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        BarcodeColor[,] painted = Paint(Parse(generator.GenerateSvg(request)), png.Width, png.Height);

        for (int y = 0; y < png.Height; y++)
        {
            for (int x = 0; x < png.Width; x++)
            {
                Assert.Equal(BarcodeTestImages.GetPixel(png, x, y), painted[x, y]);
            }
        }
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.Code128)]
    public void GenerateSvg_RectCountIsOnePerDarkRunPlusTheBackground(BarcodeFormat format)
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(format);
        BarcodeImage png = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        XmlDocument document = Parse(generator.GenerateSvg(request));

        int rects = document.GetElementsByTagName("rect").Count;
        (int runs, int darkModules) = CountRunsAndDarkModules(png, request);
        Assert.Equal(runs + 1, rects);
        Assert.True(rects > 2);
        Assert.True(runs <= darkModules);
    }

    [Fact]
    public void GenerateSvg_MatrixCode_MergesNeighbouringModulesIntoRuns()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.QrCode);
        BarcodeImage png = BarcodeTestImages.DecodePng(generator.GeneratePng(request));

        int rects = Parse(generator.GenerateSvg(request)).GetElementsByTagName("rect").Count;

        (_, int darkModules) = CountRunsAndDarkModules(png, request);
        Assert.True(rects - 1 < darkModules);
    }

    [Fact]
    public void GenerateSvg_WritesTheColoursAsHex()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.QrCode) with { Dark = Red, Light = Yellow };

        string svg = generator.GenerateSvg(request);

        Assert.Contains("fill=\"#c80a14\"", svg, StringComparison.Ordinal);
        Assert.Contains("fill=\"#faf00a\"", svg, StringComparison.Ordinal);
        Assert.DoesNotContain("fill-opacity", svg, StringComparison.Ordinal);
    }

    [Fact]
    public void GenerateSvg_PartlyTransparentColour_WritesAFillOpacity()
    {
        var halfBlack = new BarcodeColor(0, 0, 0, HalfAlpha);
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.QrCode) with { Dark = halfBlack };

        string svg = generator.GenerateSvg(request);

        Assert.Contains("fill-opacity=\"0.502\"", svg, StringComparison.Ordinal);
    }

    [Fact]
    public void GenerateSvg_NullRequest_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => generator.GenerateSvg(null!));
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

    private static BarcodeColor[,] Paint(XmlDocument document, int width, int height)
    {
        var canvas = new BarcodeColor[width, height];
        foreach (XmlElement rect in document.GetElementsByTagName("rect").Cast<XmlElement>())
        {
            BarcodeColor color = ParseFill(rect.GetAttribute("fill"));
            int x = ReadInt(rect, "x");
            int y = ReadInt(rect, "y");
            int rectWidth = ReadInt(rect, "width");
            int rectHeight = ReadInt(rect, "height");
            for (int row = y; row < y + rectHeight; row++)
            {
                for (int column = x; column < x + rectWidth; column++)
                {
                    canvas[column, row] = color;
                }
            }
        }

        return canvas;
    }

    private static int ReadInt(XmlElement element, string attribute)
    {
        return element.HasAttribute(attribute) ? int.Parse(element.GetAttribute(attribute), CultureInfo.InvariantCulture) : 0;
    }

    private static BarcodeColor ParseFill(string fill)
    {
        byte red = byte.Parse(fill.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        byte green = byte.Parse(fill.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        byte blue = byte.Parse(fill.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new BarcodeColor(red, green, blue, byte.MaxValue);
    }

    private static (int Runs, int DarkModules) CountRunsAndDarkModules(BarcodeImage png, BarcodeGenerateRequest request)
    {
        int quietZone = request.Margin * request.ModuleSize;
        bool linear = request.Format == BarcodeFormat.Code128;
        int rows = linear ? 1 : (png.Height - (2 * quietZone)) / request.ModuleSize;
        int rowHeight = linear ? request.LinearHeight : request.ModuleSize;
        int columns = (png.Width - (2 * quietZone)) / request.ModuleSize;
        int runs = 0;
        int darkModules = 0;
        for (int row = 0; row < rows; row++)
        {
            bool previousDark = false;
            for (int column = 0; column < columns; column++)
            {
                bool dark = BarcodeTestImages.GetPixel(png, quietZone + (column * request.ModuleSize), quietZone + (row * rowHeight)) == request.Dark;
                runs += dark && !previousDark ? 1 : 0;
                darkModules += dark ? 1 : 0;
                previousDark = dark;
            }
        }

        return (runs, darkModules);
    }
}
