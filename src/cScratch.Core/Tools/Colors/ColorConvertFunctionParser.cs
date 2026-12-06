namespace cScratch.Core.Tools.Colors;

/// <summary>Reads the CSS color functions, plus hsv(), hsb() and cmyk(), into a color; a syntax exception says what is wrong.</summary>
internal static class ColorConvertFunctionParser
{
    private const int ChannelCount = 3;
    private const int CmykChannelCount = 4;
    private const double RgbRange = 255;
    private const double LabLightnessRange = 100;
    private const double LabAxisPercentBase = 125;
    private const double LchChromaPercentBase = 150;
    private const double OklabLightnessRange = 1;
    private const double OklabAxisPercentBase = 0.4;
    private const double OklchChromaPercentBase = 0.4;
    private const double UnitPercentBase = 1;

    private static readonly char[] Whitespace = [' ', '\t', '\r', '\n'];

    private static readonly Dictionary<string, ColorConvertSpace> ColorFunctionSpaces = new(StringComparer.Ordinal)
    {
        ["srgb"] = ColorConvertSpace.Srgb,
        ["srgb-linear"] = ColorConvertSpace.SrgbLinear,
        ["display-p3"] = ColorConvertSpace.DisplayP3,
        ["a98-rgb"] = ColorConvertSpace.A98Rgb,
        ["prophoto-rgb"] = ColorConvertSpace.ProphotoRgb,
        ["rec2020"] = ColorConvertSpace.Rec2020,
        ["xyz"] = ColorConvertSpace.XyzD65,
        ["xyz-d50"] = ColorConvertSpace.XyzD50,
        ["xyz-d65"] = ColorConvertSpace.XyzD65
    };

