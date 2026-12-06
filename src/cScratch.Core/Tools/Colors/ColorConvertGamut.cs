namespace cScratch.Core.Tools.Colors;

/// <summary>Fits a color into the sRGB gamut with the CSS Color 4 algorithm: OKLCH chroma reduction until the clipped color is within a just noticeable difference.</summary>
public static class ColorConvertGamut
{
    // The tolerance of the in-gamut test, so rounding noise from a conversion does not count as out of gamut.
    private const double GamutEpsilon = 0.000075;

    // Just noticeable difference in OKLab distance, and the chroma precision at which the search stops.
    private const double JustNoticeableDifference = 0.02;
    private const double ChromaEpsilon = 0.0001;

    private static readonly ColorConvertTriple White = new(1, 1, 1);
    private static readonly ColorConvertTriple Black = new(0, 0, 0);

    public static bool IsInSrgbGamut(ColorConvertTriple srgb)
    {
        return IsInRange(srgb.First) && IsInRange(srgb.Second) && IsInRange(srgb.Third);
    }

    /// <summary>Returns the color as gamma-encoded sRGB inside 0 to 1, mapped when it lies outside the gamut.</summary>
    public static ColorConvertTriple ToSrgbGamut(ColorConvertColor color, out bool wasMapped)
    {
        ColorConvertTriple srgb = ColorConvertConverter.Convert(color, ColorConvertSpace.Srgb).Channels;
        if (IsInSrgbGamut(srgb))
        {
            wasMapped = false;
            return Clip(srgb);
        }

        wasMapped = true;
        return MapChroma(ColorConvertConverter.Convert(color, ColorConvertSpace.Oklch).Channels);
    }

    private static ColorConvertTriple MapChroma(ColorConvertTriple origin)
    {
        if (origin.First >= 1)
        {
            return White;
        }

        if (origin.First <= 0)
        {
            return Black;
        }

        ColorConvertTriple current = origin;
        ColorConvertTriple clipped = Clip(ToSrgb(current));
        if (Distance(clipped, current) < JustNoticeableDifference)
        {
            return clipped;
        }

        double low = 0;
        double high = origin.Second;
        bool lowIsInGamut = true;
        while (high - low > ChromaEpsilon)
        {
            double chroma = (low + high) / 2;
            current = origin with { Second = chroma };
            ColorConvertTriple candidate = ToSrgb(current);
            if (lowIsInGamut && IsInSrgbGamut(candidate))
            {
                low = chroma;
                continue;
            }

            clipped = Clip(candidate);
            double distance = Distance(clipped, current);
            if (distance >= JustNoticeableDifference)
            {
                high = chroma;
                continue;
            }

            if (JustNoticeableDifference - distance < ChromaEpsilon)
            {
                return clipped;
            }

            lowIsInGamut = false;
            low = chroma;
        }

        return clipped;
    }

    private static ColorConvertTriple ToSrgb(ColorConvertTriple oklch)
    {
        return ColorConvertConverter.Convert(new ColorConvertColor(ColorConvertSpace.Oklch, oklch, 1), ColorConvertSpace.Srgb).Channels;
    }

    /// <summary>Distance between a clipped sRGB color and an OKLCH color, measured in OKLab.</summary>
    private static double Distance(ColorConvertTriple srgb, ColorConvertTriple oklch)
    {
        ColorConvertTriple first = ColorConvertConverter.Convert(new ColorConvertColor(ColorConvertSpace.Srgb, srgb, 1), ColorConvertSpace.Oklab).Channels;
        ColorConvertTriple second = ColorConvertHue.ToRectangular(oklch);
        double lightness = first.First - second.First;
        double a = first.Second - second.Second;
        double b = first.Third - second.Third;
        return Math.Sqrt((lightness * lightness) + (a * a) + (b * b));
    }

    private static ColorConvertTriple Clip(ColorConvertTriple srgb)
    {
        return srgb.Map(channel => Math.Clamp(channel, 0, 1));
    }

    private static bool IsInRange(double channel)
    {
        return channel >= -GamutEpsilon && channel <= 1 + GamutEpsilon;
    }
}
