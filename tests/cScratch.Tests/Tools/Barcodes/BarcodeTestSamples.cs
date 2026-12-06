using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

/// <summary>Valid sample text per generatable format, plus a request builder with sensible sizes.</summary>
internal static class BarcodeTestSamples
{
    internal const int ModuleSize = 4;
    internal const int Margin = 10;
    internal const int LinearHeight = 120;

    internal static readonly IReadOnlyDictionary<BarcodeFormat, string> Texts = new Dictionary<BarcodeFormat, string>
    {
        [BarcodeFormat.QrCode] = "https://example.com/barcode?id=42",
        [BarcodeFormat.DataMatrix] = "DM-2026-Hello",
        [BarcodeFormat.Aztec] = "Aztec 12345",
        [BarcodeFormat.Pdf417] = "PDF417 sample text 2026",
        [BarcodeFormat.Code128] = "Code128-Test_42",
        [BarcodeFormat.Code39] = "CODE 39-TEST",
        [BarcodeFormat.Code93] = "CODE93 TEST",
        [BarcodeFormat.Codabar] = "1234567",
        [BarcodeFormat.Ean8] = "96385074",
        [BarcodeFormat.Ean13] = "5901234123457",
        [BarcodeFormat.UpcA] = "036000291452",
        [BarcodeFormat.UpcE] = "04252614",
        [BarcodeFormat.Itf] = "1234567890",
        [BarcodeFormat.Msi] = "123456789",
        [BarcodeFormat.Plessey] = "1A2B3C",
    };

    public static TheoryData<BarcodeFormat> GeneratableFormats()
    {
        var data = new TheoryData<BarcodeFormat>();
        foreach (BarcodeFormat format in Texts.Keys)
        {
            data.Add(format);
        }

        return data;
    }

    internal static BarcodeGenerateRequest Request(BarcodeFormat format, string text)
    {
        return new BarcodeGenerateRequest(format, text, ModuleSize, Margin, LinearHeight, BarcodeErrorCorrection.Medium, BarcodeColor.Black, BarcodeColor.White);
    }

    internal static BarcodeGenerateRequest Request(BarcodeFormat format)
    {
        return Request(format, Texts[format]);
    }
}
