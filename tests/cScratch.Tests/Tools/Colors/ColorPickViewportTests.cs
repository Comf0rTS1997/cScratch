using cScratch.Core.Tools.Colors;

namespace cScratch.Tests.Tools.Colors;

public sealed class ColorPickViewportTests
{
    private const double Tolerance = 1e-9;

    private static readonly ColorPickViewport Wide = new(400, 300, 1000, 800);

    public static TheoryData<double, double, double> ExactStates => new()
    {
        { 0.5, 0, 0 },
        { 0.5, 12.25, 40.5 },
        { 1, 0, 0 },
        { 1, 100, 33 },
        { 2, 7.75, 0.25 },
        { 4, 321.5, 1024 },
        { 8, 99.125, 2000.5 },
        { 48, 4096, 8192 }
    };

    public static TheoryData<double, double, double> AnyStates => new()
    {
        { 0.4, 0, 0 },
        { 1.5, 33.3, 12.7 },
        { 3.3333, 500.01, 311.77 },
        { 7.123, 1234.5678, 2345.6789 },
        { 13.37, 3000.25, 1000.75 },
        { 47.9, 40000, 30000 }
    };

    [Fact]
    public void FitZoom_UsesTheTighterSide()
    {
        Assert.Equal(0.375, new ColorPickViewport(400, 300, 1000, 800).FitZoom, Tolerance);
        Assert.Equal(0.2, new ColorPickViewport(400, 300, 2000, 1000).FitZoom, Tolerance);
    }

    [Fact]
    public void FitZoom_SmallImage_UpscalesToFillTheViewport()
    {
        Assert.Equal(75, new ColorPickViewport(300, 300, 4, 4).FitZoom, Tolerance);
    }

    [Fact]
    public void FitZoom_NoImageOrNoViewport_IsZero()
    {
        Assert.Equal(0, default(ColorPickViewport).FitZoom);
        Assert.Equal(0, new ColorPickViewport(0, 0, 10, 10).FitZoom);
        Assert.Equal(0, new ColorPickViewport(double.NaN, 100, 10, 10).FitZoom);
    }

    [Fact]
    public void MinZoom_IsTheSmallerOfFitAndActualSize()
    {
        Assert.Equal(0.375, Wide.MinZoom, Tolerance);
        Assert.Equal(ColorPickViewport.ActualSizeZoom, new ColorPickViewport(400, 300, 10, 10).MinZoom, Tolerance);
    }

    [Fact]
    public void MinZoom_HugeImage_StopsAtTheFloor()
    {
        ColorPickViewport strip = new(400, 300, 1, 40_000_000);

        Assert.Equal(ColorPickViewport.AbsoluteMinZoom, strip.MinZoom, Tolerance);
        Assert.Equal(ColorPickViewport.AbsoluteMinZoom, strip.ClampZoom(strip.FitZoom), Tolerance);
    }

    [Theory]
    [InlineData(400, 300, 1000, 800)]
    [InlineData(400, 300, 3, 3)]
    [InlineData(100, 100, 8000, 6000)]
    [InlineData(1200, 900, 1, 1)]
    public void MaxZoom_ShowsEachPixelAtLeastTheMinimumSizeAndAFewHundredPercent(double width, double height, int imageWidth, int imageHeight)
    {
        ColorPickViewport viewport = new(width, height, imageWidth, imageHeight);

        Assert.True(viewport.MaxZoom >= ColorPickViewport.MinimumMaxPixelSize);
        Assert.True(viewport.MaxZoom >= 4);
        Assert.True(viewport.MaxZoom >= viewport.FitZoom);
        Assert.Equal(viewport.MaxZoom, viewport.ClampZoom(viewport.MaxZoom * 10), Tolerance);
    }

    [Fact]
    public void ClampZoom_StaysWithinTheLimits()
    {
        Assert.Equal(Wide.MinZoom, Wide.ClampZoom(0.0001), Tolerance);
        Assert.Equal(Wide.MaxZoom, Wide.ClampZoom(1e9), Tolerance);
        Assert.Equal(2, Wide.ClampZoom(2), Tolerance);
    }

