namespace cScratch.Core.Tools.Colors;

/// <summary>Hue angles in degrees and the polar form of a rectangular a/b color plane.</summary>
internal static class ColorConvertHue
{
    private const double FullTurn = 360;
    private const double HalfTurn = 180;

    /// <summary>Wraps any angle into the range from 0 up to but excluding 360.</summary>
    public static double Normalize(double degrees)
    {
        double wrapped = degrees % FullTurn;
        return wrapped < 0 ? wrapped + FullTurn : wrapped;
    }

    public static double FromRadians(double radians)
    {
        return radians * HalfTurn / Math.PI;
    }

    public static double ToRadians(double degrees)
    {
        return degrees * Math.PI / HalfTurn;
    }

    /// <summary>Turns lightness, chroma and hue into lightness, a and b.</summary>
    public static ColorConvertTriple ToRectangular(ColorConvertTriple polar)
    {
        double radians = ToRadians(polar.Third);
        return new ColorConvertTriple(polar.First, polar.Second * Math.Cos(radians), polar.Second * Math.Sin(radians));
    }

    /// <summary>Turns lightness, a and b into lightness, chroma and hue; the hue of a color with no chroma is powerless and becomes 0.</summary>
    public static ColorConvertTriple ToPolar(ColorConvertTriple rectangular, double powerlessChroma)
    {
        double chroma = Math.Sqrt((rectangular.Second * rectangular.Second) + (rectangular.Third * rectangular.Third));
        double hue = chroma <= powerlessChroma ? 0 : Normalize(FromRadians(Math.Atan2(rectangular.Third, rectangular.Second)));
        return new ColorConvertTriple(rectangular.First, chroma, hue);
    }
}
