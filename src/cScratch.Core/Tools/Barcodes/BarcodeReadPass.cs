namespace cScratch.Core.Tools.Barcodes;

/// <summary>One image the decoders look at, and how its coordinates map back to the original image.</summary>
internal sealed record BarcodeReadPass(BarcodeGrayImage Image, int Scale, int Left, int Top)
{
    /// <summary>Maps a point found in the image after some counter-clockwise quarter turns back to original pixels.</summary>
    internal BarcodePoint ToOriginal(float x, float y, int quarterTurns)
    {
        for (int turn = quarterTurns; turn > 0; turn--)
        {
            // A counter-clockwise turn sends (x, y) of a W-wide image to (y, W - x); this undoes it.
            int previousWidth = (turn - 1) % 2 == 0 ? Image.Width : Image.Height;
            (x, y) = (previousWidth - y, x);
        }

        return new BarcodePoint((x * Scale) + Left, (y * Scale) + Top);
    }
}
