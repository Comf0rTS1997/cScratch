namespace cScratch.Core.Tools.Colors;

/// <summary>A viewport showing an image, with the zoom, scroll and pointer math for it; the origin is the image's top-left corner in viewport coordinates.</summary>
public readonly record struct ColorPickViewport(double Width, double Height, int ImageWidth, int ImageHeight)
{
    /// <summary>The zoom at which one image pixel is one device-independent pixel wide.</summary>
    public const double ActualSizeZoom = 1;

    /// <summary>The largest zoom shows an image pixel at least this many device-independent pixels wide, far above a few hundred percent, so every pixel can be hit on its own.</summary>
    public const double MinimumMaxPixelSize = 48;

    /// <summary>The smallest zoom, so a huge image cannot shrink to nothing.</summary>
    public const double AbsoluteMinZoom = 0.01;

    /// <summary>How much one step of the zoom buttons or one notch of the mouse wheel scales the zoom.</summary>
    public const double ZoomStepFactor = 1.5;

    /// <summary>The pixel grid is drawn once an image pixel is at least this many device-independent pixels wide.</summary>
    public const double GridMinimumPixelSize = 8;

    private bool HasImage => ImageWidth > 0 && ImageHeight > 0;

    /// <summary>The zoom that shows the whole image, which is above 100 percent for a small image.</summary>
    public double FitZoom
    {
        get
        {
            if (!HasImage)
            {
                return 0;
            }

            double fit = Math.Min(Width / ImageWidth, Height / ImageHeight);
            return double.IsFinite(fit) && fit > 0 ? fit : 0;
        }
    }

    /// <summary>The smaller of fit and actual size, so the whole image can always be seen, but never below the floor.</summary>
    public double MinZoom => Math.Max(Math.Min(FitZoom, ActualSizeZoom), AbsoluteMinZoom);

    /// <summary>At least the per-pixel minimum, and never below fit, so Fit is always reachable for a small image.</summary>
    public double MaxZoom => Math.Max(MinimumMaxPixelSize, FitZoom);

    public static bool ShowsGrid(double zoom)
    {
        return zoom >= GridMinimumPixelSize;
    }

    /// <summary>Scales the zoom by one step per notch, where a fraction of a notch scales it by a fraction of a step.</summary>
    public static double ZoomedBy(double zoom, double notches)
    {
        return zoom * Math.Pow(ZoomStepFactor, notches);
    }

    /// <summary>The image pixel under a position along one axis, or -1 when the position is outside the image.</summary>
    public static int SourceIndex(double position, double origin, double zoom, int length)
    {
        double index = (position - origin) / zoom;

        // Written so that NaN, which compares false to everything, also ends up outside.
        if (!(index >= 0 && index < length))
        {
            return -1;
        }

        // The index is not negative, so truncating is flooring.
        return Math.Min((int)index, length - 1);
    }

    public double ClampZoom(double zoom)
    {
        return Math.Clamp(double.IsFinite(zoom) ? zoom : ActualSizeZoom, MinZoom, MaxZoom);
    }

    public double ScrollRangeX(double zoom)
    {
        return Math.Max(0, (ImageWidth * zoom) - Width);
    }

    public double ScrollRangeY(double zoom)
    {
        return Math.Max(0, (ImageHeight * zoom) - Height);
    }

    /// <summary>Where the image's left edge sits in the viewport; an image narrower than the viewport is centered.</summary>
    public double OriginX(ColorPickViewportState state)
    {
        return Origin(state.ScrollX, ImageWidth * state.Zoom, Width);
    }

    public double OriginY(ColorPickViewportState state)
    {
        return Origin(state.ScrollY, ImageHeight * state.Zoom, Height);
    }

    /// <summary>Shows the whole image, centered.</summary>
    public ColorPickViewportState Fit()
    {
        return Clamp(new ColorPickViewportState(FitZoom, 0, 0));
    }

    /// <summary>Brings the zoom into its limits and the scroll offsets into the scrollable range.</summary>
    public ColorPickViewportState Clamp(ColorPickViewportState state)
    {
        double zoom = ClampZoom(state.Zoom);
        double scrollX = Math.Clamp(Finite(state.ScrollX), 0, ScrollRangeX(zoom));
        double scrollY = Math.Clamp(Finite(state.ScrollY), 0, ScrollRangeY(zoom));
        return new ColorPickViewportState(zoom, scrollX, scrollY);
    }

    /// <summary>Changes the zoom so the image point under the anchor stays under it, as far as the image edges allow.</summary>
    public ColorPickViewportState ZoomAround(ColorPickViewportState state, double zoom, double anchorX, double anchorY)
    {
        ColorPickViewportState current = Clamp(state);
        double newZoom = ClampZoom(zoom);
        double anchoredX = Finite(anchorX);
        double anchoredY = Finite(anchorY);
        double imageX = (anchoredX - OriginX(current)) / current.Zoom;
        double imageY = (anchoredY - OriginY(current)) / current.Zoom;
        return Clamp(new ColorPickViewportState(newZoom, (imageX * newZoom) - anchoredX, (imageY * newZoom) - anchoredY));
    }

    public ColorPickViewportState PanBy(ColorPickViewportState state, double deltaX, double deltaY)
    {
        ColorPickViewportState current = Clamp(state);
        return Clamp(current with { ScrollX = current.ScrollX + Finite(deltaX), ScrollY = current.ScrollY + Finite(deltaY) });
    }

    public ColorPickViewportState ScrollTo(ColorPickViewportState state, double scrollX, double scrollY)
    {
        return Clamp(state with { ScrollX = scrollX, ScrollY = scrollY });
    }

    /// <summary>Returns false when the position, in viewport coordinates, is outside the image.</summary>
    public bool TryGetPixel(ColorPickViewportState state, double x, double y, out ColorPickPixel pixel)
    {
        ColorPickViewportState current = Clamp(state);
        int column = SourceIndex(x, OriginX(current), current.Zoom, ImageWidth);
        int row = SourceIndex(y, OriginY(current), current.Zoom, ImageHeight);
        if (column < 0 || row < 0)
        {
            pixel = default;
            return false;
        }

        pixel = new ColorPickPixel(column, row);
        return true;
    }

    /// <summary>The pixel under the position, or the nearest pixel of the image when the position is outside it.</summary>
    public ColorPickPixel NearestPixel(ColorPickViewportState state, double x, double y)
    {
        ColorPickViewportState current = Clamp(state);
        int column = Nearest((Finite(x) - OriginX(current)) / current.Zoom, ImageWidth);
        int row = Nearest((Finite(y) - OriginY(current)) / current.Zoom, ImageHeight);
        return new ColorPickPixel(column, row);
    }

    /// <summary>Scrolls as little as needed to show the whole pixel, or its top-left part when the pixel is larger than the viewport.</summary>
    public ColorPickViewportState ScrollIntoView(ColorPickViewportState state, ColorPickPixel pixel)
    {
        ColorPickViewportState current = Clamp(state);
        double scrollX = Reveal(current.ScrollX, pixel.X * current.Zoom, (pixel.X + 1) * current.Zoom, Width);
        double scrollY = Reveal(current.ScrollY, pixel.Y * current.Zoom, (pixel.Y + 1) * current.Zoom, Height);
        return Clamp(current with { ScrollX = scrollX, ScrollY = scrollY });
    }

    private static double Origin(double scroll, double scaledLength, double viewportLength)
    {
        if (scaledLength < viewportLength)
        {
            return (viewportLength - scaledLength) / 2;
        }

        return -Math.Clamp(Finite(scroll), 0, scaledLength - viewportLength);
    }

    private static double Finite(double value)
    {
        return double.IsFinite(value) ? value : 0;
    }

    private static int Nearest(double index, int length)
    {
        return (int)Math.Clamp(Math.Floor(index), 0, length - 1);
    }

    private static double Reveal(double scroll, double near, double far, double viewportLength)
    {
        double result = scroll;
        if (far > result + viewportLength)
        {
            result = far - viewportLength;
        }

        // Last, so a pixel larger than the viewport ends up aligned to its near edge.
        if (near < result)
        {
            result = near;
        }

        return result;
    }
}
