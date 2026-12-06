using System.Globalization;
using cScratch.Core.Tools.Colors;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Tools;

public sealed partial class ColorPickPageViewModel
{
    private const string ZoomFormat = "{0:0.#}%";
    private const double PercentPerZoom = 100;
    private const double CenterFactor = 0.5;

    private ColorPickBitmap? bitmap;
    private ColorPickViewport viewport;
    private ColorPickViewportState viewState;
    private ColorPickPixel? pickedPixel;
    private ColorPickPixel? hoveredPixel;
    private (double X, double Y)? pointer;
    private double viewportWidth;
    private double viewportHeight;
    private double pixelsPerDip = 1;
    private bool isFitted;

    /// <summary>Raised when something the viewport draws changed: the image, the zoom, the scroll, the size or the picked pixel.</summary>
    public event EventHandler? ViewChanged;

    public ColorPickBitmap? Bitmap => bitmap;

    public ColorPickViewport Viewport => viewport;

    public ColorPickViewportState ViewState => viewState;

    public ColorPickPixel? PickedPixel => pickedPixel;

    /// <summary>Device pixels per device-independent pixel, for drawing the image sharp on the screen.</summary>
    public double PixelsPerDip => pixelsPerDip;

    /// <summary>Takes the size of the area the image is drawn in and the display scale; called whenever either changes.</summary>
    public void SetViewport(double width, double height, double scale)
    {
        RunGuarded(() =>
        {
            // The window reports its size and scale often, and most reports repeat what is known.
            double newScale = scale > 0 ? scale : pixelsPerDip;
            if (width == viewportWidth && height == viewportHeight && newScale == pixelsPerDip)
            {
                return;
            }

            viewportWidth = width;
            viewportHeight = height;
            pixelsPerDip = newScale;
            if (bitmap is null)
            {
                return;
            }

            UpdateViewport(bitmap);
            RefreshHover();
            RaiseViewChanged();
        });
    }

    /// <summary>Zooms by notches of the mouse wheel, keeping the image point under the anchor where it is.</summary>
    public void ZoomAt(double notches, double anchorX, double anchorY)
    {
        RunGuarded(() => ChangeView(viewport.ZoomAround(viewState, ColorPickViewport.ZoomedBy(viewState.Zoom, notches), anchorX, anchorY)));
    }

    public void PanBy(double deltaX, double deltaY)
    {
        RunGuarded(() => ChangeView(viewport.PanBy(viewState, deltaX, deltaY)));
    }

    /// <summary>Scrolls to the offsets, which a scroll bar reports in device-independent pixels.</summary>
    public void ScrollTo(double scrollX, double scrollY)
    {
        RunGuarded(() => ChangeView(viewport.ScrollTo(viewState, scrollX, scrollY)));
    }

    /// <summary>Reads the pixel under the pointer, which is a position inside the area the image is drawn in.</summary>
    public void Hover(double x, double y)
    {
        pointer = (x, y);
        RunGuarded(RefreshHover);
    }

    public void HoverEnded()
    {
        pointer = null;
        hoveredPixel = null;
        HoverText = string.Empty;
    }

    /// <summary>Picks the pixel at the position; a position outside the image picks nothing.</summary>
    public void Pick(double x, double y)
    {
        RunGuarded(() =>
        {
            if (bitmap is null || !viewport.TryGetPixel(viewState, x, y, out ColorPickPixel pixel))
            {
                return;
            }

            PickPixel(pixel, bitmap);
            RaiseViewChanged();
        });
    }

    /// <summary>Moves the picked pixel, or picks the one at the center of the view when none is picked yet, and keeps it in view.</summary>
    public void MovePick(int deltaX, int deltaY)
    {
        RunGuarded(() =>
        {
            if (bitmap is null)
            {
                return;
            }

            ColorPickPixel next = pickedPixel is { } current
                ? new ColorPickPixel(Math.Clamp(current.X + deltaX, 0, bitmap.Width - 1), Math.Clamp(current.Y + deltaY, 0, bitmap.Height - 1))
                : viewport.NearestPixel(viewState, viewport.Width * CenterFactor, viewport.Height * CenterFactor);
            PickPixel(next, bitmap);
            ColorPickViewportState revealed = viewport.ScrollIntoView(viewState, next);
            if (revealed != viewState)
            {
                viewState = revealed;
                isFitted = false;
                RefreshHover();
            }

            RaiseViewChanged();
        });
    }

    [RelayCommand]
    private void ZoomIn()
    {
        ZoomAt(1, viewport.Width * CenterFactor, viewport.Height * CenterFactor);
    }

    [RelayCommand]
    private void ZoomOut()
    {
        ZoomAt(-1, viewport.Width * CenterFactor, viewport.Height * CenterFactor);
    }

    [RelayCommand]
    private void Fit()
    {
        RunGuarded(() =>
        {
            if (bitmap is null)
            {
                return;
            }

            isFitted = true;
            UpdateViewport(bitmap);
            RefreshHover();
            RaiseViewChanged();
        });
    }

    [RelayCommand]
    private void ActualSize()
    {
        RunGuarded(() => ChangeView(viewport.ZoomAround(viewState, ColorPickViewport.ActualSizeZoom, viewport.Width * CenterFactor, viewport.Height * CenterFactor)));
    }

    private void RaiseViewChanged()
    {
        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ShowBitmap(ColorPickBitmap decoded)
    {
        bitmap = decoded;
        HasBitmap = true;
        isFitted = true;
        UpdateViewport(decoded);
        RefreshHover();
        RaiseViewChanged();
    }

    private void UpdateViewport(ColorPickBitmap source)
    {
        viewport = new ColorPickViewport(viewportWidth, viewportHeight, source.Width, source.Height);
        viewState = isFitted ? viewport.Fit() : viewport.Clamp(viewState);
        UpdateZoomText();
    }

    private void UpdateZoomText()
    {
        ZoomText = string.Format(CultureInfo.CurrentCulture, ZoomFormat, viewState.Zoom * PercentPerZoom);
    }

    private void ChangeView(ColorPickViewportState next)
    {
        if (bitmap is null || next == viewState)
        {
            return;
        }

        viewState = next;
        isFitted = false;
        UpdateZoomText();
        RefreshHover();
        RaiseViewChanged();
    }

    /// <summary>Reads the pixel under the last pointer position again, because zooming and scrolling move the image under a still pointer.</summary>
    private void RefreshHover()
    {
        if (bitmap is null || pointer is not { } position)
        {
            return;
        }

        if (!viewport.TryGetPixel(viewState, position.X, position.Y, out ColorPickPixel pixel))
        {
            hoveredPixel = null;
            HoverText = string.Empty;
            return;
        }

        if (hoveredPixel == pixel)
        {
            return;
        }

        hoveredPixel = pixel;
        HoverText = ColorPickReadout.Describe(pixel, bitmap.GetPixel(pixel.X, pixel.Y));
    }
}
