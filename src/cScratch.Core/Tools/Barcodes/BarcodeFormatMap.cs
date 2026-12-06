using System.Collections.Frozen;
using ZxingFormat = ZXing.BarcodeFormat;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Maps between the tool's barcode formats and the ZXing ones.</summary>
internal static class BarcodeFormatMap
{
    private static readonly FrozenDictionary<BarcodeFormat, ZxingFormat> toZxing = new Dictionary<BarcodeFormat, ZxingFormat>
    {
        [BarcodeFormat.QrCode] = ZxingFormat.QR_CODE,
        [BarcodeFormat.DataMatrix] = ZxingFormat.DATA_MATRIX,
        [BarcodeFormat.Aztec] = ZxingFormat.AZTEC,
        [BarcodeFormat.Pdf417] = ZxingFormat.PDF_417,
        [BarcodeFormat.MaxiCode] = ZxingFormat.MAXICODE,
        [BarcodeFormat.Code128] = ZxingFormat.CODE_128,
        [BarcodeFormat.Code39] = ZxingFormat.CODE_39,
        [BarcodeFormat.Code93] = ZxingFormat.CODE_93,
        [BarcodeFormat.Codabar] = ZxingFormat.CODABAR,
        [BarcodeFormat.Ean8] = ZxingFormat.EAN_8,
        [BarcodeFormat.Ean13] = ZxingFormat.EAN_13,
        [BarcodeFormat.UpcA] = ZxingFormat.UPC_A,
        [BarcodeFormat.UpcE] = ZxingFormat.UPC_E,
        [BarcodeFormat.Itf] = ZxingFormat.ITF,
        [BarcodeFormat.Msi] = ZxingFormat.MSI,
        [BarcodeFormat.Plessey] = ZxingFormat.PLESSEY,
        [BarcodeFormat.Rss14] = ZxingFormat.RSS_14,
        [BarcodeFormat.RssExpanded] = ZxingFormat.RSS_EXPANDED,
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<ZxingFormat, BarcodeFormat> fromZxing = toZxing.ToFrozenDictionary(pair => pair.Value, pair => pair.Key);

    internal static ZxingFormat ToZxing(BarcodeFormat format)
    {
        return toZxing[format];
    }

    internal static bool TryFromZxing(ZxingFormat format, out BarcodeFormat result)
    {
        return fromZxing.TryGetValue(format, out result);
    }
}
