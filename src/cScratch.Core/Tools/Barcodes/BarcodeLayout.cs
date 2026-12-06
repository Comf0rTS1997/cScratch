using ZXing.Common;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Where a module grid lands in the output image: the scale per module and the canvas around it.</summary>
internal readonly record struct BarcodeLayout(int Columns, int Rows, int ScaleX, int ScaleY, int Width, int Height)
{
    internal int OriginX => (Width - (Columns * ScaleX)) / 2;

    internal int OriginY => (Height - (Rows * ScaleY)) / 2;

    internal static BarcodeLayout Create(BitMatrix matrix, BarcodeGenerateRequest request)
    {
        return request.HasImageSize ? BarcodeFittedLayout.Create(matrix, request) : CreateNatural(matrix, request);
    }

    private static BarcodeLayout CreateNatural(BitMatrix matrix, BarcodeGenerateRequest request)
    {
        int scaleY = request.IsLinear ? Math.Max(1, request.LinearHeight / matrix.Height) : request.ModuleSize;
        int marginPixels = request.Margin * request.ModuleSize;
        int width = (matrix.Width * request.ModuleSize) + (2 * marginPixels);
        int height = (matrix.Height * scaleY) + (2 * marginPixels);
        return new BarcodeLayout(matrix.Width, matrix.Height, request.ModuleSize, scaleY, width, height);
    }
}
