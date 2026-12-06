namespace cScratch.Core.Tools.Colors;

/// <summary>The decoded pixels of an image as straight, not premultiplied, 8-bit BGRA, four bytes per pixel, row by row.</summary>
public sealed class ColorPickBitmap
{
    private const int BytesPerPixel = 4;
    private const int BlueOffset = 0;
    private const int GreenOffset = 1;
    private const int RedOffset = 2;
    private const int AlphaOffset = 3;

    private readonly byte[] pixels;

    public ColorPickBitmap(int width, int height, byte[] straightBgra)
    {
        ArgumentNullException.ThrowIfNull(straightBgra);
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        long expectedLength = (long)width * height * BytesPerPixel;
        if (straightBgra.Length != expectedLength)
        {
            throw new ArgumentException($"A {width} × {height} bitmap needs {expectedLength} bytes, not {straightBgra.Length}.", nameof(straightBgra));
        }

        Width = width;
        Height = height;
        pixels = straightBgra;
    }

    public int Width { get; }

    public int Height { get; }

    public ReadOnlySpan<byte> StraightBgra => pixels;

    public ColorConvertSwatch GetPixel(int x, int y)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, Width);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(y, Height);
        int offset = ((y * Width) + x) * BytesPerPixel;
        return new ColorConvertSwatch(pixels[offset + RedOffset], pixels[offset + GreenOffset], pixels[offset + BlueOffset], pixels[offset + AlphaOffset]);
    }
}
