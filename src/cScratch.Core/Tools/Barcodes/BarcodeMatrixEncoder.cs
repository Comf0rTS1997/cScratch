using ZXing;
using ZXing.Aztec;
using ZXing.Common;
using ZXing.Datamatrix;
using ZXing.Datamatrix.Encoder;
using ZXing.PDF417;
using ZXing.PDF417.Internal;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Turns a request into the ZXing module grid, without quiet zone and at one pixel per module.</summary>
internal static class BarcodeMatrixEncoder
{
    private const int NoMargin = 0;
    private const int NaturalSize = 0;
    private const int LinearRows = 1;
    private const string Utf8 = "UTF-8";
    private const int AztecLowPercent = 10;
    private const int AztecMediumPercent = 23;
    private const int AztecQuartilePercent = 33;
    private const int AztecHighPercent = 50;

    internal static BitMatrix Encode(BarcodeGenerateRequest request)
    {
        string name = BarcodeCatalog.Describe(request.Format).DisplayName;
        try
        {
            var writer = new BarcodeWriterGeneric
            {
                Format = BarcodeFormatMap.ToZxing(request.Format),
                Options = CreateOptions(request),
            };

            BitMatrix matrix = writer.Encode(request.Text);
            return IsLinear(request.Format) ? BarcodeLinearNormalizer.Normalize(request.Format, matrix) : matrix;
        }
        catch (WriterException exception)
        {
            throw new BarcodeException($"{name} can't hold this text: {exception.Message}", exception);
        }
        catch (ArgumentException exception)
        {
            throw new BarcodeException($"{name} can't encode this text: {exception.Message}", exception);
        }
    }

    private static EncodingOptions CreateOptions(BarcodeGenerateRequest request)
    {
        bool needsUnicode = request.Text.Any(character => character > sbyte.MaxValue);
        EncodingOptions options = request.Format switch
        {
            BarcodeFormat.QrCode => CreateQrOptions(request, needsUnicode),
            BarcodeFormat.Aztec => CreateAztecOptions(request, needsUnicode),
            BarcodeFormat.Pdf417 => CreatePdf417Options(request, needsUnicode),
            BarcodeFormat.DataMatrix => new DatamatrixEncodingOptions { SymbolShape = SymbolShapeHint.FORCE_NONE },
            _ => new EncodingOptions(),
        };

        options.Margin = NoMargin;
        options.Width = NaturalSize;
        options.Height = IsLinear(request.Format) ? LinearRows : NaturalSize;
        options.PureBarcode = true;
        return options;
    }

    private static bool IsLinear(BarcodeFormat format)
    {
        return BarcodeCatalog.Describe(format).Dimension == BarcodeDimension.Linear;
    }

    private static QrCodeEncodingOptions CreateQrOptions(BarcodeGenerateRequest request, bool needsUnicode)
    {
        var options = new QrCodeEncodingOptions
        {
            ErrorCorrection = request.ErrorCorrection switch
            {
                BarcodeErrorCorrection.Low => ErrorCorrectionLevel.L,
                BarcodeErrorCorrection.Medium => ErrorCorrectionLevel.M,
                BarcodeErrorCorrection.Quartile => ErrorCorrectionLevel.Q,
                _ => ErrorCorrectionLevel.H,
            },
        };

        if (needsUnicode)
        {
            options.CharacterSet = Utf8;
            options.DisableECI = false;
        }

        return options;
    }

    private static AztecEncodingOptions CreateAztecOptions(BarcodeGenerateRequest request, bool needsUnicode)
    {
        var options = new AztecEncodingOptions
        {
            ErrorCorrection = request.ErrorCorrection switch
            {
                BarcodeErrorCorrection.Low => AztecLowPercent,
                BarcodeErrorCorrection.Medium => AztecMediumPercent,
                BarcodeErrorCorrection.Quartile => AztecQuartilePercent,
                _ => AztecHighPercent,
            },
        };

        if (needsUnicode)
        {
            options.CharacterSet = Utf8;
        }

        return options;
    }

    private static PDF417EncodingOptions CreatePdf417Options(BarcodeGenerateRequest request, bool needsUnicode)
    {
        var options = new PDF417EncodingOptions
        {
            ErrorCorrection = request.ErrorCorrection switch
            {
                BarcodeErrorCorrection.Low => PDF417ErrorCorrectionLevel.L2,
                BarcodeErrorCorrection.Medium => PDF417ErrorCorrectionLevel.L3,
                BarcodeErrorCorrection.Quartile => PDF417ErrorCorrectionLevel.L5,
                _ => PDF417ErrorCorrectionLevel.L7,
            },
        };

        if (needsUnicode)
        {
            options.CharacterSet = Utf8;
            options.DisableECI = false;
        }

        return options;
    }
}
