namespace cScratch.Core.Tools.Colors;

/// <summary>The CIE Lab and OKLab spaces, each as a rectangular space plus the polar form that CSS calls LCH and OKLCH.</summary>
internal static class ColorConvertPerceptual
{
    /// <summary>Below this chroma a Lab color is gray and its hue powerless.</summary>
    public const double LchPowerlessChroma = 0.0015;

    /// <summary>Below this chroma an OKLab color is gray and its hue powerless.</summary>
    public const double OklchPowerlessChroma = 0.000004;

    private const double Kappa = 24389.0 / 27;
    private const double Epsilon = 216.0 / 24389;
    private const double LightnessOffset = 16;
    private const double LightnessScale = 116;
    private const double ARange = 500;
    private const double BRange = 200;

    private static readonly ColorConvertTriple D50White = new(0.3457 / 0.3585, 1, (1 - 0.3457 - 0.3585) / 0.3585);

    public static ColorConvertTriple LabToXyzD50(ColorConvertTriple lab)
    {
        double fy = (lab.First + LightnessOffset) / LightnessScale;
        double fx = (lab.Second / ARange) + fy;
        double fz = fy - (lab.Third / BRange);
        double x = InverseCompand(fx);
        double y = lab.First > Kappa * Epsilon ? Cube(fy) : lab.First / Kappa;
        double z = InverseCompand(fz);
        return new ColorConvertTriple(x * D50White.First, y * D50White.Second, z * D50White.Third);
    }

    public static ColorConvertTriple XyzD50ToLab(ColorConvertTriple xyz)
    {
        double fx = Compand(xyz.First / D50White.First);
        double fy = Compand(xyz.Second / D50White.Second);
        double fz = Compand(xyz.Third / D50White.Third);
        return new ColorConvertTriple((LightnessScale * fy) - LightnessOffset, ARange * (fx - fy), BRange * (fy - fz));
    }

    public static ColorConvertTriple OklabToXyzD65(ColorConvertTriple oklab)
    {
        ColorConvertTriple lms = ColorConvertMatrices.OklabToOklabLms.Multiply(oklab);
        return ColorConvertMatrices.OklabLmsToXyzD65.Multiply(lms.Map(Cube));
    }

    public static ColorConvertTriple XyzD65ToOklab(ColorConvertTriple xyz)
    {
        ColorConvertTriple lms = ColorConvertMatrices.XyzD65ToOklabLms.Multiply(xyz);
        return ColorConvertMatrices.OklabLmsToOklab.Multiply(lms.Map(Math.Cbrt));
    }

    private static double Cube(double value)
    {
        return value * value * value;
    }

    private static double Compand(double value)
    {
        return value > Epsilon ? Math.Cbrt(value) : ((Kappa * value) + LightnessOffset) / LightnessScale;
    }

    private static double InverseCompand(double value)
    {
        double cube = Cube(value);
        return cube > Epsilon ? cube : ((LightnessScale * value) - LightnessOffset) / Kappa;
    }
}
