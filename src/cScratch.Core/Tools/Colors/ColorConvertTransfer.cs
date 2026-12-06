namespace cScratch.Core.Tools.Colors;

/// <summary>The transfer functions that turn gamma-encoded channels into linear light and back; each keeps the sign so out-of-gamut values survive.</summary>
internal static class ColorConvertTransfer
{
    private const double SrgbLinearThreshold = 0.04045;
    private const double SrgbEncodedThreshold = 0.0031308;
    private const double SrgbLinearSlope = 12.92;
    private const double SrgbOffset = 0.055;
    private const double SrgbScale = 1.055;
    private const double SrgbGamma = 2.4;

    private const double A98Gamma = 563.0 / 256;

    private const double ProphotoGamma = 1.8;
    private const double ProphotoEncodedThreshold = 1.0 / 512;
    private const double ProphotoLinearThreshold = 16.0 / 512;
    private const double ProphotoLinearSlope = 16;

    private const double Rec2020Alpha = 1.09929682680944;
    private const double Rec2020Beta = 0.018053968510807;
    private const double Rec2020LinearSlope = 4.5;
    private const double Rec2020Gamma = 0.45;

    public static double SrgbToLinear(double value)
    {
        double magnitude = Math.Abs(value);
        if (magnitude <= SrgbLinearThreshold)
        {
            return value / SrgbLinearSlope;
        }

        return Math.Sign(value) * Math.Pow((magnitude + SrgbOffset) / SrgbScale, SrgbGamma);
    }

    public static double LinearToSrgb(double value)
    {
        double magnitude = Math.Abs(value);
        if (magnitude <= SrgbEncodedThreshold)
        {
            return value * SrgbLinearSlope;
        }

        return Math.Sign(value) * ((SrgbScale * Math.Pow(magnitude, 1 / SrgbGamma)) - SrgbOffset);
    }

    public static double A98RgbToLinear(double value)
    {
        return Math.Sign(value) * Math.Pow(Math.Abs(value), A98Gamma);
    }

    public static double LinearToA98Rgb(double value)
    {
        return Math.Sign(value) * Math.Pow(Math.Abs(value), 1 / A98Gamma);
    }

    public static double ProphotoRgbToLinear(double value)
    {
        double magnitude = Math.Abs(value);
        if (magnitude <= ProphotoLinearThreshold)
        {
            return value / ProphotoLinearSlope;
        }

        return Math.Sign(value) * Math.Pow(magnitude, ProphotoGamma);
    }

    public static double LinearToProphotoRgb(double value)
    {
        double magnitude = Math.Abs(value);
        if (magnitude < ProphotoEncodedThreshold)
        {
            return value * ProphotoLinearSlope;
        }

        return Math.Sign(value) * Math.Pow(magnitude, 1 / ProphotoGamma);
    }

    public static double Rec2020ToLinear(double value)
    {
        double magnitude = Math.Abs(value);
        if (magnitude < Rec2020Beta * Rec2020LinearSlope)
        {
            return value / Rec2020LinearSlope;
        }

        return Math.Sign(value) * Math.Pow((magnitude + Rec2020Alpha - 1) / Rec2020Alpha, 1 / Rec2020Gamma);
    }

    public static double LinearToRec2020(double value)
    {
        double magnitude = Math.Abs(value);
        if (magnitude <= Rec2020Beta)
        {
            return value * Rec2020LinearSlope;
        }

        return Math.Sign(value) * ((Rec2020Alpha * Math.Pow(magnitude, Rec2020Gamma)) - (Rec2020Alpha - 1));
    }
}
