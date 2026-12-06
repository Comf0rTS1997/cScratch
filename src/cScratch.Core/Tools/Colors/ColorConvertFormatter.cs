namespace cScratch.Core.Tools.Colors;

/// <summary>Writes a color in every supported format; sRGB-only formats use the gamut-mapped color and the wide-gamut formats the exact one.</summary>
public static class ColorConvertFormatter
{
    private const int AlphaDecimals = 3;
    private const int HslHueDecimals = 1;
    private const int PercentDecimals = 1;
    private const int LabDecimals = 2;
    private const int PolarHueDecimals = 2;
    private const int OklabDecimals = 4;
    private const int ColorFunctionDecimals = 5;
    private const double MaxByte = 255;

    private const string CssNote = "CSS";
    private const string CssColorFunctionNote = "CSS color(), exact value";
    private const string NamedColorNote = "CSS named color";

    private static readonly (string Id, string Name, ColorConvertSpace Space)[] ColorFunctionSpaces =
    [
        ("srgb", "sRGB", ColorConvertSpace.Srgb),
        ("srgb-linear", "Linear sRGB", ColorConvertSpace.SrgbLinear),
        ("display-p3", "Display P3", ColorConvertSpace.DisplayP3),
        ("a98-rgb", "A98 RGB", ColorConvertSpace.A98Rgb),
        ("prophoto-rgb", "ProPhoto RGB", ColorConvertSpace.ProphotoRgb),
        ("rec2020", "Rec. 2020", ColorConvertSpace.Rec2020),
        ("xyz-d50", "XYZ D50", ColorConvertSpace.XyzD50),
        ("xyz-d65", "XYZ D65", ColorConvertSpace.XyzD65)
    ];

    public static ColorConvertResult Format(ColorConvertColor color)
    {
        double alpha = Math.Clamp(color.Alpha, 0, 1);
        ColorConvertTriple srgb = ColorConvertGamut.ToSrgbGamut(color, out bool wasMapped);
        ColorConvertSwatch swatch = new(ToByte(srgb.First), ToByte(srgb.Second), ToByte(srgb.Third), ToByte(alpha));
        List<ColorConvertEntry> entries = [];
        AddSrgbEntries(entries, swatch, alpha);
        AddDeviceModelEntries(entries, srgb, alpha);
        AddPerceptualEntries(entries, color, alpha);
        AddColorFunctionEntries(entries, color, alpha);
        AddName(entries, swatch, alpha);
        return new ColorConvertResult(entries, wasMapped, swatch);
    }

    private static void AddSrgbEntries(List<ColorConvertEntry> entries, ColorConvertSwatch swatch, double alpha)
    {
        string hexAlpha = IsOpaque(alpha) ? string.Empty : $"{swatch.Alpha:X2}";
        string channels = $"{swatch.Red} {swatch.Green} {swatch.Blue}";
        string legacyChannels = $"{swatch.Red}, {swatch.Green}, {swatch.Blue}";
        entries.Add(new ColorConvertEntry("Hex", $"{CssNote}, with alpha only when not opaque", $"#{swatch.Red:X2}{swatch.Green:X2}{swatch.Blue:X2}{hexAlpha}"));
        entries.Add(new ColorConvertEntry("ARGB hex", "XAML, .NET and Android, alpha first", $"#{swatch.Alpha:X2}{swatch.Red:X2}{swatch.Green:X2}{swatch.Blue:X2}", ReadsBackAsSameColor: false));
        entries.Add(new ColorConvertEntry("RGB", $"{CssNote}, modern syntax", Function("rgb", channels, alpha)));
        entries.Add(new ColorConvertEntry("RGBA", $"{CssNote}, legacy comma syntax", $"rgba({legacyChannels}, {Number(alpha, AlphaDecimals)})"));
    }

    private static void AddDeviceModelEntries(List<ColorConvertEntry> entries, ColorConvertTriple srgb, double alpha)
    {
        ColorConvertTriple hsl = ColorConvertDeviceModels.RgbToHsl(srgb);
        ColorConvertTriple hwb = ColorConvertDeviceModels.RgbToHwb(srgb);
        ColorConvertTriple hsv = ColorConvertDeviceModels.RgbToHsv(srgb);
        ColorConvertCmyk cmyk = ColorConvertDeviceModels.RgbToCmyk(srgb);
        string hslChannels = $"{Hue(hsl.First)} {Percent(hsl.Second)}% {Percent(hsl.Third)}%";
        string hwbChannels = $"{Hue(hwb.First)} {Percent(hwb.Second)}% {Percent(hwb.Third)}%";
        string hsvChannels = $"{Hue(hsv.First)}, {Percent(hsv.Second)}%, {Percent(hsv.Third)}%";
        string cmykChannels = $"{Percent(cmyk.Cyan)}%, {Percent(cmyk.Magenta)}%, {Percent(cmyk.Yellow)}%, {Percent(cmyk.Black)}%";
        entries.Add(new ColorConvertEntry("HSL", $"{CssNote}, hue, saturation, lightness", Function("hsl", hslChannels, alpha)));
        entries.Add(new ColorConvertEntry("HWB", $"{CssNote}, hue, whiteness, blackness", Function("hwb", hwbChannels, alpha)));
        entries.Add(new ColorConvertEntry("HSV", "Hue, saturation, value (also called HSB), not CSS", LegacyFunction("hsv", hsvChannels, alpha)));
        entries.Add(new ColorConvertEntry("CMYK", "Plain device conversion with no color management, not CSS", LegacyFunction("cmyk", cmykChannels, alpha)));
    }

