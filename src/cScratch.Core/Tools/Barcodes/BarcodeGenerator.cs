using ZXing.Common;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Renders barcodes with ZXing.Net and the in-house PNG and SVG writers; holds no state.</summary>
public sealed class BarcodeGenerator : IBarcodeGenerator
{
    private const string ReadOnlyFormatMessage = "{0} can only be read, not generated.";

    public IReadOnlyList<string> Validate(BarcodeGenerateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var problems = new List<string>();
        Prepare(request, problems);
        return problems;
    }

    public byte[] GeneratePng(BarcodeGenerateRequest request)
    {
        BarcodeRendering rendering = PrepareOrThrow(request);
        byte[] pixels = BarcodeRasterizer.Render(rendering.Matrix, rendering.Layout, request.Dark, request.Light);
        return BarcodePngEncoder.Encode(rendering.Layout.Width, rendering.Layout.Height, pixels);
    }

    public string GenerateSvg(BarcodeGenerateRequest request)
    {
        BarcodeRendering rendering = PrepareOrThrow(request);
        return BarcodeSvgWriter.Write(rendering.Matrix, rendering.Layout, request.Dark, request.Light);
    }

    private static BarcodeRendering PrepareOrThrow(BarcodeGenerateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var problems = new List<string>();
        BarcodeRendering? rendering = Prepare(request, problems);
        if (rendering is null)
        {
            throw new BarcodeException(string.Join(" ", problems));
        }

        return rendering;
    }

    private static BarcodeRendering? Prepare(BarcodeGenerateRequest request, List<string> problems)
    {
        BarcodeFormatDescriptor descriptor = BarcodeCatalog.Describe(request.Format);
        if (!descriptor.CanGenerate)
        {
            problems.Add(string.Format(ReadOnlyFormatMessage, descriptor.DisplayName));
            return null;
        }

        problems.AddRange(CheckOptions(request, descriptor));
        problems.AddRange(BarcodeTextRules.Check(request.Format, request.Text));
        if (problems.Count > 0)
        {
            return null;
        }

        return Encode(request, problems);
    }

    private static BarcodeRendering? Encode(BarcodeGenerateRequest request, List<string> problems)
    {
        try
        {
            BitMatrix matrix = BarcodeMatrixEncoder.Encode(request);
            var layout = BarcodeLayout.Create(matrix, request);
            if (layout.Width > BarcodeLimits.MaxImageSide || layout.Height > BarcodeLimits.MaxImageSide)
            {
                string remedy = request.HasImageSize ? "lower the width, height or margin" : "lower the module size or margin";
                problems.Add($"The image would be {layout.Width} x {layout.Height} pixels, over the limit of {BarcodeLimits.MaxImageSide}; {remedy}.");
                return null;
            }

            return new BarcodeRendering(matrix, layout);
        }
        catch (BarcodeException exception)
        {
            problems.Add(exception.Message);
            return null;
        }
    }

    private static List<string> CheckOptions(BarcodeGenerateRequest request, BarcodeFormatDescriptor descriptor)
    {
        var problems = new List<string>();
        AddRangeProblem(problems, "Module size", request.ModuleSize, BarcodeLimits.MinModuleSize, BarcodeLimits.MaxModuleSize);
        AddRangeProblem(problems, "Margin", request.Margin, BarcodeLimits.MinMargin, BarcodeLimits.MaxMargin);
        if (descriptor.Dimension == BarcodeDimension.Linear)
        {
            AddRangeProblem(problems, "Height", request.LinearHeight, BarcodeLimits.MinLinearHeight, BarcodeLimits.MaxLinearHeight);
        }

        AddImageSideProblem(problems, "Image width", request.ImageWidth);
        AddImageSideProblem(problems, "Image height", request.ImageHeight);

        if (request.Dark is null || request.Light is null)
        {
            problems.Add("Choose a dark and a light color.");
        }
        else if (request.Dark == request.Light)
        {
            problems.Add("The dark and light colors must differ, or the code can't be read.");
        }

        return problems;
    }

    private static void AddRangeProblem(List<string> problems, string label, int value, int minimum, int maximum)
    {
        if (value < minimum || value > maximum)
        {
            problems.Add($"{label} must be {minimum} to {maximum}.");
        }
    }

    private static void AddImageSideProblem(List<string> problems, string label, int? side)
    {
        if (side is { } value)
        {
            AddRangeProblem(problems, label, value, BarcodeLimits.MinImageSide, BarcodeLimits.MaxImageSide);
        }
    }

    private sealed record BarcodeRendering(BitMatrix Matrix, BarcodeLayout Layout);
}
