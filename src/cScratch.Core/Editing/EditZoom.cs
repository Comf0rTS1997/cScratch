namespace cScratch.Core.Editing;

/// <summary>Zoom factors of the editor: 1.0 is 100 percent, limited to 10 through 500 percent and moved in 10 percent steps.</summary>
public static class EditZoom
{
    public const double Minimum = 0.1;
    public const double Maximum = 5.0;
    public const double Default = 1.0;
    public const double Step = 0.1;

    private const int FactorDecimals = 2;

    /// <summary>Limits the factor to the allowed range and rounds away floating-point noise; NaN becomes 100 percent.</summary>
    public static double Clamp(double factor)
    {
        return double.IsNaN(factor) ? Default : Math.Round(Math.Clamp(factor, Minimum, Maximum), FactorDecimals);
    }

    /// <summary>Moves by whole steps from the nearest step of the current factor, like the zoom of a text editor.</summary>
    public static double StepBy(double current, int steps)
    {
        double snapped = Math.Round(Clamp(current) / Step, MidpointRounding.AwayFromZero) + steps;
        return Clamp(snapped * Step);
    }
}
