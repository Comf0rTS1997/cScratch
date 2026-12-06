namespace cScratch.Core.Tools.Colors;

/// <summary>A color in one space with straight alpha; channels outside the usual range stay as they are so wide-gamut colors survive.</summary>
public readonly record struct ColorConvertColor(ColorConvertSpace Space, ColorConvertTriple Channels, double Alpha)
{
    private const double MaxByte = 255;

    /// <summary>Straight, not premultiplied, sRGB channels from 0 to 1.</summary>
    public static ColorConvertColor FromSrgb(double red, double green, double blue, double alpha)
    {
        return new ColorConvertColor(ColorConvertSpace.Srgb, new ColorConvertTriple(red, green, blue), alpha);
    }

    /// <summary>Straight, not premultiplied, 8-bit sRGB channels such as a pixel of an image.</summary>
    public static ColorConvertColor FromSrgbBytes(byte red, byte green, byte blue, byte alpha)
    {
        return FromSrgb(red / MaxByte, green / MaxByte, blue / MaxByte, alpha / MaxByte);
    }
}
