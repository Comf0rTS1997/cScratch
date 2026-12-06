using cScratch.Core.Tools.Colors;

namespace cScratch.Tests.Tools.Colors;

public sealed class ColorPickRendererTests
{
    private const int BytesPerPixel = 4;

    private static readonly ColorConvertSwatch Red = new(255, 0, 0, 255);
    private static readonly ColorConvertSwatch Green = new(0, 255, 0, 255);
    private static readonly ColorConvertSwatch Blue = new(0, 0, 255, 255);
    private static readonly ColorConvertSwatch Yellow = new(255, 255, 0, 255);

    [Theory]
    [InlineData(400, 300, 1, 400, 300)]
    [InlineData(400, 300, 1.5, 600, 450)]
    [InlineData(333.3, 100.2, 1.25, 417, 125)]
    [InlineData(0, 0, 2, 0, 0)]
    [InlineData(double.NaN, 10, 1, 0, 10)]
    public void FrameSize_RoundsTheViewportToDevicePixels(double width, double height, double pixelsPerDip, int expectedWidth, int expectedHeight)
    {
        (int frameWidth, int frameHeight) = ColorPickRenderer.FrameSize(new ColorPickViewport(width, height, 10, 10), pixelsPerDip);

        Assert.Equal(expectedWidth, frameWidth);
        Assert.Equal(expectedHeight, frameHeight);
    }