    [Fact]
    public void ClampZoom_NotANumber_FallsBackToActualSize()
    {
        Assert.Equal(1, Wide.ClampZoom(double.NaN), Tolerance);
        Assert.Equal(1, Wide.ClampZoom(double.PositiveInfinity), Tolerance);
    }

    [Fact]
    public void Fit_ShowsTheWholeImageCentered()
    {
        ColorPickViewport viewport = new(400, 300, 100, 100);

        ColorPickViewportState state = viewport.Fit();

        Assert.Equal(3, state.Zoom, Tolerance);
        Assert.Equal(0, state.ScrollX);
        Assert.Equal(0, state.ScrollY);
        Assert.Equal(50, viewport.OriginX(state), Tolerance);
        Assert.Equal(0, viewport.OriginY(state), Tolerance);
    }

    [Fact]
    public void Clamp_KeepsTheScrollInsideTheImage()
    {
        ColorPickViewportState state = Wide.Clamp(new ColorPickViewportState(2, 1e9, -50));

        Assert.Equal((1000 * 2) - 400, state.ScrollX, Tolerance);
        Assert.Equal(0, state.ScrollY);
    }

    [Fact]
    public void Clamp_ImageSmallerThanTheViewport_HasNoScroll()
    {
        ColorPickViewport viewport = new(400, 300, 10, 10);

        ColorPickViewportState state = viewport.Clamp(new ColorPickViewportState(1, 25, 25));

        Assert.Equal(0, state.ScrollX);
        Assert.Equal(0, state.ScrollY);
        Assert.Equal(195, viewport.OriginX(state), Tolerance);
        Assert.Equal(145, viewport.OriginY(state), Tolerance);
    }

    [Theory]
    [MemberData(nameof(AnyStates))]
    [MemberData(nameof(ExactStates))]
    public void TryGetPixel_PixelCenter_IsThatPixel(double zoom, double scrollX, double scrollY)
    {
        ColorPickViewportState state = Wide.Clamp(new ColorPickViewportState(zoom, scrollX, scrollY));
        double originX = Wide.OriginX(state);
        double originY = Wide.OriginY(state);

        foreach (ColorPickPixel expected in VisiblePixels(state, originX, originY))
        {
            double x = originX + ((expected.X + 0.5) * state.Zoom);
            double y = originY + ((expected.Y + 0.5) * state.Zoom);

            Assert.True(Wide.TryGetPixel(state, x, y, out ColorPickPixel actual));
            Assert.Equal(expected, actual);
        }
    }

    [Theory]
    [MemberData(nameof(ExactStates))]
    public void TryGetPixel_Edges_BelongToThePixelThatStartsThere(double zoom, double scrollX, double scrollY)
    {
        ColorPickViewportState state = Wide.Clamp(new ColorPickViewportState(zoom, scrollX, scrollY));
        double originX = Wide.OriginX(state);
        double originY = Wide.OriginY(state);

        foreach (ColorPickPixel expected in VisiblePixels(state, originX, originY))
        {
            double left = originX + (expected.X * state.Zoom);
            double top = originY + (expected.Y * state.Zoom);

            Assert.True(Wide.TryGetPixel(state, left, top, out ColorPickPixel atStart));
            Assert.Equal(expected, atStart);

            double justBeforeEnd = originX + ((expected.X + 1) * state.Zoom) - 1e-6;
            Assert.True(Wide.TryGetPixel(state, justBeforeEnd, top, out ColorPickPixel atEnd));
            Assert.Equal(expected, atEnd);
        }
    }

