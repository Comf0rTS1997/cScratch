namespace cScratch.Core.Editing;

/// <summary>Sizes inline images so they fit the editor without distortion.</summary>
public static class EditImageScaling
{
    private const double NoScaling = 1.0;

    /// <summary>Shrinks the image to fit the limits with its aspect ratio kept; images that already fit are never enlarged.</summary>
    public static EditImageSize FitWithin(int pixelWidth, int pixelHeight, int maxWidth, int maxHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxHeight);
        double scale = Math.Min(NoScaling, Math.Min((double)maxWidth / pixelWidth, (double)maxHeight / pixelHeight));
        return new EditImageSize(Scale(pixelWidth, scale), Scale(pixelHeight, scale));
    }

    private static int Scale(int length, double scale)
    {
        return Math.Max(1, (int)Math.Round(length * scale, MidpointRounding.AwayFromZero));
    }
}
