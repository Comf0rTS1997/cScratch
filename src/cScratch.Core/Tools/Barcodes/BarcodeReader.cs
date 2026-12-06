using ZXing;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Finds barcodes with ZXing.Net: a tight crop around the content, then downscaled and full-size passes.</summary>
public sealed class BarcodeReader : IBarcodeReader
{
    private const int BytesPerPixel = 4;
    private const int MaxFirstPassSide = 2048;
    private const int CropAreaPercentLimit = 80;
    private const int Percent = 100;
    private const string MismatchMessage = "The image data does not match its width and height.";

    // Only PDF417 needs the quarter turn; the other decoders already cope with 180 and 270 degrees.
    private const int OrientationsPerPass = 2;

    public IReadOnlyList<BarcodeReadResult> Read(BarcodeImage image, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);
        CheckPixels(image);
        cancellationToken.ThrowIfCancellationRequested();

        BarcodeGrayImage gray = BarcodeGrayImage.FromBgra(image);
        BarcodeReadPass? content = BarcodeContentCrop.Find(gray);
        if (content is null)
        {
            return [];
        }

        foreach (BarcodeReadPass pass in CreatePasses(gray, content))
        {
            List<BarcodeReadResult> results = ReadOrientations(pass, cancellationToken);
            if (results.Count > 0)
            {
                return results;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        Result? maxiCode = BarcodeDecoder.DecodeMaxiCode(content.Image);
        cancellationToken.ThrowIfCancellationRequested();
        return maxiCode is null ? [] : Accept(content, content.Image, [maxiCode], 0);
    }

    private static void CheckPixels(BarcodeImage image)
    {
        long expected = (long)image.Width * image.Height * BytesPerPixel;
        if (image.Width <= 0 || image.Height <= 0 || image.Bgra32Pixels is null || image.Bgra32Pixels.Length != expected)
        {
            throw new BarcodeException(MismatchMessage);
        }
    }

    private static IEnumerable<BarcodeReadPass> CreatePasses(BarcodeGrayImage gray, BarcodeReadPass content)
    {
        long fullArea = (long)gray.Width * gray.Height;
        long contentArea = (long)content.Image.Width * content.Image.Height;
        if (contentArea * Percent < fullArea * CropAreaPercentLimit)
        {
            foreach (BarcodeReadPass pass in WithDownscale(content))
            {
                yield return pass;
            }
        }

        foreach (BarcodeReadPass pass in WithDownscale(new BarcodeReadPass(gray, 1, 0, 0)))
        {
            yield return pass;
        }
    }

    private static IEnumerable<BarcodeReadPass> WithDownscale(BarcodeReadPass source)
    {
        int factor = (Math.Max(source.Image.Width, source.Image.Height) + MaxFirstPassSide - 1) / MaxFirstPassSide;
        if (factor > 1)
        {
            yield return source with { Image = source.Image.Downscale(factor), Scale = source.Scale * factor };
        }

        yield return source;
    }

    private static List<BarcodeReadResult> ReadOrientations(BarcodeReadPass pass, CancellationToken cancellationToken)
    {
        BarcodeGrayImage frame = pass.Image;
        for (int turns = 0; turns < OrientationsPerPass; turns++)
        {
            List<BarcodeReadResult> results = DecodeFrame(pass, frame, turns, cancellationToken);
            if (results.Count > 0)
            {
                return results;
            }

            frame = frame.RotateCounterClockwise();
        }

        return [];
    }

    private static List<BarcodeReadResult> DecodeFrame(BarcodeReadPass pass, BarcodeGrayImage frame, int turns, CancellationToken cancellationToken)
    {
        List<BarcodeReadResult> upright = DecodeAndAccept(pass, frame, turns, cancellationToken);
        return upright.Count > 0 ? upright : DecodeAndAccept(pass, frame.Invert(), turns, cancellationToken);
    }

    private static List<BarcodeReadResult> DecodeAndAccept(BarcodeReadPass pass, BarcodeGrayImage frame, int turns, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Result[] raw = BarcodeDecoder.DecodeMultiple(frame);
        cancellationToken.ThrowIfCancellationRequested();
        return Accept(pass, frame, raw, turns);
    }

    private static List<BarcodeReadResult> Accept(BarcodeReadPass pass, BarcodeGrayImage frame, Result[] raw, int quarterTurns)
    {
        var accepted = new List<BarcodeReadResult>();
        var seen = new HashSet<(BarcodeFormat, string)>();
        foreach (Result result in raw)
        {
            if (!IsPlausible(frame, result, out BarcodeFormat format) || !seen.Add((format, result.Text)))
            {
                continue;
            }

            accepted.Add(new BarcodeReadResult(format, result.Text, MapPoints(pass, result, quarterTurns)));
        }

        return accepted.OrderBy(result => BarcodeCatalog.Describe(result.Format).Dimension == BarcodeDimension.Linear).ToList();
    }

    private static bool IsPlausible(BarcodeGrayImage frame, Result result, out BarcodeFormat format)
    {
        if (string.IsNullOrEmpty(result.Text) || !BarcodeFormatMap.TryFromZxing(result.BarcodeFormat, out format))
        {
            format = default;
            return false;
        }

        bool linear = BarcodeCatalog.Describe(format).Dimension == BarcodeDimension.Linear;
        return !linear || BarcodeScanLineVerifier.IsConfirmed(frame, result);
    }

    private static List<BarcodePoint> MapPoints(BarcodeReadPass pass, Result result, int quarterTurns)
    {
        return (result.ResultPoints ?? [])
            .Where(point => point is not null)
            .Select(point => pass.ToOriginal(point.X, point.Y, quarterTurns))
            .ToList();
    }
}
