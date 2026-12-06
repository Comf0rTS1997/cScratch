using ZXing.Common;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Paints a module grid into RGBA pixels at the chosen scale, margin and colours.</summary>
internal static class BarcodeRasterizer
{
    private const int BytesPerPixel = 4;

    internal static byte[] Render(BitMatrix matrix, BarcodeLayout layout, BarcodeColor dark, BarcodeColor light)
    {
        int stride = layout.Width * BytesPerPixel;
        byte[] pixels = new byte[stride * layout.Height];
        byte[] lightRow = CreateLightRow(layout, light);
        int gridTop = layout.OriginY;
        int gridBottom = gridTop + (layout.Rows * layout.ScaleY);
        for (int y = 0; y < layout.Height; y++)
        {
            if (y < gridTop || y >= gridBottom)
            {
                lightRow.CopyTo(pixels, y * stride);
            }
        }

        for (int row = 0; row < layout.Rows; row++)
        {
            byte[] moduleRow = CreateModuleRow(matrix, row, layout, dark, light);
            for (int repeat = 0; repeat < layout.ScaleY; repeat++)
            {
                moduleRow.CopyTo(pixels, (gridTop + (row * layout.ScaleY) + repeat) * stride);
            }
        }

        return pixels;
    }

    private static byte[] CreateLightRow(BarcodeLayout layout, BarcodeColor light)
    {
        byte[] row = new byte[layout.Width * BytesPerPixel];
        for (int x = 0; x < layout.Width; x++)
        {
            Write(row, x, light);
        }

        return row;
    }

    private static byte[] CreateModuleRow(BitMatrix matrix, int matrixRow, BarcodeLayout layout, BarcodeColor dark, BarcodeColor light)
    {
        byte[] row = CreateLightRow(layout, light);
        for (int column = 0; column < layout.Columns; column++)
        {
            if (!matrix[column, matrixRow])
            {
                continue;
            }

            int start = layout.OriginX + (column * layout.ScaleX);
            for (int x = start; x < start + layout.ScaleX; x++)
            {
                Write(row, x, dark);
            }
        }

        return row;
    }

    private static void Write(byte[] row, int pixel, BarcodeColor color)
    {
        int offset = pixel * BytesPerPixel;
        row[offset] = color.R;
        row[offset + 1] = color.G;
        row[offset + 2] = color.B;
        row[offset + 3] = color.A;
    }
}