    [Fact]
    public void TryGetPixel_FractionalScroll_FloorsTheImagePosition()
    {
        ColorPickViewportState state = new(4, 10.5, 0);

        // The image position is (3 + 10.5) / 4 = 3.375, which is inside pixel 3.
        Assert.True(Wide.TryGetPixel(state, 3, 2, out ColorPickPixel pixel));
        Assert.Equal(new ColorPickPixel(3, 0), pixel);

        // The image position is (5.5 + 10.5) / 4 = 4, which is the start of pixel 4.
        Assert.True(Wide.TryGetPixel(state, 5.5, 2, out pixel));
        Assert.Equal(new ColorPickPixel(4, 0), pixel);
    }

    [Fact]
    public void TryGetPixel_OutsideTheImage_PicksNothing()
    {
        ColorPickViewport viewport = new(400, 300, 10, 10);
        ColorPickViewportState state = viewport.Fit();
        double left = viewport.OriginX(state);
        double top = viewport.OriginY(state);
        double right = left + (10 * state.Zoom);
        double bottom = top + (10 * state.Zoom);

        Assert.False(viewport.TryGetPixel(state, left - 0.001, top + 1, out _));
        Assert.False(viewport.TryGetPixel(state, right, top + 1, out _));
        Assert.False(viewport.TryGetPixel(state, left + 1, top - 0.001, out _));
        Assert.False(viewport.TryGetPixel(state, left + 1, bottom, out _));
        Assert.False(viewport.TryGetPixel(state, double.NaN, top + 1, out _));
        Assert.True(viewport.TryGetPixel(state, right - 0.001, bottom - 0.001, out ColorPickPixel last));
        Assert.Equal(new ColorPickPixel(9, 9), last);
    }

    [Fact]
    public void NearestPixel_OutsideTheImage_ClampsToTheEdge()
    {
        ColorPickViewport viewport = new(400, 300, 10, 10);
        ColorPickViewportState state = viewport.Fit();

        Assert.Equal(new ColorPickPixel(0, 0), viewport.NearestPixel(state, -500, -500));
        Assert.Equal(new ColorPickPixel(9, 9), viewport.NearestPixel(state, 5000, 5000));
        Assert.Equal(new ColorPickPixel(0, 0), viewport.NearestPixel(state, double.NaN, double.NaN));
    }

    [Theory]
    [InlineData(2, 300, 200, 120, 90, 5)]
    [InlineData(2, 300, 200, 399, 299, 12)]
    [InlineData(1, 100, 100, 0, 0, 3)]
    [InlineData(10, 2800, 2000, 200, 150, 0.8)]
    [InlineData(10, 2000, 1500, 17, 233, 48)]
    [InlineData(0.5, 0, 0, 200, 150, 1)]
    public void ZoomAround_KeepsTheImagePointUnderTheAnchor(double zoom, double scrollX, double scrollY, double anchorX, double anchorY, double newZoom)
    {
        ColorPickViewportState before = Wide.Clamp(new ColorPickViewportState(zoom, scrollX, scrollY));
        double imageX = (anchorX - Wide.OriginX(before)) / before.Zoom;
        double imageY = (anchorY - Wide.OriginY(before)) / before.Zoom;

        ColorPickViewportState after = Wide.ZoomAround(before, newZoom, anchorX, anchorY);

        Assert.Equal(newZoom, after.Zoom, Tolerance);
        Assert.Equal(imageX, (anchorX - Wide.OriginX(after)) / after.Zoom, 1e-6);
        Assert.Equal(imageY, (anchorY - Wide.OriginY(after)) / after.Zoom, 1e-6);
    }

    [Fact]
    public void ZoomAround_BeyondTheLimits_ClampsTheZoom()
    {
        ColorPickViewportState state = Wide.Fit();

        Assert.Equal(Wide.MaxZoom, Wide.ZoomAround(state, 1e9, 200, 150).Zoom, Tolerance);
        Assert.Equal(Wide.MinZoom, Wide.ZoomAround(state, 1e-9, 200, 150).Zoom, Tolerance);
    }

