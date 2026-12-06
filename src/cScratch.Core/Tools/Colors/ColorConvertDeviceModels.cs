namespace cScratch.Core.Tools.Colors;

/// <summary>HSL, HWB, HSV and naive CMYK as views of in-gamut sRGB; hue is in degrees and every other channel a fraction from 0 to 1.</summary>
public static class ColorConvertDeviceModels
{
    // Channel spreads below this are floating-point noise from a gray, which has no hue and no saturation.
    private const double AchromaticSpread = 1e-9;

    private const double HueSector = 30;
    private const double HueSectorCount = 12;
    private const double RedSectorOffset = 0;
    private const double GreenSectorOffset = 8;
    private const double BlueSectorOffset = 4;
    private const double SectorLow = 3;
    private const double SectorHigh = 9;
    private const double DegreesPerSixth = 60;
    private const double Sixth = 6;
    private const double GreenSixths = 2;
    private const double BlueSixths = 4;

    public static ColorConvertTriple HslToRgb(ColorConvertTriple hsl)
    {
        double hue = ColorConvertHue.Normalize(hsl.First);
        double amplitude = hsl.Second * Math.Min(hsl.Third, 1 - hsl.Third);
        return new ColorConvertTriple(
            HslChannel(RedSectorOffset, hue, hsl.Third, amplitude),
            HslChannel(GreenSectorOffset, hue, hsl.Third, amplitude),
            HslChannel(BlueSectorOffset, hue, hsl.Third, amplitude));
    }

    public static ColorConvertTriple RgbToHsl(ColorConvertTriple rgb)
    {
        double max = Math.Max(rgb.First, Math.Max(rgb.Second, rgb.Third));
        double min = Math.Min(rgb.First, Math.Min(rgb.Second, rgb.Third));
        double spread = max - min;
        double lightness = (max + min) / 2;
        if (spread < AchromaticSpread)
        {
            return new ColorConvertTriple(0, 0, lightness);
        }

        double saturation = lightness is <= 0 or >= 1 ? 0 : (max - lightness) / Math.Min(lightness, 1 - lightness);
        return new ColorConvertTriple(HueOf(rgb, max, spread), saturation, lightness);
    }

    public static ColorConvertTriple HwbToRgb(ColorConvertTriple hwb)
    {
        double whiteness = hwb.Second;
        double blackness = hwb.Third;
        if (whiteness + blackness >= 1)
        {
            double gray = whiteness / (whiteness + blackness);
            return new ColorConvertTriple(gray, gray, gray);
        }

        ColorConvertTriple pure = HslToRgb(new ColorConvertTriple(hwb.First, 1, 0.5));
        double scale = 1 - whiteness - blackness;
        return pure.Map(channel => (channel * scale) + whiteness);
    }

    public static ColorConvertTriple RgbToHwb(ColorConvertTriple rgb)
    {
        ColorConvertTriple hsl = RgbToHsl(rgb);
        double whiteness = Math.Min(rgb.First, Math.Min(rgb.Second, rgb.Third));
        double blackness = 1 - Math.Max(rgb.First, Math.Max(rgb.Second, rgb.Third));
        return new ColorConvertTriple(hsl.First, whiteness, blackness);
    }

    public static ColorConvertTriple HsvToRgb(ColorConvertTriple hsv)
    {
        double lightness = hsv.Third * (1 - (hsv.Second / 2));
        double saturation = lightness is <= 0 or >= 1 ? 0 : (hsv.Third - lightness) / Math.Min(lightness, 1 - lightness);
        return HslToRgb(new ColorConvertTriple(hsv.First, saturation, lightness));
    }

    public static ColorConvertTriple RgbToHsv(ColorConvertTriple rgb)
    {
        double max = Math.Max(rgb.First, Math.Max(rgb.Second, rgb.Third));
        double min = Math.Min(rgb.First, Math.Min(rgb.Second, rgb.Third));
        double spread = max - min;
        if (spread < AchromaticSpread)
        {
            return new ColorConvertTriple(0, 0, max);
        }

        return new ColorConvertTriple(HueOf(rgb, max, spread), spread / max, max);
    }

    /// <summary>Plain device conversion with no ink limits or color management.</summary>
    public static ColorConvertTriple CmykToRgb(ColorConvertCmyk cmyk)
    {
        double key = 1 - cmyk.Black;
        return new ColorConvertTriple((1 - cmyk.Cyan) * key, (1 - cmyk.Magenta) * key, (1 - cmyk.Yellow) * key);
    }

    public static ColorConvertCmyk RgbToCmyk(ColorConvertTriple rgb)
    {
        double black = 1 - Math.Max(rgb.First, Math.Max(rgb.Second, rgb.Third));
        if (black >= 1)
        {
            return new ColorConvertCmyk(0, 0, 0, 1);
        }

        double key = 1 - black;
        return new ColorConvertCmyk((key - rgb.First) / key, (key - rgb.Second) / key, (key - rgb.Third) / key, black);
    }

    private static double HslChannel(double offset, double hue, double lightness, double amplitude)
    {
        double sector = (offset + (hue / HueSector)) % HueSectorCount;
        return lightness - (amplitude * Math.Max(-1, Math.Min(Math.Min(sector - SectorLow, SectorHigh - sector), 1)));
    }

    private static double HueOf(ColorConvertTriple rgb, double max, double spread)
    {
        double sixths;
        if (max == rgb.First)
        {
            sixths = ((rgb.Second - rgb.Third) / spread) + (rgb.Second < rgb.Third ? Sixth : 0);
        }
        else if (max == rgb.Second)
        {
            sixths = ((rgb.Third - rgb.First) / spread) + GreenSixths;
        }
        else
        {
            sixths = ((rgb.First - rgb.Second) / spread) + BlueSixths;
        }

        return ColorConvertHue.Normalize(sixths * DegreesPerSixth);
    }
}
