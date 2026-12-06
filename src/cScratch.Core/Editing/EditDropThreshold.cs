namespace cScratch.Core.Editing;

/// <summary>Tells when a pressed pointer has moved far enough to start a drag instead of a click.</summary>
public static class EditDropThreshold
{
    /// <summary>True when the pointer is farther than the distance from where it was pressed, along either axis.</summary>
    public static bool IsExceeded(double originX, double originY, double x, double y, double distance)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distance);
        return Math.Abs(x - originX) > distance || Math.Abs(y - originY) > distance;
    }
}
