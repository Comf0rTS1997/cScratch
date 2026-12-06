using System.Diagnostics.CodeAnalysis;

namespace cScratch.Core.Tools.Colors;

/// <summary>Turns a color, written as text or given as sRGB, into every supported format.</summary>
public interface IColorConvertService
{
    /// <summary>Reads the text as one color; on failure the error says what is wrong with it.</summary>
    bool TryConvert(string text, [NotNullWhen(true)] out ColorConvertResult? result, out string error);

    ColorConvertResult Convert(ColorConvertColor color);

    /// <summary>Converts straight, not premultiplied, 8-bit sRGB such as the pixel of an image.</summary>
    ColorConvertResult ConvertSrgb(byte red, byte green, byte blue, byte alpha);
}