    private static void AddPerceptualEntries(List<ColorConvertEntry> entries, ColorConvertColor color, double alpha)
    {
        ColorConvertTriple lab = ColorConvertConverter.Convert(color, ColorConvertSpace.Lab).Channels;
        ColorConvertTriple lch = ColorConvertConverter.Convert(color, ColorConvertSpace.Lch).Channels;
        ColorConvertTriple oklab = ColorConvertConverter.Convert(color, ColorConvertSpace.Oklab).Channels;
        ColorConvertTriple oklch = ColorConvertConverter.Convert(color, ColorConvertSpace.Oklch).Channels;
        entries.Add(new ColorConvertEntry("Lab", $"{CssNote}, CIE Lab with a D50 white point", Function("lab", Spaced(lab, LabDecimals), alpha)));
        entries.Add(new ColorConvertEntry("LCH", $"{CssNote}, the polar form of Lab", Function("lch", Polar(lch, LabDecimals), alpha)));
        entries.Add(new ColorConvertEntry("OKLab", $"{CssNote}, perceptually uniform", Function("oklab", Spaced(oklab, OklabDecimals), alpha)));
        entries.Add(new ColorConvertEntry("OKLCH", $"{CssNote}, the polar form of OKLab", Function("oklch", Polar(oklch, OklabDecimals), alpha)));
    }

    private static void AddColorFunctionEntries(List<ColorConvertEntry> entries, ColorConvertColor color, double alpha)
    {
        foreach ((string id, string name, ColorConvertSpace space) in ColorFunctionSpaces)
        {
            ColorConvertTriple channels = ColorConvertConverter.Convert(color, space).Channels;
            entries.Add(new ColorConvertEntry(name, CssColorFunctionNote, Function("color", $"{id} {Spaced(channels, ColorFunctionDecimals)}", alpha)));
        }
    }

    private static void AddName(List<ColorConvertEntry> entries, ColorConvertSwatch swatch, double alpha)
    {
        if (IsTransparent(alpha) && swatch is { Red: 0, Green: 0, Blue: 0 })
        {
            entries.Add(new ColorConvertEntry("Name", NamedColorNote, ColorConvertNamedColors.Transparent));
            return;
        }

        if (IsOpaque(alpha) && ColorConvertNamedColors.TryGetName(swatch.Red, swatch.Green, swatch.Blue, out string? name))
        {
            entries.Add(new ColorConvertEntry("Name", NamedColorNote, name));
        }
    }

    private static byte ToByte(double fraction)
    {
        return (byte)Math.Round(Math.Clamp(fraction, 0, 1) * MaxByte, MidpointRounding.AwayFromZero);
    }

    private static bool IsOpaque(double alpha)
    {
        return Math.Round(alpha, AlphaDecimals) >= 1;
    }

    private static bool IsTransparent(double alpha)
    {
        return Math.Round(alpha, AlphaDecimals) <= 0;
    }

    /// <summary>A CSS function with space-separated channels and a slash alpha when the color is not opaque.</summary>
    private static string Function(string name, string channels, double alpha)
    {
        string alphaPart = IsOpaque(alpha) ? string.Empty : " / " + Number(alpha, AlphaDecimals);
        return $"{name}({channels}{alphaPart})";
    }

    /// <summary>A function in the comma style, with the alpha as one more value when the color is not opaque.</summary>
    private static string LegacyFunction(string name, string channels, double alpha)
    {
        string alphaPart = IsOpaque(alpha) ? string.Empty : ", " + Number(alpha, AlphaDecimals);
        return $"{name}({channels}{alphaPart})";
    }

    private static string Spaced(ColorConvertTriple channels, int decimals)
    {
        return $"{Number(channels.First, decimals)} {Number(channels.Second, decimals)} {Number(channels.Third, decimals)}";
    }

    private static string Polar(ColorConvertTriple channels, int decimals)
    {
        return $"{Number(channels.First, decimals)} {Number(channels.Second, decimals)} {ColorConvertNumber.FormatHue(channels.Third, PolarHueDecimals)}";
    }

    private static string Number(double value, int decimals)
    {
        return ColorConvertNumber.Format(value, decimals);
    }

    private static string Percent(double fraction)
    {
        return ColorConvertNumber.FormatPercentPoints(fraction, PercentDecimals);
    }

    private static string Hue(double degrees)
    {
        return ColorConvertNumber.FormatHue(degrees, HslHueDecimals);
    }
}
