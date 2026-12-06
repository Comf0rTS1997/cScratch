using System.Globalization;

namespace cScratch.Core.Tools.Colors;

/// <summary>One number, percentage, angle or none keyword of a color function; angles are kept in degrees and percentages in percent points.</summary>
internal readonly record struct ColorConvertToken(ColorConvertTokenKind Kind, double Value)
{
    /// <summary>The largest magnitude accepted, which keeps every later conversion far from overflow.</summary>
    public const double MaxMagnitude = 1e6;

    private const string NoneKeyword = "none";
    private const string PercentUnit = "%";
    private const string DegreeUnit = "deg";
    private const string GradianUnit = "grad";
    private const string RadianUnit = "rad";
    private const string TurnUnit = "turn";
    private const double DegreesPerGradian = 0.9;
    private const double DegreesPerTurn = 360;
    private const char ExponentMarker = 'e';

    /// <summary>Reads a lower-case token such as 12.5, 40%, 0.5turn or none; any other text is not a token.</summary>
    public static bool TryParse(string text, out ColorConvertToken token)
    {
        ArgumentNullException.ThrowIfNull(text);
        token = default;
        if (text == NoneKeyword)
        {
            token = new ColorConvertToken(ColorConvertTokenKind.None, 0);
            return true;
        }

        int numberLength = MeasureNumber(text);
        if (numberLength == 0 || !double.TryParse(text.AsSpan(0, numberLength), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
        {
            return false;
        }

        if (!double.IsFinite(value) || Math.Abs(value) > MaxMagnitude)
        {
            return false;
        }

        return TryApplyUnit(text[numberLength..], value, out token);
    }

    private static bool TryApplyUnit(string unit, double value, out ColorConvertToken token)
    {
        ColorConvertToken? parsed = unit switch
        {
            "" => new ColorConvertToken(ColorConvertTokenKind.Number, value),
            PercentUnit => new ColorConvertToken(ColorConvertTokenKind.Percent, value),
            DegreeUnit => new ColorConvertToken(ColorConvertTokenKind.Angle, value),
            GradianUnit => new ColorConvertToken(ColorConvertTokenKind.Angle, value * DegreesPerGradian),
            RadianUnit => new ColorConvertToken(ColorConvertTokenKind.Angle, ColorConvertHue.FromRadians(value)),
            TurnUnit => new ColorConvertToken(ColorConvertTokenKind.Angle, value * DegreesPerTurn),
            _ => null
        };

        token = parsed.GetValueOrDefault();
        return parsed.HasValue;
    }

    /// <summary>Returns how many leading characters form a number such as -1.5e3, or 0 when there are none.</summary>
    private static int MeasureNumber(string text)
    {
        int index = 0;
        if (index < text.Length && text[index] is '+' or '-')
        {
            index++;
        }

        int digits = SkipDigits(text, ref index);
        if (index < text.Length && text[index] == '.')
        {
            index++;
            digits += SkipDigits(text, ref index);
        }

        if (digits == 0)
        {
            return 0;
        }

        return SkipExponent(text, index);
    }

    private static int SkipExponent(string text, int index)
    {
        if (index >= text.Length || text[index] != ExponentMarker)
        {
            return index;
        }

        int next = index + 1;
        if (next < text.Length && text[next] is '+' or '-')
        {
            next++;
        }

        return SkipDigits(text, ref next) > 0 ? next : index;
    }

    private static int SkipDigits(string text, ref int index)
    {
        int start = index;
        while (index < text.Length && char.IsAsciiDigit(text[index]))
        {
            index++;
        }

        return index - start;
    }
}
