using ZXing.Common;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Cleans the one-row grid a ZXing linear writer returns: no built-in quiet zone, one pixel per module.</summary>
internal static class BarcodeLinearNormalizer
{
    private const int Row = 0;
    private const int PlesseyPulseUnit = 5;
    private const int DefaultPulseUnit = 1;

    internal static BitMatrix Normalize(BarcodeFormat format, BitMatrix matrix)
    {
        int unit = format == BarcodeFormat.Plessey ? PlesseyPulseUnit : DefaultPulseUnit;
        List<(bool Dark, int Length)> runs = ReadRuns(matrix);
        TrimLightEnds(runs);
        int width = runs.Sum(run => ScaledLength(run.Length, unit));
        var normalized = new BitMatrix(width, matrix.Height);
        int x = 0;
        foreach ((bool dark, int length) in runs)
        {
            int scaled = ScaledLength(length, unit);
            for (int offset = 0; offset < scaled; offset++)
            {
                normalized[x + offset, Row] = dark;
            }

            x += scaled;
        }

        return normalized;
    }

    private static int ScaledLength(int length, int unit)
    {
        return Math.Max(1, (int)Math.Round(length / (double)unit, MidpointRounding.AwayFromZero));
    }

    private static List<(bool Dark, int Length)> ReadRuns(BitMatrix matrix)
    {
        var runs = new List<(bool Dark, int Length)>();
        int start = 0;
        for (int x = 1; x <= matrix.Width; x++)
        {
            if (x < matrix.Width && matrix[x, Row] == matrix[start, Row])
            {
                continue;
            }

            runs.Add((matrix[start, Row], x - start));
            start = x;
        }

        return runs;
    }

    private static void TrimLightEnds(List<(bool Dark, int Length)> runs)
    {
        if (runs.Count > 0 && !runs[0].Dark)
        {
            runs.RemoveAt(0);
        }

        if (runs.Count > 0 && !runs[^1].Dark)
        {
            runs.RemoveAt(runs.Count - 1);
        }
    }
}
