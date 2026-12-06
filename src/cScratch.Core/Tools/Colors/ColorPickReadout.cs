namespace cScratch.Core.Tools.Colors;

/// <summary>Writes the short live readout of a pixel under the pointer.</summary>
public static class ColorPickReadout
{
    /// <summary>The coordinates and the hex color, such as "X 12, Y 34  #FF8800".</summary>
    public static string Describe(ColorPickPixel pixel, ColorConvertSwatch color)
    {
        return $"X {pixel.X}, Y {pixel.Y}  {ToHex(color)}";
    }

    /// <summary>Hex with the alpha only when the color is not opaque.</summary>
    public static string ToHex(ColorConvertSwatch color)
    {
        string alpha = color.Alpha == byte.MaxValue ? string.Empty : $"{color.Alpha:X2}";
        return $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}{alpha}";
    }
}
