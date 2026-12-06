using System.Diagnostics.CodeAnalysis;

namespace cScratch.Core.Tools.Colors;

public sealed class ColorConvertService : IColorConvertService
{
    public bool TryConvert(string text, [NotNullWhen(true)] out ColorConvertResult? result, out string error)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!ColorConvertParser.TryParse(text, out ColorConvertColor color, out error))
        {
            result = null;
            return false;
        }

        result = Convert(color);
        return true;
    }

    public ColorConvertResult Convert(ColorConvertColor color)
    {
        return ColorConvertFormatter.Format(color);
    }

    public ColorConvertResult ConvertSrgb(byte red, byte green, byte blue, byte alpha)
    {
        return Convert(ColorConvertColor.FromSrgbBytes(red, green, blue, alpha));
    }
}
