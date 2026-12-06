using System.Runtime.InteropServices;

namespace cScratch.Core.Tools.Colors;

/// <summary>Draws the visible part of an image with nearest-neighbour scaling, so every image pixel stays a crisp square, plus the pixel grid and the outline of the picked pixel.</summary>
public static class ColorPickRenderer
{
    /// <summary>The size in device-independent pixels of one square of the checkerboard that shows through translucent pixels.</summary>
    public const double CheckerCellSize = 8;

    /// <summary>The thickness in device-independent pixels of each of the two rings, white inside and black outside, around the picked pixel.</summary>
    public const double PickOutlineSize = 2;

    private const int BytesPerPixel = 4;
    private const int BlueOffset = 0;
    private const int GreenOffset = 1;
    private const int RedOffset = 2;
    private const int AlphaOffset = 3;
    private const int ColorChannelCount = 3;
    private const byte Opaque = 255;
    private const int RoundingHalf = Opaque / 2;
    private const int OutsideImage = -1;
    private const int NoRow = -1;
    private const int MaxFrameSide = 16384;
    private const double PixelCenter = 0.5;
    private const int CheckerParityCount = 2;
    private const byte CheckerLight = 0xCC;
    private const byte CheckerDark = 0x99;

    // A grid line moves a pixel this far, out of 255, toward whichever of black and white contrasts with it.
    private const int GridStrength = 96;
    private const int LumaBlueWeight = 29;
    private const int LumaGreenWeight = 150;
    private const int LumaRedWeight = 77;
    private const int LumaShift = 8;
    private const int LumaMidpoint = 128;
    private const byte OutlineInnerShade = 255;
    private const byte OutlineOuterShade = 0;

