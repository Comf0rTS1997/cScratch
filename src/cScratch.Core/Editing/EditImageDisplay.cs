namespace cScratch.Core.Editing;

/// <summary>How large inline images are shown: never taller than a limit and never wider than the wrap width or a fixed cap.</summary>
public static class EditImageDisplay
{
    public const int MaxHeight = 480;

    /// <summary>Widest an image gets, which is also the cap without wrapping, where the text scrolls sideways.</summary>
    public const int MaxWidth = 4096;

    /// <summary>Narrowest limit, so an image keeps a usable size in a very narrow editor.</summary>
    public const int MinWidth = 64;

    private const double NoScale = 1.0;

    /// <summary>The limits an image must fit in under the layout options.</summary>
    public static EditImageSize GetMaxSize(EditLayoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!options.IsWrapping)
        {
            return new EditImageSize(MaxWidth, MaxHeight);
        }

        int width = (int)Math.Floor(Math.Min(options.WrapWidth, MaxWidth));
        return new EditImageSize(Math.Max(MinWidth, width), MaxHeight);
    }

    /// <summary>Size in device-independent pixels the image takes in the text.</summary>
    public static EditImageSize GetDisplaySize(int pixelWidth, int pixelHeight, EditLayoutOptions options)
    {
        EditImageSize max = GetMaxSize(options);
        return EditImageScaling.FitWithin(pixelWidth, pixelHeight, max.Width, max.Height);
    }

    /// <summary>Size in physical pixels to decode the image at, enough for the largest display size at the screen scale.</summary>
    public static EditImageSize GetDecodeSize(int pixelWidth, int pixelHeight, double rasterizationScale)
    {
        double scale = double.IsFinite(rasterizationScale) ? Math.Max(NoScale, rasterizationScale) : NoScale;
        return EditImageScaling.FitWithin(pixelWidth, pixelHeight, (int)Math.Ceiling(MaxWidth * scale), (int)Math.Ceiling(MaxHeight * scale));
    }
}
