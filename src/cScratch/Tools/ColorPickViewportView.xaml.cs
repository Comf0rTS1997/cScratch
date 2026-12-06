using System.Runtime.InteropServices.WindowsRuntime;
using cScratch.Core.Tools.Colors;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;
using Windows.System;

namespace cScratch.Tools;

/// <summary>Draws the picked image pixel-sharp and turns the pointer, wheel, keys and scroll bars into calls on the view model.</summary>
public sealed partial class ColorPickViewportView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(ColorPickPageViewModel),
        typeof(ColorPickViewportView),
        new PropertyMetadata(null, OnViewModelChanged));

    // One notch of a mouse wheel reports this much; a smooth wheel reports fractions of it.
    private const double WheelDeltaPerNotch = 120;
    private const double WheelScrollPerNotch = 48;
    private const double ScrollSmallChange = 40;
    private const int BytesPerPixel = 4;

    private byte[] frameBytes = [];
    private WriteableBitmap? frame;
    private XamlRoot? observedRoot;
    private Point panStart;
    private bool isPanning;
    private bool isSpaceDown;

    public ColorPickViewportView()
    {
        InitializeComponent();
    }

    public ColorPickPageViewModel? ViewModel
    {
        get => (ColorPickPageViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private static void OnViewModelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((ColorPickViewportView)sender).Rewire(args.OldValue as ColorPickPageViewModel, args.NewValue as ColorPickPageViewModel);
    }

    private static (int X, int Y)? ArrowDirection(VirtualKey key)
    {
        return key switch
        {
            VirtualKey.Left => (-1, 0),
            VirtualKey.Right => (1, 0),
            VirtualKey.Up => (0, -1),
            VirtualKey.Down => (0, 1),
            _ => null
        };
    }

    private static void ConfigureScrollBar(ScrollBar bar, double range, double viewportSize, double value)
    {
        bar.Visibility = range > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (range <= 0)
        {
            return;
        }

        // The maximum goes in before the value, because a scroll bar clamps the value to the range it has at that moment.
        bar.Minimum = 0;
        bar.Maximum = range;
        bar.ViewportSize = viewportSize;
        bar.LargeChange = viewportSize;
        bar.SmallChange = ScrollSmallChange;
        bar.Value = value;
    }

    private void Rewire(ColorPickPageViewModel? oldViewModel, ColorPickPageViewModel? newViewModel)
    {
        if (oldViewModel is not null)
        {
            oldViewModel.ViewChanged -= OnViewChanged;
        }

        if (newViewModel is null)
        {
            return;
        }

        newViewModel.ViewChanged += OnViewChanged;
        ReportViewport();
        RenderGuarded();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        observedRoot = XamlRoot;
        if (observedRoot is not null)
        {
            observedRoot.Changed += OnXamlRootChanged;
        }

        ReportViewport();
        RenderGuarded();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (observedRoot is not null)
        {
            observedRoot.Changed -= OnXamlRootChanged;
            observedRoot = null;
        }
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        // The display scale may have changed, which changes how many device pixels the image needs.
        ReportViewport();
    }

    private void OnSurfaceSizeChanged(object sender, SizeChangedEventArgs e)
    {
        ReportViewport();
    }

    private void ReportViewport()
    {
        double scale = XamlRoot?.RasterizationScale ?? 1;
        ViewModel?.SetViewport(Surface.ActualWidth, Surface.ActualHeight, scale);
    }

    private void OnViewChanged(object? sender, EventArgs e)
    {
        RenderGuarded();
    }

    private void RenderGuarded()
    {
        ViewModel?.RunGuarded(Render);
    }

    private void Render()
    {
        ColorPickPageViewModel? viewModel = ViewModel;
        ColorPickBitmap? bitmap = viewModel?.Bitmap;
        if (viewModel is null || bitmap is null)
        {
            ClearFrame();
            return;
        }

        (int width, int height) = ColorPickRenderer.FrameSize(viewModel.Viewport, viewModel.PixelsPerDip);
        if (width < 1 || height < 1)
        {
            ClearFrame();
            return;
        }

        WriteableBitmap target = EnsureFrame(width, height);
        int length = width * height * BytesPerPixel;
        ColorPickRenderer.Render(bitmap, viewModel.Viewport, viewModel.ViewState, viewModel.PickedPixel, viewModel.PixelsPerDip, frameBytes);
        frameBytes.CopyTo(0, target.PixelBuffer, 0, length);
        target.Invalidate();

        // Sized to whole device pixels, so the picture is never stretched and stays sharp.
        FrameImage.Width = width / viewModel.PixelsPerDip;
        FrameImage.Height = height / viewModel.PixelsPerDip;
        UpdateScrollBars(viewModel.Viewport, viewModel.ViewState);
    }

    private void UpdateScrollBars(ColorPickViewport viewport, ColorPickViewportState state)
    {
        ConfigureScrollBar(HorizontalBar, viewport.ScrollRangeX(state.Zoom), viewport.Width, state.ScrollX);
        ConfigureScrollBar(VerticalBar, viewport.ScrollRangeY(state.Zoom), viewport.Height, state.ScrollY);
    }

    private WriteableBitmap EnsureFrame(int width, int height)
    {
        int length = width * height * BytesPerPixel;
        if (frameBytes.Length < length)
        {
            frameBytes = new byte[length];
        }

        if (frame is null || frame.PixelWidth != width || frame.PixelHeight != height)
        {
            frame = new WriteableBitmap(width, height);
            FrameImage.Source = frame;
        }

        return frame;
    }

    private void ClearFrame()
    {
        frame = null;
        frameBytes = [];
        FrameImage.Source = null;
        HorizontalBar.Visibility = Visibility.Collapsed;
        VerticalBar.Visibility = Visibility.Collapsed;
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        Point position = e.GetCurrentPoint(Surface).Position;
        if (isPanning)
        {
            ViewModel?.PanBy(panStart.X - position.X, panStart.Y - position.Y);
            panStart = position;
            return;
        }

        ViewModel?.Hover(position.X, position.Y);
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        // A captured pointer also leaves the surface while panning, and panning goes on.
        if (!isPanning)
        {
            ViewModel?.HoverEnded();
        }
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(Surface);
        PointerPointProperties properties = point.Properties;
        Focus(FocusState.Pointer);
        if (properties.IsMiddleButtonPressed || (properties.IsLeftButtonPressed && isSpaceDown))
        {
            BeginPan(e, point.Position);
            return;
        }

        if (properties.IsLeftButtonPressed)
        {
            ViewModel?.Pick(point.Position.X, point.Position.Y);
            e.Handled = true;
        }
    }

    private void BeginPan(PointerRoutedEventArgs e, Point position)
    {
        if (!Surface.CapturePointer(e.Pointer))
        {
            return;
        }

        isPanning = true;
        panStart = position;
        Surface.ShowPanCursor(true);
        e.Handled = true;
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (isPanning)
        {
            Surface.ReleasePointerCapture(e.Pointer);
            e.Handled = true;
        }
    }

    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        isPanning = false;
        Surface.ShowPanCursor(false);
    }

    private void OnPointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(Surface);
        double notches = point.Properties.MouseWheelDelta / WheelDeltaPerNotch;
        bool isShifted = e.KeyModifiers.HasFlag(VirtualKeyModifiers.Shift);
        if (e.KeyModifiers.HasFlag(VirtualKeyModifiers.Control))
        {
            ViewModel?.ZoomAt(notches, point.Position.X, point.Position.Y);
        }
        else if (point.Properties.IsHorizontalMouseWheel)
        {
            ViewModel?.PanBy(notches * WheelScrollPerNotch, 0);
        }
        else if (isShifted)
        {
            ViewModel?.PanBy(-notches * WheelScrollPerNotch, 0);
        }
        else
        {
            ViewModel?.PanBy(0, -notches * WheelScrollPerNotch);
        }

        // Handled either way, so the wheel never scrolls the workbench page under the image.
        e.Handled = true;
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Space)
        {
            isSpaceDown = true;
            e.Handled = true;
            return;
        }

        if (ArrowDirection(e.Key) is { } direction)
        {
            ViewModel?.MovePick(direction.X, direction.Y);

            // Handled, because the arrow keys would scroll the workbench page otherwise.
            e.Handled = true;
        }
    }

    private void OnKeyUp(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Space)
        {
            isSpaceDown = false;
            e.Handled = true;
        }
    }

    private void OnLostFocus(object sender, RoutedEventArgs e)
    {
        isSpaceDown = false;
    }

    private void OnHorizontalScroll(object sender, ScrollEventArgs e)
    {
        if (ViewModel is { } viewModel)
        {
            viewModel.ScrollTo(e.NewValue, viewModel.ViewState.ScrollY);
        }
    }

    private void OnVerticalScroll(object sender, ScrollEventArgs e)
    {
        if (ViewModel is { } viewModel)
        {
            viewModel.ScrollTo(viewModel.ViewState.ScrollX, e.NewValue);
        }
    }
}
