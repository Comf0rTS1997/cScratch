namespace cScratch.Core.Tools.Colors;

/// <summary>Turns the tokens of a color function into channel values, applying the percentage bases and the none keyword of CSS Color 4.</summary>
internal static class ColorConvertComponents
{
    private const double PercentPoints = 100;

    /// <summary>A channel as a number, where 100% means the percentage base; none counts as zero.</summary>
    public static double Scaled(string label, ColorConvertToken token, double percentBase)
    {
        return token.Kind switch
        {
            ColorConvertTokenKind.Number => token.Value,
            ColorConvertTokenKind.Percent => token.Value / PercentPoints * percentBase,
            ColorConvertTokenKind.None => 0,
            _ => throw new ColorConvertSyntaxException($"{label} takes an angle only for the hue.")
        };
    }

    /// <summary>A hue in degrees from a plain number or an angle; none counts as zero.</summary>
    public static double Hue(string label, ColorConvertToken token)
    {
        return token.Kind switch
        {
            ColorConvertTokenKind.Number or ColorConvertTokenKind.Angle => token.Value,
            ColorConvertTokenKind.None => 0,
            _ => throw new ColorConvertSyntaxException($"{label} can't take a percentage for the hue.")
        };
    }

    /// <summary>A share from 0% to 100%, written with or without the percent sign, as a fraction from 0 to 1.</summary>
    public static double Fraction(string label, ColorConvertToken token)
    {
        double points = token.Kind switch
        {
            ColorConvertTokenKind.Number or ColorConvertTokenKind.Percent => token.Value,
            ColorConvertTokenKind.None => 0,
            _ => throw new ColorConvertSyntaxException($"{label} takes an angle only for the hue.")
        };

        return Math.Clamp(points / PercentPoints, 0, 1);
    }

    /// <summary>The alpha from 0 to 1, or fully opaque when it is left out.</summary>
    public static double Alpha(string label, ColorConvertToken? token)
    {
        if (token is not ColorConvertToken alpha)
        {
            return 1;
        }

        return alpha.Kind switch
        {
            ColorConvertTokenKind.Number => Math.Clamp(alpha.Value, 0, 1),
            ColorConvertTokenKind.Percent => Math.Clamp(alpha.Value / PercentPoints, 0, 1),
            ColorConvertTokenKind.None => 0,
            _ => throw new ColorConvertSyntaxException($"{label} can't take an angle for the alpha.")
        };
    }
}