    /// <summary>The size of the frame in device pixels for the viewport; zero when the viewport has no size yet.</summary>
    public static (int Width, int Height) FrameSize(ColorPickViewport viewport, double pixelsPerDip)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelsPerDip);
        return (ToDevicePixels(viewport.Width, pixelsPerDip), ToDevicePixels(viewport.Height, pixelsPerDip));
    }

    /// <summary>Fills the target with premultiplied BGRA for the frame; the area outside the image stays transparent and translucent pixels show a checkerboard.</summary>
    public static void Render(ColorPickBitmap bitmap, ColorPickViewport viewport, ColorPickViewportState state, ColorPickPixel? picked, double pixelsPerDip, Span<byte> target)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        if (viewport.ImageWidth != bitmap.Width || viewport.ImageHeight != bitmap.Height)
        {
            throw new ArgumentException("The viewport was made for an image of another size.", nameof(viewport));
        }

        (int width, int height) = FrameSize(viewport, pixelsPerDip);
        int length = checked(width * height * BytesPerPixel);
        if (target.Length < length)
        {
            throw new ArgumentException($"The frame needs {length} bytes, not {target.Length}.", nameof(target));
        }

        Span<byte> frame = target[..length];
        ColorPickViewportState current = viewport.Clamp(state);
        Axis columns = MapAxis(width, pixelsPerDip, viewport.OriginX(current), current.Zoom, bitmap.Width);
        Axis rows = MapAxis(height, pixelsPerDip, viewport.OriginY(current), current.Zoom, bitmap.Height);
        FillImage(bitmap, frame, columns, rows);
        if (ColorPickViewport.ShowsGrid(current.Zoom))
        {
            DrawGrid(frame, columns, rows);
        }

        if (picked is { } pixel)
        {
            DrawPickOutline(frame, columns, rows, pixel, pixelsPerDip);
        }
    }

    private static int ToDevicePixels(double dips, double pixelsPerDip)
    {
        double pixels = Math.Round(dips * pixelsPerDip);
        return double.IsFinite(pixels) && pixels > 0 ? (int)Math.Min(pixels, MaxFrameSide) : 0;
    }

    /// <summary>Samples each device pixel at its center, the same way the pointer is mapped, so what is drawn is what is hit.</summary>
    private static Axis MapAxis(int frameLength, double pixelsPerDip, double origin, double zoom, int imageLength)
    {
        int[] source = new int[frameLength];
        byte[] checker = new byte[frameLength];
        for (int index = 0; index < frameLength; index++)
        {
            double position = (index + PixelCenter) / pixelsPerDip;
            source[index] = ColorPickViewport.SourceIndex(position, origin, zoom, imageLength);
            checker[index] = CheckerParity(position, origin);
        }

        return new Axis(source, checker);
    }

    private static byte CheckerParity(double position, double origin)
    {
        // Counted from the image's own edge, so the pattern moves with the image.
        return (byte)((int)Math.Floor((position - origin) / CheckerCellSize) & (CheckerParityCount - 1));
    }

    private static void FillImage(ColorPickBitmap bitmap, Span<byte> frame, Axis columns, Axis rows)
    {
        ReadOnlySpan<byte> pixels = bitmap.StraightBgra;
        int rowLength = bitmap.Width * BytesPerPixel;
        int stride = columns.Source.Length * BytesPerPixel;
        int previousKey = NoRow;
        for (int y = 0; y < rows.Source.Length; y++)
        {
            Span<byte> line = frame.Slice(y * stride, stride);
            int sourceRow = rows.Source[y];
            if (sourceRow == OutsideImage)
            {
                line.Clear();
                previousKey = NoRow;
                continue;
            }

            // A zoomed-in image repeats each image row over many device rows, and those that also share a checker row are identical.
            int key = (sourceRow * CheckerParityCount) + rows.Checker[y];
            if (key == previousKey)
            {
                frame.Slice((y - 1) * stride, stride).CopyTo(line);
                continue;
            }

            WriteRow(pixels.Slice(sourceRow * rowLength, rowLength), columns, rows.Checker[y], line);
            previousKey = key;
        }
    }

    private static void WriteRow(ReadOnlySpan<byte> sourceRow, Axis columns, byte rowChecker, Span<byte> line)
    {
        // Whole pixels are moved as one word, which is also what makes a zoomed-in frame cheap to build.
        Span<uint> output = MemoryMarshal.Cast<byte, uint>(line);
        ReadOnlySpan<uint> input = MemoryMarshal.Cast<byte, uint>(sourceRow);
        for (int x = 0; x < columns.Source.Length; x++)
        {
            int sourceColumn = columns.Source[x];
            if (sourceColumn == OutsideImage)
            {
                output[x] = 0;
                continue;
            }

            if (sourceRow[(sourceColumn * BytesPerPixel) + AlphaOffset] == Opaque)
            {
                output[x] = input[sourceColumn];
                continue;
            }

            byte backdrop = (columns.Checker[x] ^ rowChecker) == 0 ? CheckerLight : CheckerDark;
            CompositeOverBackdrop(sourceRow.Slice(sourceColumn * BytesPerPixel, BytesPerPixel), backdrop, line.Slice(x * BytesPerPixel, BytesPerPixel));
        }
    }

    private static void CompositeOverBackdrop(ReadOnlySpan<byte> source, byte backdrop, Span<byte> target)
    {
        int alpha = source[AlphaOffset];
        for (int channel = 0; channel < ColorChannelCount; channel++)
        {
            target[channel] = (byte)(((source[channel] * alpha) + (backdrop * (Opaque - alpha)) + RoundingHalf) / Opaque);
        }

        target[AlphaOffset] = Opaque;
    }

    private static void DrawGrid(Span<byte> frame, Axis columns, Axis rows)
    {
        int width = columns.Source.Length;
        int height = rows.Source.Length;
        for (int x = 1; x < width; x++)
        {
            if (IsBoundary(columns.Source, x))
            {
                DrawVerticalGridLine(frame, width, x, rows.Source);
            }
        }

        for (int y = 1; y < height; y++)
        {
            if (IsBoundary(rows.Source, y))
            {
                DrawHorizontalGridLine(frame, width, y, columns.Source);
            }
        }
    }

    /// <summary>True where one image pixel ends and the next begins, which is where a grid line goes.</summary>
    private static bool IsBoundary(int[] source, int index)
    {
        return source[index] != OutsideImage && source[index - 1] != OutsideImage && source[index] != source[index - 1];
    }

    private static void DrawVerticalGridLine(Span<byte> frame, int frameWidth, int x, int[] rows)
    {
        for (int y = 0; y < rows.Length; y++)
        {
            if (rows[y] != OutsideImage)
            {
                BlendGridPixel(frame.Slice(((y * frameWidth) + x) * BytesPerPixel, BytesPerPixel));
            }
        }
    }

    private static void DrawHorizontalGridLine(Span<byte> frame, int frameWidth, int y, int[] columns)
    {
        for (int x = 0; x < columns.Length; x++)
        {
            if (columns[x] != OutsideImage)
            {
                BlendGridPixel(frame.Slice(((y * frameWidth) + x) * BytesPerPixel, BytesPerPixel));
            }
        }
    }

    private static void BlendGridPixel(Span<byte> pixel)
    {
        int luma = ((pixel[BlueOffset] * LumaBlueWeight) + (pixel[GreenOffset] * LumaGreenWeight) + (pixel[RedOffset] * LumaRedWeight)) >> LumaShift;
        int toward = luma >= LumaMidpoint ? 0 : Opaque;
        for (int channel = 0; channel < ColorChannelCount; channel++)
        {
            pixel[channel] = (byte)(((pixel[channel] * (Opaque - GridStrength)) + (toward * GridStrength) + RoundingHalf) / Opaque);
        }
    }

    private static void DrawPickOutline(Span<byte> frame, Axis columns, Axis rows, ColorPickPixel picked, double pixelsPerDip)
    {
        (int left, int right) = FindRun(columns.Source, picked.X);
        (int top, int bottom) = FindRun(rows.Source, picked.Y);
        if (left == right || top == bottom)
        {
            return;
        }

        int thickness = Math.Max(1, (int)Math.Round(PickOutlineSize * pixelsPerDip));
        int width = columns.Source.Length;
        int height = rows.Source.Length;
        DeviceRect pixel = new(left, top, right, bottom);

        // Both rings sit outside the pixel, so the picked color itself is never covered.
        FillRing(frame, width, height, pixel.Grow(thickness), thickness, OutlineOuterShade);
        FillRing(frame, width, height, pixel, thickness, OutlineInnerShade);
    }

    /// <summary>The device pixels, as a start and an exclusive end, that show the image pixel; empty when it is out of view.</summary>
    private static (int Start, int End) FindRun(int[] source, int value)
    {
        int start = Array.IndexOf(source, value);
        if (start < 0)
        {
            return (0, 0);
        }

        int end = start;
        while (end < source.Length && source[end] == value)
        {
            end++;
        }

        return (start, end);
    }

    private static void FillRing(Span<byte> frame, int width, int height, DeviceRect inner, int thickness, byte shade)
    {
        FillRect(frame, width, height, new DeviceRect(inner.Left - thickness, inner.Top - thickness, inner.Right + thickness, inner.Top), shade);
        FillRect(frame, width, height, new DeviceRect(inner.Left - thickness, inner.Bottom, inner.Right + thickness, inner.Bottom + thickness), shade);
        FillRect(frame, width, height, new DeviceRect(inner.Left - thickness, inner.Top, inner.Left, inner.Bottom), shade);
        FillRect(frame, width, height, new DeviceRect(inner.Right, inner.Top, inner.Right + thickness, inner.Bottom), shade);
    }

    private static void FillRect(Span<byte> frame, int width, int height, DeviceRect rect, byte shade)
    {
        int left = Math.Max(0, rect.Left);
        int right = Math.Min(width, rect.Right);
        int top = Math.Max(0, rect.Top);
        int bottom = Math.Min(height, rect.Bottom);
        for (int y = top; y < bottom; y++)
        {
            for (int x = left; x < right; x++)
            {
                Span<byte> pixel = frame.Slice(((y * width) + x) * BytesPerPixel, BytesPerPixel);
                pixel[BlueOffset] = shade;
                pixel[GreenOffset] = shade;
                pixel[RedOffset] = shade;
                pixel[AlphaOffset] = Opaque;
            }
        }
    }

    /// <summary>For each device pixel along one axis, the image pixel it shows or -1, and the checker parity it has.</summary>
    private readonly record struct Axis(int[] Source, byte[] Checker);

    private readonly record struct DeviceRect(int Left, int Top, int Right, int Bottom)
    {
        public DeviceRect Grow(int amount)
        {
            return new DeviceRect(Left - amount, Top - amount, Right + amount, Bottom + amount);
        }
    }
}
