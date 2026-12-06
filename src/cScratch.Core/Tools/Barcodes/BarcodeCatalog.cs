namespace cScratch.Core.Tools.Barcodes;

/// <summary>The symbologies the tool knows, with their names, shapes, abilities and input rules.</summary>
public sealed class BarcodeCatalog : IBarcodeCatalog
{
    private static readonly IReadOnlyList<BarcodeFormatDescriptor> descriptors =
    [
        new(BarcodeFormat.QrCode, "QR Code", BarcodeDimension.Matrix, true, true, "Any text, up to about 2,900 bytes; accented and non-Latin text is stored as UTF-8."),
        new(BarcodeFormat.DataMatrix, "Data Matrix", BarcodeDimension.Matrix, true, true, "Latin-1 text (Western European letters), up to about 1,500 bytes (3,000 digits)."),
        new(BarcodeFormat.Aztec, "Aztec", BarcodeDimension.Matrix, true, true, "Any text, up to about 1,900 bytes (3,800 digits)."),
        new(BarcodeFormat.Pdf417, "PDF417", BarcodeDimension.Matrix, true, true, "Any text, up to about 1,800 bytes (2,700 digits)."),
        new(BarcodeFormat.MaxiCode, "MaxiCode", BarcodeDimension.Matrix, false, true, "Read only; the image must show a clean symbol, cropped tightly."),
        new(BarcodeFormat.Code128, "Code 128", BarcodeDimension.Linear, true, true, "Printable ASCII: letters, digits, punctuation and space."),
        new(BarcodeFormat.Code39, "Code 39", BarcodeDimension.Linear, true, true, "Uppercase A-Z, digits 0-9, space and - . $ / + % (no lowercase)."),
        new(BarcodeFormat.Code93, "Code 93", BarcodeDimension.Linear, true, true, "Uppercase A-Z, digits 0-9, space and - . $ / + % (no lowercase)."),
        new(BarcodeFormat.Codabar, "Codabar", BarcodeDimension.Linear, true, true, "Digits and - $ : / . +, optionally framed by a start and stop letter from A to D."),
        new(BarcodeFormat.Ean8, "EAN-8", BarcodeDimension.Linear, true, true, "7 or 8 digits; the last is a check digit."),
        new(BarcodeFormat.Ean13, "EAN-13", BarcodeDimension.Linear, true, true, "12 or 13 digits; the last is a check digit."),
        new(BarcodeFormat.UpcA, "UPC-A", BarcodeDimension.Linear, true, true, "11 or 12 digits; the last is a check digit."),
        new(BarcodeFormat.UpcE, "UPC-E", BarcodeDimension.Linear, true, true, "7 or 8 digits starting with 0 or 1; the last is a check digit."),
        new(BarcodeFormat.Itf, "ITF", BarcodeDimension.Linear, true, true, "An even number of digits; 6 or more can be read back."),
        new(BarcodeFormat.Msi, "MSI", BarcodeDimension.Linear, true, true, "Digits only."),
        new(BarcodeFormat.Plessey, "Plessey", BarcodeDimension.Linear, true, false, "Hexadecimal digits 0-9 and A-F; a CRC is added automatically."),
        new(BarcodeFormat.Rss14, "GS1 DataBar", BarcodeDimension.Linear, false, true, "Read only."),
        new(BarcodeFormat.RssExpanded, "GS1 DataBar Expanded", BarcodeDimension.Linear, false, true, "Read only."),
    ];

    internal static IReadOnlyList<BarcodeFormatDescriptor> All => descriptors;

    internal static BarcodeFormatDescriptor Describe(BarcodeFormat format)
    {
        foreach (BarcodeFormatDescriptor descriptor in descriptors)
        {
            if (descriptor.Format == format)
            {
                return descriptor;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown barcode format.");
    }

    public IReadOnlyList<BarcodeFormatDescriptor> Formats => descriptors;

    public BarcodeFormatDescriptor Get(BarcodeFormat format)
    {
        return Describe(format);
    }
}
