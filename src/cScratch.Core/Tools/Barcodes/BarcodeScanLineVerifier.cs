using ZXing;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Confirms a linear hit by decoding scan lines beside it, since real bars are tall and noise matches one line.</summary>
internal static class BarcodeScanLineVerifier
{
    private const int RequiredConfirmations = 2;
    private const int PaddingDivisor = 6;
    private const int MinPadding = 8;
    private const int QuietExtensionDivisor = 2;

    // Both sides at two distances, so a hit on the first or last bar line still has two lines inside the bars.
    private static readonly int[] neighbourOffsets = [-2, 2, -4, 4];

    internal static bool IsConfirmed(BarcodeGrayImage frame, Result result)
    {
        ResultPoint[] points = (result.ResultPoints ?? []).Where(point => point is not null).ToArray();
        if (points.Length == 0)
        {
            return false;
        }

        float spanX = points.Max(point => point.X) - points.Min(point => point.X);
        float spanY = points.Max(point => point.Y) - points.Min(point => point.Y);
        bool vertical = spanY > spanX;
        int hitLine = (int)Math.Round(vertical ? points.Average(point => point.X) : points.Average(point => point.Y));
        int lineCount = vertical ? frame.Width : frame.Height;
        int[] neighbours = neighbourOffsets.Select(offset => hitLine + offset).Where(line => line >= 0 && line < lineCount).ToArray();
        int required = Math.Min(RequiredConfirmations, neighbours.Length);
        (int start, int length) = Stretch(frame, points, vertical);
        int confirmed = 0;
        foreach (int line in neighbours)
        {
            confirmed += Matches(frame, vertical, line, start, length, result) ? 1 : 0;
            if (confirmed >= required)
            {
                return true;
            }
        }

        return neighbours.Length == 0;
    }

    // The stretch covers the code plus a little margin, and light is added beyond it so a neighbouring code on the line cannot spoil the decode.
    private static (int Start, int Length) Stretch(BarcodeGrayImage frame, ResultPoint[] points, bool vertical)
    {
        float low = vertical ? points.Min(point => point.Y) : points.Min(point => point.X);
        float high = vertical ? points.Max(point => point.Y) : points.Max(point => point.X);
        int lineLength = vertical ? frame.Height : frame.Width;
        int padding = Math.Max(MinPadding, (int)((high - low) / PaddingDivisor));
        int start = Math.Max(0, (int)low - padding);
        int end = Math.Min(lineLength, (int)Math.Ceiling(high) + 1 + padding);
        return (start, end - start);
    }

    private static bool Matches(BarcodeGrayImage frame, bool vertical, int line, int start, int length, Result expected)
    {
        BarcodeGrayImage segment = vertical ? frame.Column(line, start, length) : frame.Row(line, start, length);
        BarcodeGrayImage stretch = segment.PadSides(length / QuietExtensionDivisor);
        Result? found = BarcodeDecoder.DecodeScanLine(stretch, expected.BarcodeFormat);
        return found is not null && found.BarcodeFormat == expected.BarcodeFormat && found.Text == expected.Text;
    }
}