    [Fact]
    public void FrameSize_NoScale_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ColorPickRenderer.FrameSize(new ColorPickViewport(10, 10, 10, 10), 0));
    }

    [Fact]
    public void Render_ZoomedIn_DrawsEachPixelAsACrispSquare()
    {
        ColorPickBitmap bitmap = Bitmap(2, 2, Red, Green, Blue, Yellow);
        ColorPickViewport viewport = new(8, 8, 2, 2);
        ColorPickViewportState state = viewport.Fit();

        byte[] frame = Render(bitmap, viewport, state, null, 1);

        Assert.Equal(4, state.Zoom);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                Assert.Equal(bitmap.GetPixel(x / 4, y / 4), PixelAt(frame, 8, x, y));
            }
        }
    }

    [Fact]
    public void Render_FractionalZoom_OnlyUsesColorsOfTheImage()
    {
        ColorConvertSwatch[] colors = [Red, Green, Blue, Yellow, new(10, 20, 30, 255), new(200, 100, 50, 255), new(1, 2, 3, 255), new(250, 251, 252, 255), new(7, 7, 7, 255)];
        ColorPickBitmap bitmap = Bitmap(3, 3, colors);
        ColorPickViewport viewport = new(10, 10, 3, 3);

        byte[] frame = Render(bitmap, viewport, viewport.Fit(), null, 1);

        HashSet<ColorConvertSwatch> used = [];
        for (int index = 0; index < 100; index++)
        {
            used.Add(PixelAt(frame, 10, index % 10, index / 10));
        }

        Assert.All(used, color => Assert.Contains(color, colors));
        Assert.Equal(9, used.Count);
    }

    [Theory]
    [InlineData(1.0, 0.0, 0.0)]
    [InlineData(1.5, 3.0, 5.0)]
    [InlineData(2.0, 17.5, 9.25)]
    public void Render_EveryDevicePixel_ShowsThePixelThePointerWouldHit(double pixelsPerDip, double scrollX, double scrollY)
    {
        ColorPickBitmap bitmap = GradientBitmap(37, 29);
        ColorPickViewport viewport = new(60, 45, 37, 29);
        ColorPickViewportState state = viewport.Clamp(new ColorPickViewportState(2.3, scrollX, scrollY));

        byte[] frame = Render(bitmap, viewport, state, null, pixelsPerDip);

        (int width, int height) = ColorPickRenderer.FrameSize(viewport, pixelsPerDip);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                double dipX = (x + 0.5) / pixelsPerDip;
                double dipY = (y + 0.5) / pixelsPerDip;
                ColorConvertSwatch actual = PixelAt(frame, width, x, y);
                if (viewport.TryGetPixel(state, dipX, dipY, out ColorPickPixel hit))
                {
                    Assert.Equal(bitmap.GetPixel(hit.X, hit.Y), actual);
                    continue;
                }

                Assert.Equal(new ColorConvertSwatch(0, 0, 0, 0), actual);
            }
        }
    }

    [Fact]
    public void Render_ImageSmallerThanTheViewport_LeavesTheMarginTransparent()
    {
        ColorPickBitmap bitmap = Bitmap(1, 1, Red);
        ColorPickViewport viewport = new(20, 10, 1, 1);
        ColorPickViewportState state = new(4, 0, 0);

        byte[] frame = Render(bitmap, viewport, state, null, 1);

        // The 4-wide image is centered, so it covers x 8 to 11 and y 3 to 6.
        Assert.Equal(Red, PixelAt(frame, 20, 8, 3));
        Assert.Equal(Red, PixelAt(frame, 20, 11, 6));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 0), PixelAt(frame, 20, 7, 3));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 0), PixelAt(frame, 20, 12, 6));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 0), PixelAt(frame, 20, 8, 2));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 0), PixelAt(frame, 20, 8, 7));
    }

    [Fact]
    public void Render_TranslucentPixel_IsLaidOverACheckerboard()
    {
        ColorPickBitmap bitmap = Bitmap(1, 1, new ColorConvertSwatch(255, 0, 0, 128));
        ColorPickViewport viewport = new(32, 32, 1, 1);

        byte[] frame = Render(bitmap, viewport, viewport.Fit(), null, 1);

        ColorConvertSwatch first = PixelAt(frame, 32, 0, 0);
        ColorConvertSwatch second = PixelAt(frame, 32, (int)ColorPickRenderer.CheckerCellSize, 0);

        // Red at alpha 128 over the light backdrop of 204 and the dark one of 153.
        Assert.Equal(new ColorConvertSwatch(230, 102, 102, 255), first);
        Assert.Equal(new ColorConvertSwatch(204, 76, 76, 255), second);
    }

    [Fact]
    public void Render_FullyTransparentPixel_ShowsOnlyTheCheckerboard()
    {
        ColorPickBitmap bitmap = Bitmap(1, 1, new ColorConvertSwatch(10, 20, 30, 0));
        ColorPickViewport viewport = new(32, 32, 1, 1);

        byte[] frame = Render(bitmap, viewport, viewport.Fit(), null, 1);

        HashSet<ColorConvertSwatch> shades = [];
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                shades.Add(PixelAt(frame, 32, x, y));
            }
        }

        Assert.Equal(2, shades.Count);
        Assert.All(shades, shade => Assert.True(shade.Red == shade.Green && shade.Green == shade.Blue && shade.Alpha == 255));
    }

    [Fact]
    public void Render_LargePixels_DrawAGridThatDarkensLightPixelsAndLightensDarkOnes()
    {
        ColorPickBitmap bitmap = Bitmap(2, 1, new ColorConvertSwatch(240, 240, 240, 255), new ColorConvertSwatch(10, 10, 10, 255));
        ColorPickViewport viewport = new(32, 16, 2, 1);

        byte[] frame = Render(bitmap, viewport, viewport.Fit(), null, 1);

        // Zoom 16 puts the boundary between the two pixels at device column 16, which belongs to the dark pixel.
        Assert.Equal(new ColorConvertSwatch(240, 240, 240, 255), PixelAt(frame, 32, 14, 8));
        Assert.True(PixelAt(frame, 32, 16, 8).Red > 10);
        Assert.Equal(new ColorConvertSwatch(10, 10, 10, 255), PixelAt(frame, 32, 18, 8));

        ColorPickBitmap lightOnly = Bitmap(2, 1, new ColorConvertSwatch(240, 240, 240, 255), new ColorConvertSwatch(240, 240, 240, 255));
        byte[] lightFrame = Render(lightOnly, viewport, viewport.Fit(), null, 1);
        Assert.True(PixelAt(lightFrame, 32, 16, 8).Red < 240);
    }

    [Fact]
    public void Render_SmallPixels_DrawNoGrid()
    {
        ColorPickBitmap bitmap = Bitmap(2, 1, new ColorConvertSwatch(240, 240, 240, 255), new ColorConvertSwatch(240, 240, 240, 255));
        ColorPickViewport viewport = new(14, 7, 2, 1);

        byte[] frame = Render(bitmap, viewport, viewport.Fit(), null, 1);

        for (int x = 0; x < 14; x++)
        {
            Assert.Equal(new ColorConvertSwatch(240, 240, 240, 255), PixelAt(frame, 14, x, 3));
        }
    }

    [Fact]
    public void Render_PickedPixel_IsOutlinedOutsideWithoutCoveringIt()
    {
        ColorPickBitmap bitmap = Bitmap(3, 3, Enumerable.Repeat(Green, 9).ToArray());
        ColorPickViewport viewport = new(30, 30, 3, 3);
        ColorPickViewportState state = viewport.Fit();

        byte[] frame = Render(bitmap, viewport, state, new ColorPickPixel(1, 1), 1);

        // Zoom 10 puts the picked pixel at device pixels 10 to 19; each ring is 2 pixels, white inside and black outside.
        Assert.Equal(Green, PixelAt(frame, 30, 15, 15));
        Assert.Equal(Green, PixelAt(frame, 30, 12, 12));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 30, 9, 15));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 30, 8, 15));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 255), PixelAt(frame, 30, 7, 15));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 255), PixelAt(frame, 30, 6, 15));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 30, 20, 15));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 30, 15, 8));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 30, 15, 21));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 255), PixelAt(frame, 30, 15, 22));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 255), PixelAt(frame, 30, 15, 23));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 30, 8, 8));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 255), PixelAt(frame, 30, 6, 6));
    }

    [Fact]
    public void Render_PickedPixelAtTheCorner_ClipsTheOutlineToTheFrame()
    {
        ColorPickBitmap bitmap = Bitmap(2, 2, Red, Green, Blue, Yellow);
        ColorPickViewport viewport = new(8, 8, 2, 2);

        byte[] frame = Render(bitmap, viewport, viewport.Fit(), new ColorPickPixel(0, 0), 1);

        Assert.Equal(Red, PixelAt(frame, 8, 0, 0));
        Assert.Equal(Red, PixelAt(frame, 8, 3, 3));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 8, 4, 0));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 8, 5, 3));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 8, 3, 5));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 255), PixelAt(frame, 8, 6, 2));
    }

    [Fact]
    public void Render_PickedPixelOutOfView_DrawsNoOutline()
    {
        ColorPickBitmap bitmap = GradientBitmap(100, 100);
        ColorPickViewport viewport = new(40, 40, 100, 100);
        ColorPickViewportState state = new(10, 0, 0);

        byte[] plain = Render(bitmap, viewport, state, null, 1);
        byte[] picked = Render(bitmap, viewport, state, new ColorPickPixel(90, 90), 1);

        Assert.Equal(plain, picked);
    }

    [Fact]
    public void Render_HighDpi_KeepsTheOutlineOutsideThePickedPixel()
    {
        ColorPickBitmap bitmap = Bitmap(3, 3, Enumerable.Repeat(Green, 9).ToArray());
        ColorPickViewport viewport = new(30, 30, 3, 3);

        byte[] frame = Render(bitmap, viewport, viewport.Fit(), new ColorPickPixel(1, 1), 2);

        // At two device pixels per dip the pixel covers device pixels 20 to 39 and each ring is 4 pixels.
        Assert.Equal(Green, PixelAt(frame, 60, 21, 30));
        Assert.Equal(Green, PixelAt(frame, 60, 39, 30));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 60, 16, 30));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), PixelAt(frame, 60, 19, 30));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 255), PixelAt(frame, 60, 15, 30));
        Assert.Equal(new ColorConvertSwatch(0, 0, 0, 255), PixelAt(frame, 60, 12, 30));
    }

    [Fact]
    public void Render_ViewportOfAnotherImage_Throws()
    {
        ColorPickBitmap bitmap = Bitmap(2, 2, Red, Green, Blue, Yellow);
        byte[] target = new byte[8 * 8 * BytesPerPixel];

        Assert.Throws<ArgumentException>(() => ColorPickRenderer.Render(bitmap, new ColorPickViewport(8, 8, 3, 3), new ColorPickViewportState(1, 0, 0), null, 1, target));
    }

    [Fact]
    public void Render_TargetTooSmall_Throws()
    {
        ColorPickBitmap bitmap = Bitmap(2, 2, Red, Green, Blue, Yellow);
        byte[] target = new byte[(8 * 8 * BytesPerPixel) - 1];

        Assert.Throws<ArgumentException>(() => ColorPickRenderer.Render(bitmap, new ColorPickViewport(8, 8, 2, 2), new ColorPickViewportState(1, 0, 0), null, 1, target));
    }

    [Fact]
    public void Render_ScrolledFarIntoAHugeZoom_StillMapsExactly()
    {
        ColorPickBitmap bitmap = GradientBitmap(64, 64);
        ColorPickViewport viewport = new(100, 100, 64, 64);
        ColorPickViewportState state = viewport.Clamp(new ColorPickViewportState(48, 48 * 40.5, 48 * 12.25));

        byte[] frame = Render(bitmap, viewport, state, null, 1);

        // The viewport starts half-way into pixel 40 and a quarter into pixel 12, and every 48 device pixels is one pixel.
        Assert.Equal(bitmap.GetPixel(40, 12), PixelAt(frame, 100, 0, 0));
        Assert.Equal(bitmap.GetPixel(40, 12), PixelAt(frame, 100, 23, 11));
        Assert.Equal(bitmap.GetPixel(41, 13), PixelAt(frame, 100, 25, 40));
        Assert.Equal(bitmap.GetPixel(42, 13), PixelAt(frame, 100, 73, 61));
    }

    private static ColorPickBitmap Bitmap(int width, int height, params ColorConvertSwatch[] colors)
    {
        byte[] pixels = new byte[width * height * BytesPerPixel];
        for (int index = 0; index < colors.Length; index++)
        {
            ColorConvertSwatch color = colors[index];
            pixels[(index * BytesPerPixel) + 0] = color.Blue;
            pixels[(index * BytesPerPixel) + 1] = color.Green;
            pixels[(index * BytesPerPixel) + 2] = color.Red;
            pixels[(index * BytesPerPixel) + 3] = color.Alpha;
        }

        return new ColorPickBitmap(width, height, pixels);
    }

    private static ColorPickBitmap GradientBitmap(int width, int height)
    {
        byte[] pixels = new byte[width * height * BytesPerPixel];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int offset = ((y * width) + x) * BytesPerPixel;
                pixels[offset + 0] = (byte)((x * 4) + 1);
                pixels[offset + 1] = (byte)((y * 5) + 2);
                pixels[offset + 2] = (byte)(((x + y) * 3) + 3);
                pixels[offset + 3] = 255;
            }
        }

        return new ColorPickBitmap(width, height, pixels);
    }

    private static byte[] Render(ColorPickBitmap bitmap, ColorPickViewport viewport, ColorPickViewportState state, ColorPickPixel? picked, double pixelsPerDip)
    {
        (int width, int height) = ColorPickRenderer.FrameSize(viewport, pixelsPerDip);
        byte[] frame = new byte[width * height * BytesPerPixel];

        // Every byte starts out set, so a pixel the renderer forgot to write cannot pass for transparent.
        Array.Fill(frame, byte.MaxValue);
        ColorPickRenderer.Render(bitmap, viewport, state, picked, pixelsPerDip, frame);
        return frame;
    }

    private static ColorConvertSwatch PixelAt(byte[] frame, int frameWidth, int x, int y)
    {
        int offset = ((y * frameWidth) + x) * BytesPerPixel;
        return new ColorConvertSwatch(frame[offset + 2], frame[offset + 1], frame[offset], frame[offset + 3]);
    }
}