    [Fact]
    public void ZoomAround_ImageEdge_CannotScrollPastIt()
    {
        ColorPickViewportState state = Wide.Fit();

        // Zooming in at the top-left corner of the viewport cannot reveal space before the image's own corner.
        ColorPickViewportState zoomed = Wide.ZoomAround(state, 4, 0, 0);

        Assert.Equal(0, zoomed.ScrollX, Tolerance);
        Assert.Equal(0, zoomed.ScrollY, Tolerance);
    }

    [Fact]
    public void ZoomAround_MaxZoom_MakesEveryPixelAtLeastTheMinimumSize()
    {
        ColorPickViewportState state = Wide.ZoomAround(Wide.Fit(), 1e9, 205, 155);

        Assert.True(state.Zoom >= ColorPickViewport.MinimumMaxPixelSize);
        Assert.True(Wide.TryGetPixel(state, 205, 155, out ColorPickPixel center));
        Assert.True(Wide.TryGetPixel(state, 205 + state.Zoom, 155, out ColorPickPixel right));
        Assert.True(Wide.TryGetPixel(state, 205, 155 + state.Zoom, out ColorPickPixel below));
        Assert.Equal(center.X + 1, right.X);
        Assert.Equal(center.Y + 1, below.Y);
    }

    [Fact]
    public void PanBy_MovesTheScrollAndStopsAtTheEdges()
    {
        ColorPickViewportState state = new(2, 100, 100);

        ColorPickViewportState moved = Wide.PanBy(state, 25, -30);
        ColorPickViewportState pinned = Wide.PanBy(state, -1e9, 1e9);

        Assert.Equal(125, moved.ScrollX, Tolerance);
        Assert.Equal(70, moved.ScrollY, Tolerance);
        Assert.Equal(0, pinned.ScrollX);
        Assert.Equal((800 * 2) - 300, pinned.ScrollY, Tolerance);
    }

    [Fact]
    public void ScrollTo_ClampsTheOffsets()
    {
        ColorPickViewportState state = Wide.ScrollTo(new ColorPickViewportState(2, 0, 0), 1e9, -1e9);

        Assert.Equal((1000 * 2) - 400, state.ScrollX, Tolerance);
        Assert.Equal(0, state.ScrollY);
    }

    [Fact]
    public void ScrollIntoView_PixelAlreadyVisible_ChangesNothing()
    {
        ColorPickViewportState state = new(10, 100, 100);

        // Pixel 15, 12 spans 150-160 by 120-130, inside the visible 100-500 by 100-400.
        Assert.Equal(state, Wide.ScrollIntoView(state, new ColorPickPixel(15, 12)));
    }

    [Fact]
    public void ScrollIntoView_PixelBeyondTheRightAndBottom_AlignsItsFarEdges()
    {
        ColorPickViewportState state = new(10, 0, 0);

        ColorPickViewportState moved = Wide.ScrollIntoView(state, new ColorPickPixel(60, 45));

        Assert.Equal(((60 + 1) * 10) - 400, moved.ScrollX, Tolerance);
        Assert.Equal(((45 + 1) * 10) - 300, moved.ScrollY, Tolerance);
    }

    [Fact]
    public void ScrollIntoView_PixelBeforeTheLeftAndTop_AlignsItsNearEdges()
    {
        ColorPickViewportState state = new(10, 600, 500);

        ColorPickViewportState moved = Wide.ScrollIntoView(state, new ColorPickPixel(10, 7));

        Assert.Equal(100, moved.ScrollX, Tolerance);
        Assert.Equal(70, moved.ScrollY, Tolerance);
    }

    [Fact]
    public void ScrollIntoView_PixelLargerThanTheViewport_AlignsItsTopLeft()
    {
        ColorPickViewport viewport = new(40, 30, 100, 100);
        ColorPickViewportState state = new(48, 0, 0);

        ColorPickViewportState moved = viewport.ScrollIntoView(state, new ColorPickPixel(5, 3));

        Assert.Equal(5 * 48, moved.ScrollX, Tolerance);
        Assert.Equal(3 * 48, moved.ScrollY, Tolerance);
    }

