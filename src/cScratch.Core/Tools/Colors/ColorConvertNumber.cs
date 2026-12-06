using System.Globalization;

namespace cScratch.Core.Tools.Colors;

/// <summary>Writes channel values with a fixed number of decimals, dropping trailing zeros.</summary>
internal static class ColorConvertNumber
{
    private const double FullTurn = 360;
    private const double PercentPoints = 100;

    public static string Format(double value, int decimals)
    {
        // Adding zero turns a negative zero, which rounding a tiny negative value gives, into a plain zero.
        double rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero) + 0.0;
        string pattern = decimals == 0 ? "0" : "0." + new string('#', decimals);
        return rounded.ToString(pattern, CultureInfo.InvariantCulture);
    }

    /// <summary>A fraction from 0 to 1 written as percent points without the sign.</summary>
    public static string FormatPercentPoints(double fraction, int decimals)
    {
        return Format(fraction * PercentPoints, decimals);
    }

    /// <summary>A hue that rounds up to a full turn is written as 0.</summary>
    public static string FormatHue(double degrees, int decimals)
    {
        double rounded = Math.Round(degrees, decimals, MidpointRounding.AwayFromZero);
        return Format(rounded >= FullTurn ? 0 : rounded, decimals);
    }
}
