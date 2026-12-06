using System.Globalization;
using System.Text;
using ZXing.Common;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Writes a module grid as a compact SVG with one rectangle per horizontal run of dark modules.</summary>
internal static class BarcodeSvgWriter
{
    private const int OpaqueAlpha = byte.MaxValue;
    private const string OpacityFormat = "0.###";

    internal static string Write(BitMatrix matrix, BarcodeLayout layout, BarcodeColor dark, BarcodeColor light)
    {
        var svg = new StringBuilder();
        svg.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" version=\"1.1\" width=\"{layout.Width}\" height=\"{layout.Height}\" viewBox=\"0 0 {layout.Width} {layout.Height}\" shape-rendering=\"crispEdges\">");
        svg.Append(CultureInfo.InvariantCulture, $"<rect width=\"{layout.Width}\" height=\"{layout.Height}\"{Fill(light)}/>");
        for (int row = 0; row < layout.Rows; row++)
        {
            AppendRow(svg, matrix, row, layout, Fill(dark));
        }

        svg.Append("</svg>");
        return svg.ToString();
    }

    private static void AppendRow(StringBuilder svg, BitMatrix matrix, int row, BarcodeLayout layout, string fill)
    {
        int y = layout.OriginY + (row * layout.ScaleY);
        int column = 0;
        while (column < layout.Columns)
        {
            if (!matrix[column, row])
            {
                column++;
                continue;
            }

            int start = column;
            while (column < layout.Columns && matrix[column, row])
            {
                column++;
            }

            int x = layout.OriginX + (start * layout.ScaleX);
            int width = (column - start) * layout.ScaleX;
            svg.Append(CultureInfo.InvariantCulture, $"<rect x=\"{x}\" y=\"{y}\" width=\"{width}\" height=\"{layout.ScaleY}\"{fill}/>");
        }
    }

    private static string Fill(BarcodeColor color)
    {
        string hex = $" fill=\"#{color.R:x2}{color.G:x2}{color.B:x2}\"";
        if (color.A == OpaqueAlpha)
        {
            return hex;
        }

        double opacity = color.A / (double)OpaqueAlpha;
        return $"{hex} fill-opacity=\"{opacity.ToString(OpacityFormat, CultureInfo.InvariantCulture)}\"";
    }
}
