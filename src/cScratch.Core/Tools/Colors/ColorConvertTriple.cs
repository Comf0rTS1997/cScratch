namespace cScratch.Core.Tools.Colors;

/// <summary>Three color channels in the order of their color space, such as red, green and blue or lightness, chroma and hue.</summary>
public readonly record struct ColorConvertTriple(double First, double Second, double Third)
{
    public ColorConvertTriple Map(Func<double, double> function)
    {
        ArgumentNullException.ThrowIfNull(function);
        return new ColorConvertTriple(function(First), function(Second), function(Third));
    }
}
