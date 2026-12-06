using ZXing;
using ZXing.Common;
using ZxingFormat = ZXing.BarcodeFormat;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Runs the ZXing decoders over one upright luminance image.</summary>
internal static class BarcodeDecoder
{
    internal static Result[] DecodeMultiple(BarcodeGrayImage image)
    {
        List<ZxingFormat> formats = ReadableFormats();
        try
        {
            return DecodeMultiple(image, formats);
        }
        catch (ReaderException)
        {
            // ZXing leaks its "not a code" signal from the GS1 Expanded decoder on garbage, so that decoder is retried apart from the rest.
            return DecodeMultipleOrNone(image, formats.Where(format => format != ZxingFormat.RSS_EXPANDED).ToList())
                .Concat(DecodeMultipleOrNone(image, [ZxingFormat.RSS_EXPANDED]))
                .ToArray();
        }
    }

    /// <summary>ZXing reads MaxiCode only from a clean, tightly cropped image.</summary>
    internal static Result? DecodeMaxiCode(BarcodeGrayImage image)
    {
        return DecodeOrNone(image, ZxingFormat.MAXICODE, true, true);
    }

    /// <summary>Decodes a single scan line, which is how a linear code is checked against its neighbours.</summary>
    internal static Result? DecodeScanLine(BarcodeGrayImage line, ZxingFormat format)
    {
        return DecodeOrNone(line, format, false, false);
    }

    private static Result[] DecodeMultiple(BarcodeGrayImage image, List<ZxingFormat> formats)
    {
        BarcodeReaderGeneric reader = CreateReader(formats, true, false);
        return reader.DecodeMultiple(CreateSource(image)) ?? [];
    }

    private static Result[] DecodeMultipleOrNone(BarcodeGrayImage image, List<ZxingFormat> formats)
    {
        try
        {
            return DecodeMultiple(image, formats);
        }
        catch (ReaderException)
        {
            // Decoders that throw on this image have found no code in it.
            return [];
        }
    }

    private static Result? DecodeOrNone(BarcodeGrayImage image, ZxingFormat format, bool tryHarder, bool pure)
    {
        try
        {
            return CreateReader([format], tryHarder, pure).Decode(CreateSource(image));
        }
        catch (ReaderException)
        {
            // A decoder that throws on this image has found no code in it.
            return null;
        }
    }

    private static RGBLuminanceSource CreateSource(BarcodeGrayImage image)
    {
        return new RGBLuminanceSource(image.Luminance, image.Width, image.Height, RGBLuminanceSource.BitmapFormat.Gray8);
    }

    private static BarcodeReaderGeneric CreateReader(List<ZxingFormat> formats, bool tryHarder, bool pure)
    {
        return new BarcodeReaderGeneric
        {
            AutoRotate = false,
            Options = new DecodingOptions
            {
                TryHarder = tryHarder,
                PureBarcode = pure,
                PossibleFormats = formats,
            },
        };
    }

    private static List<ZxingFormat> ReadableFormats()
    {
        return BarcodeCatalog.All
            .Where(descriptor => descriptor.CanRead && descriptor.Format != BarcodeFormat.MaxiCode)
            .Select(descriptor => BarcodeFormatMap.ToZxing(descriptor.Format))
            .ToList();
    }
}
