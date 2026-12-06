using cScratch.Core.Tools.Colors;

namespace cScratch.Tests.Tools.Colors;

internal static class ColorConvertTestHelper
{
    public static ColorConvertColor Parse(string text)
    {
        bool parsed = ColorConvertParser.TryParse(text, out ColorConvertColor color, out string error);

        Assert.True(parsed, $"'{text}' should parse but failed with: {error}");
        return color;
    }

    public static ColorConvertSwatch Swatch(string text)
    {
        return ColorConvertFormatter.Format(Parse(text)).Swatch;
    }

    public static ColorConvertTriple InSpace(string text, ColorConvertSpace space)
    {
        return ColorConvertConverter.Convert(Parse(text), space).Channels;
    }

    public static void AssertTriple(ColorConvertTriple actual, double first, double second, double third, double tolerance)
    {
        Assert.Equal(first, actual.First, tolerance);
        Assert.Equal(second, actual.Second, tolerance);
        Assert.Equal(third, actual.Third, tolerance);
    }

    public static void AssertSwatch(ColorConvertSwatch actual, int red, int green, int blue, int alpha, int tolerance)
    {
        Assert.InRange(actual.Red, red - tolerance, red + tolerance);
        Assert.InRange(actual.Green, green - tolerance, green + tolerance);
        Assert.InRange(actual.Blue, blue - tolerance, blue + tolerance);
        Assert.InRange(actual.Alpha, alpha - tolerance, alpha + tolerance);
    }
}
