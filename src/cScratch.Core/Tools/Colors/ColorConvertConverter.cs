namespace cScratch.Core.Tools.Colors;

/// <summary>Converts a color between the spaces of CSS Color 4 by way of CIE XYZ with the D65 white point.</summary>
public static class ColorConvertConverter
{
    /// <summary>Converts without clipping, so a color outside the target gamut keeps channels below 0 or above 1.</summary>
    public static ColorConvertColor Convert(ColorConvertColor color, ColorConvertSpace target)
    {
        if (color.Space == target)
        {
            return color;
        }

        return new ColorConvertColor(target, FromXyzD65(ToXyzD65(color), target), color.Alpha);
    }

    internal static ColorConvertTriple ToXyzD65(ColorConvertColor color)
    {
        ColorConvertTriple channels = color.Channels;
        return color.Space switch
        {
            ColorConvertSpace.Srgb => ColorConvertMatrices.LinearSrgbToXyzD65.Multiply(channels.Map(ColorConvertTransfer.SrgbToLinear)),
            ColorConvertSpace.SrgbLinear => ColorConvertMatrices.LinearSrgbToXyzD65.Multiply(channels),
            ColorConvertSpace.DisplayP3 => ColorConvertMatrices.LinearDisplayP3ToXyzD65.Multiply(channels.Map(ColorConvertTransfer.SrgbToLinear)),
            ColorConvertSpace.A98Rgb => ColorConvertMatrices.LinearA98RgbToXyzD65.Multiply(channels.Map(ColorConvertTransfer.A98RgbToLinear)),
            ColorConvertSpace.Rec2020 => ColorConvertMatrices.LinearRec2020ToXyzD65.Multiply(channels.Map(ColorConvertTransfer.Rec2020ToLinear)),
            ColorConvertSpace.ProphotoRgb => ColorConvertMatrices.XyzD50ToXyzD65.Multiply(ColorConvertMatrices.LinearProphotoRgbToXyzD50.Multiply(channels.Map(ColorConvertTransfer.ProphotoRgbToLinear))),
            ColorConvertSpace.XyzD50 => ColorConvertMatrices.XyzD50ToXyzD65.Multiply(channels),
            ColorConvertSpace.XyzD65 => channels,
            ColorConvertSpace.Lab => ColorConvertMatrices.XyzD50ToXyzD65.Multiply(ColorConvertPerceptual.LabToXyzD50(channels)),
            ColorConvertSpace.Lch => ColorConvertMatrices.XyzD50ToXyzD65.Multiply(ColorConvertPerceptual.LabToXyzD50(ColorConvertHue.ToRectangular(channels))),
            ColorConvertSpace.Oklab => ColorConvertPerceptual.OklabToXyzD65(channels),
            ColorConvertSpace.Oklch => ColorConvertPerceptual.OklabToXyzD65(ColorConvertHue.ToRectangular(channels)),
            _ => throw new ArgumentOutOfRangeException(nameof(color), color.Space, "Unknown color space.")
        };
    }

    internal static ColorConvertTriple FromXyzD65(ColorConvertTriple xyz, ColorConvertSpace space)
    {
        return space switch
        {
            ColorConvertSpace.Srgb => ColorConvertMatrices.XyzD65ToLinearSrgb.Multiply(xyz).Map(ColorConvertTransfer.LinearToSrgb),
            ColorConvertSpace.SrgbLinear => ColorConvertMatrices.XyzD65ToLinearSrgb.Multiply(xyz),
            ColorConvertSpace.DisplayP3 => ColorConvertMatrices.XyzD65ToLinearDisplayP3.Multiply(xyz).Map(ColorConvertTransfer.LinearToSrgb),
            ColorConvertSpace.A98Rgb => ColorConvertMatrices.XyzD65ToLinearA98Rgb.Multiply(xyz).Map(ColorConvertTransfer.LinearToA98Rgb),
            ColorConvertSpace.Rec2020 => ColorConvertMatrices.XyzD65ToLinearRec2020.Multiply(xyz).Map(ColorConvertTransfer.LinearToRec2020),
            ColorConvertSpace.ProphotoRgb => ColorConvertMatrices.XyzD50ToLinearProphotoRgb.Multiply(ColorConvertMatrices.XyzD65ToXyzD50.Multiply(xyz)).Map(ColorConvertTransfer.LinearToProphotoRgb),
            ColorConvertSpace.XyzD50 => ColorConvertMatrices.XyzD65ToXyzD50.Multiply(xyz),
            ColorConvertSpace.XyzD65 => xyz,
            ColorConvertSpace.Lab => ColorConvertPerceptual.XyzD50ToLab(ColorConvertMatrices.XyzD65ToXyzD50.Multiply(xyz)),
            ColorConvertSpace.Lch => ColorConvertHue.ToPolar(ColorConvertPerceptual.XyzD50ToLab(ColorConvertMatrices.XyzD65ToXyzD50.Multiply(xyz)), ColorConvertPerceptual.LchPowerlessChroma),
            ColorConvertSpace.Oklab => ColorConvertPerceptual.XyzD65ToOklab(xyz),
            ColorConvertSpace.Oklch => ColorConvertHue.ToPolar(ColorConvertPerceptual.XyzD65ToOklab(xyz), ColorConvertPerceptual.OklchPowerlessChroma),
            _ => throw new ArgumentOutOfRangeException(nameof(space), space, "Unknown color space.")
        };
    }
}
