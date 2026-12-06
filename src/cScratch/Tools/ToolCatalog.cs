using cScratch.Core.Scripting;
using cScratch.Icons;

namespace cScratch.Tools;

/// <summary>The native tools offered in the picker, the Tools menu and the workbench home page.</summary>
public sealed class ToolCatalog
{
    private const string Author = "cScratch";
    private const double NoBias = 0;

    public ToolCatalog()
    {
        Tools =
        [
            Create(ToolKind.GenerateCode, "Generate code", "Turn text into QR codes or barcodes", "qr,qrcode,barcode,datamatrix,aztec,pdf417,ean,upc,code128,code39,itf,codabar,label", "qrcode", ToolIconGlyphs.QrCode),
            Create(ToolKind.ReadCodes, "Read codes & text", "Read barcodes and text in images", "read,scan,decode,qr,barcode,ocr,text,label,image", "scan", ToolIconGlyphs.ReadCodes),
            Create(ToolKind.EncryptText, "Encrypt text", "Lock text with a password or key", "encrypt,cipher,aes,rsa,chacha,crypt,secure", "lock", ToolIconGlyphs.Encrypt),
            Create(ToolKind.DecryptText, "Decrypt text", "Unlock text that was encrypted", "decrypt,cipher,aes,rsa,crypt", "unlock", ToolIconGlyphs.Decrypt),
            Create(ToolKind.CalculateHash, "Calculate hash", "Get a hash or checksum of text", "hash,digest,checksum,md5,sha,crc,blake,hmac", "fingerprint", ToolIconGlyphs.Hash),
            Create(ToolKind.CompareSelections, "Compare selections", "See what differs between your selections", "compare,diff,difference,changes", "compare", ToolIconGlyphs.Compare),
            Create(ToolKind.TextToHexBinary, "Text to hex/binary", "Turn text into hex or binary bytes", "hex,binary,bits,bytes,bin,encode,encoding,utf8,utf16,utf32,ascii,codepage,text", "metamorphose", ToolIconGlyphs.TextToBytes),
            Create(ToolKind.HexBinaryToText, "Hex/binary to text", "Turn hex or binary bytes back into text", "hex,binary,bits,bytes,bin,decode,encoding,utf8,utf16,utf32,ascii,codepage,text", "metamorphose", ToolIconGlyphs.BytesToText),
            Create(ToolKind.TextToUnicodeEscapes, "Text to Unicode escapes", "Turn text into U+ code points, \\u escapes or HTML entities", "unicode,codepoint,code point,u+,escape,\\u,utf16,emoji,character,char,html entity,css,encode,text,surrogate", "metamorphose", ToolIconGlyphs.TextToUnicodeEscapes),
            Create(ToolKind.UnicodeEscapesToText, "Unicode escapes to text", "Turn U+ code points, \\u escapes or HTML entities back into text", "unicode,codepoint,code point,u+,escape,unescape,\\u,utf16,emoji,character,char,html entity,css,decode,text,surrogate", "metamorphose", ToolIconGlyphs.UnicodeEscapesToText),
            Create(ToolKind.ConvertColor, "Convert color", "Read a color and convert it to other formats", "color,colour,hex,rgb,rgba,hsl,hwb,lab,lch,oklab,oklch,p3,cmyk,hsv,css", "color-wheel", ToolIconGlyphs.ConvertColor),
            Create(ToolKind.PickColorFromImage, "Color picker", "Pick a pixel's color from an image", "color,colour,picker,eyedropper,pixel,image,hex,rgb,sample", "eyedropper", ToolIconGlyphs.PickColor)
        ];
    }

    public IReadOnlyList<ToolDefinition> Tools { get; }

    private static ToolDefinition Create(ToolKind kind, string name, string description, string tags, string icon, string glyph)
    {
        return new ToolDefinition(kind, new ScriptMetadata(name, description, tags, Author, icon, NoBias), glyph);
    }
}