    /// <summary>Parses the function with the lower-case name and the text between its parentheses.</summary>
    public static ColorConvertColor Parse(string name, string content)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(content);
        string label = name + "()";
        return name switch
        {
            "rgb" or "rgba" => ParseTriple(label, content, ColorConvertSpace.Srgb, ReadRgb, ReadRgb, ReadRgb),
            "hsl" or "hsla" => ParseDeviceModel(label, content, ColorConvertDeviceModels.HslToRgb),
            "hwb" => ParseDeviceModel(label, content, ColorConvertDeviceModels.HwbToRgb),
            "hsv" or "hsb" => ParseDeviceModel(label, content, ColorConvertDeviceModels.HsvToRgb),
            "cmyk" => ParseCmyk(label, content),
            "lab" => ParseTriple(label, content, ColorConvertSpace.Lab, ReadLabLightness, ReadLabAxis, ReadLabAxis),
            "lch" => ParseTriple(label, content, ColorConvertSpace.Lch, ReadLabLightness, ReadLchChroma, ColorConvertComponents.Hue),
            "oklab" => ParseTriple(label, content, ColorConvertSpace.Oklab, ReadOklabLightness, ReadOklabAxis, ReadOklabAxis),
            "oklch" => ParseTriple(label, content, ColorConvertSpace.Oklch, ReadOklabLightness, ReadOklchChroma, ColorConvertComponents.Hue),
            "color" => ParseColorFunction(label, content),
            _ => throw new ColorConvertSyntaxException($"'{name}' isn't a color function I know.")
        };
    }

    private static ColorConvertColor ParseTriple(
        string label,
        string content,
        ColorConvertSpace space,
        Func<string, ColorConvertToken, double> readFirst,
        Func<string, ColorConvertToken, double> readSecond,
        Func<string, ColorConvertToken, double> readThird)
    {
        ColorConvertArguments arguments = ColorConvertArguments.Parse(label, content, ChannelCount, false);
        return ReadTriple(label, arguments, space, readFirst, readSecond, readThird);
    }

    private static ColorConvertColor ReadTriple(
        string label,
        ColorConvertArguments arguments,
        ColorConvertSpace space,
        Func<string, ColorConvertToken, double> readFirst,
        Func<string, ColorConvertToken, double> readSecond,
        Func<string, ColorConvertToken, double> readThird)
    {
        ColorConvertTriple channels = new(
            readFirst(label, arguments.Components[0]),
            readSecond(label, arguments.Components[1]),
            readThird(label, arguments.Components[2]));
        return new ColorConvertColor(space, channels, ColorConvertComponents.Alpha(label, arguments.Alpha));
    }

    private static ColorConvertColor ParseDeviceModel(string label, string content, Func<ColorConvertTriple, ColorConvertTriple> toRgb)
    {
        ColorConvertColor model = ParseTriple(label, content, ColorConvertSpace.Srgb, ColorConvertComponents.Hue, ColorConvertComponents.Fraction, ColorConvertComponents.Fraction);
        return model with { Channels = toRgb(model.Channels) };
    }

    private static ColorConvertColor ParseCmyk(string label, string content)
    {
        ColorConvertArguments arguments = ColorConvertArguments.Parse(label, content, CmykChannelCount, false);
        ColorConvertCmyk cmyk = new(
            ColorConvertComponents.Fraction(label, arguments.Components[0]),
            ColorConvertComponents.Fraction(label, arguments.Components[1]),
            ColorConvertComponents.Fraction(label, arguments.Components[2]),
            ColorConvertComponents.Fraction(label, arguments.Components[3]));
        return new ColorConvertColor(ColorConvertSpace.Srgb, ColorConvertDeviceModels.CmykToRgb(cmyk), ColorConvertComponents.Alpha(label, arguments.Alpha));
    }

    private static ColorConvertColor ParseColorFunction(string label, string content)
    {
        string trimmed = content.Trim();
        int split = trimmed.IndexOfAny(Whitespace);
        if (split < 0 || !ColorFunctionSpaces.TryGetValue(trimmed[..split], out ColorConvertSpace space))
        {
            throw new ColorConvertSyntaxException($"{label} starts with a color space: {string.Join(", ", ColorFunctionSpaces.Keys)}.");
        }

        ColorConvertArguments arguments = ColorConvertArguments.Parse(label, trimmed[split..], ChannelCount, false);
        if (arguments.IsLegacy)
        {
            throw new ColorConvertSyntaxException($"{label} separates its values with spaces, not commas.");
        }

        return ReadTriple(label, arguments, space, ReadUnitChannel, ReadUnitChannel, ReadUnitChannel);
    }

    private static double ReadRgb(string label, ColorConvertToken token)
    {
        return Math.Clamp(ColorConvertComponents.Scaled(label, token, RgbRange), 0, RgbRange) / RgbRange;
    }

    private static double ReadLabLightness(string label, ColorConvertToken token)
    {
        return Math.Clamp(ColorConvertComponents.Scaled(label, token, LabLightnessRange), 0, LabLightnessRange);
    }

    private static double ReadLabAxis(string label, ColorConvertToken token)
    {
        return ColorConvertComponents.Scaled(label, token, LabAxisPercentBase);
    }

    private static double ReadLchChroma(string label, ColorConvertToken token)
    {
        return Math.Max(0, ColorConvertComponents.Scaled(label, token, LchChromaPercentBase));
    }

    private static double ReadOklabLightness(string label, ColorConvertToken token)
    {
        return Math.Clamp(ColorConvertComponents.Scaled(label, token, OklabLightnessRange), 0, OklabLightnessRange);
    }

    private static double ReadOklabAxis(string label, ColorConvertToken token)
    {
        return ColorConvertComponents.Scaled(label, token, OklabAxisPercentBase);
    }

    private static double ReadOklchChroma(string label, ColorConvertToken token)
    {
        return Math.Max(0, ColorConvertComponents.Scaled(label, token, OklchChromaPercentBase));
    }

    private static double ReadUnitChannel(string label, ColorConvertToken token)
    {
        return ColorConvertComponents.Scaled(label, token, UnitPercentBase);
    }
}
