using ZXing.Common;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Lays a module grid out on a canvas of a chosen size at the largest whole-pixel module size that fits.</summary>
internal static class BarcodeFittedLayout
{
    internal static BarcodeLayout Create(BitMatrix matrix, BarcodeGenerateRequest request)
    {
        return request.IsLinear ? CreateLinear(matrix, request) : CreateMatrix(matrix, request);
    }

    private static BarcodeLayout CreateMatrix(BitMatrix matrix, BarcodeGenerateRequest request)
    {
        int unitsX = matrix.Width + (2 * request.Margin);
        int unitsY = matrix.Height + (2 * request.Margin);
        int scale = Math.Min(request.ImageWidth / unitsX ?? int.MaxValue, request.ImageHeight / unitsY ?? int.MaxValue);
        if (scale < 1)
        {
            throw new BarcodeException($"The code needs an image at least {unitsX} x {unitsY} pixels, margin included.");
        }

        (int width, int height) = (request.ImageWidth, request.ImageHeight) switch
        {
            ({ } fixedWidth, { } fixedHeight) => (fixedWidth, fixedHeight),
            ({ } fixedWidth, null) => (fixedWidth, Proportional(fixedWidth, unitsX, unitsY)),
            (null, { } fixedHeight) => (Proportional(fixedHeight, unitsY, unitsX), fixedHeight),
            _ => throw new InvalidOperationException("A fitted layout needs an image width or height."),
        };

        return new BarcodeLayout(matrix.Width, matrix.Height, scale, scale, width, height);
    }

    private static BarcodeLayout CreateLinear(BitMatrix matrix, BarcodeGenerateRequest request)
    {
        int unitsX = matrix.Width + (2 * request.Margin);
        int scaleX = request.ImageWidth / unitsX ?? request.ModuleSize;
        if (scaleX < 1)
        {
            throw new BarcodeException($"The code needs an image at least {unitsX} pixels wide, margin included.");
        }

        int marginPixels = request.Margin * scaleX;
        int barHeight = request.ImageHeight - (2 * marginPixels) ?? request.LinearHeight;
        if (barHeight < BarcodeLimits.MinLinearHeight)
        {
            int minimumHeight = (2 * marginPixels) + BarcodeLimits.MinLinearHeight;
            throw new BarcodeException($"The bars need an image at least {minimumHeight} pixels tall, margin included.");
        }

        int scaleY = Math.Max(1, barHeight / matrix.Height);
        int width = request.ImageWidth ?? (unitsX * scaleX);
        int height = request.ImageHeight ?? ((matrix.Height * scaleY) + (2 * marginPixels));
        return new BarcodeLayout(matrix.Width, matrix.Height, scaleX, scaleY, width, height);
    }

    private static int Proportional(int side, int sideUnits, int otherUnits)
    {
        return ((side * otherUnits) + (sideUnits / 2)) / sideUnits;
    }
}