    [Fact]
    public void ScrollIntoView_ImageSmallerThanTheViewport_StaysPut()
    {
        ColorPickViewport viewport = new(400, 300, 10, 10);
        ColorPickViewportState state = viewport.Fit();

        Assert.Equal(state, viewport.ScrollIntoView(state, new ColorPickPixel(9, 9)));
    }

    [Fact]
    public void ScrollIntoView_ThenGetPixel_KeepsThePixelInView()
    {
        ColorPickViewportState state = new(20, 0, 0);
        ColorPickPixel target = new(33, 29);

        ColorPickViewportState moved = Wide.ScrollIntoView(state, target);

        double x = Wide.OriginX(moved) + ((target.X + 0.5) * moved.Zoom);
        double y = Wide.OriginY(moved) + ((target.Y + 0.5) * moved.Zoom);
        Assert.InRange(x, 0, Wide.Width);
        Assert.InRange(y, 0, Wide.Height);
        Assert.True(Wide.TryGetPixel(moved, x, y, out ColorPickPixel found));
        Assert.Equal(target, found);
    }

    [Theory]
    [InlineData(7.99, false)]
    [InlineData(8, true)]
    [InlineData(48, true)]
    [InlineData(0.5, false)]
    public void ShowsGrid_AppearsOnceAPixelIsBigEnough(double zoom, bool expected)
    {
        Assert.Equal(expected, ColorPickViewport.ShowsGrid(zoom));
    }

    [Fact]
    public void ZoomedBy_ScalesByOneStepPerNotch()
    {
        Assert.Equal(2 * ColorPickViewport.ZoomStepFactor, ColorPickViewport.ZoomedBy(2, 1), Tolerance);
        Assert.Equal(2, ColorPickViewport.ZoomedBy(2, 0), Tolerance);
        Assert.Equal(2 / ColorPickViewport.ZoomStepFactor, ColorPickViewport.ZoomedBy(2, -1), Tolerance);
        Assert.Equal(2 * Math.Sqrt(ColorPickViewport.ZoomStepFactor), ColorPickViewport.ZoomedBy(2, 0.5), Tolerance);
    }

    [Theory]
    [InlineData(0.5, 0, 0, 10, 0)]
    [InlineData(0.5, 0, 4.9, 10, 9)]
    [InlineData(0.5, 0, 5, 10, -1)]
    [InlineData(2, 5, 4.99, 10, -1)]
    [InlineData(2, 5, 5, 10, 0)]
    [InlineData(2, 5, 6.99, 10, 0)]
    [InlineData(2, 5, 7, 10, 1)]
    [InlineData(2, 0, 19.99, 10, 9)]
    [InlineData(2, 0, 20, 10, -1)]
    [InlineData(2, 0, double.NaN, 10, -1)]
    public void SourceIndex_FloorsAndRejectsPositionsOutsideTheImage(double zoom, double origin, double position, int length, int expected)
    {
        Assert.Equal(expected, ColorPickViewport.SourceIndex(position, origin, zoom, length));
    }

    private IEnumerable<ColorPickPixel> VisiblePixels(ColorPickViewportState state, double originX, double originY)
    {
        int firstX = Math.Max(0, (int)Math.Floor(-originX / state.Zoom));
        int lastX = Math.Min(Wide.ImageWidth - 1, (int)Math.Floor((Wide.Width - originX) / state.Zoom) - 1);
        int firstY = Math.Max(0, (int)Math.Floor(-originY / state.Zoom));
        int lastY = Math.Min(Wide.ImageHeight - 1, (int)Math.Floor((Wide.Height - originY) / state.Zoom) - 1);

        // A sample of the visible range keeps the test fast when the zoom is small and a thousand pixels are in view.
        int stepX = Math.Max(1, (lastX - firstX) / 20);
        int stepY = Math.Max(1, (lastY - firstY) / 20);
        for (int y = firstY; y <= lastY; y += stepY)
        {
            for (int x = firstX; x <= lastX; x += stepX)
            {
                yield return new ColorPickPixel(x, y);
            }
        }
    }
}
