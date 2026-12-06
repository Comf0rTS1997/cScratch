using cScratch.Core.Editing;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;

namespace cScratch.Editor;

public sealed partial class CanvasEditor
{
    /// <summary>Scroll distance for one wheel notch.</summary>
    private const double WheelScrollPerNotch = 48.0;

    /// <summary>Wheel delta of one notch; precision wheels report fractions of it.</summary>
    private const int WheelNotchDelta = 120;

    private const double ExtentTolerance = 0.5;
    private const double CaretMarginCells = 2;
    private const double SmallChangeRows = 3;
    private const double Half = 0.5;

    private double scrollX;
    private double scrollY;
    private double surfaceWidth;
    private double surfaceHeight;
    private double syncedHeight;
    private double syncedWidth;
    private bool isSyncingBars;
    private bool isExtentSyncQueued;
    private int wheelRemainder;

    private double ContentHeight => layoutMap.TotalHeight + extraBottomPadding;

    private double TextViewportWidth => Math.Max(0, surfaceWidth - TextLeft);

    private double MaxScrollY => Math.Max(0, ContentHeight - surfaceHeight);

    private double MaxScrollX => isWordWrapEnabled ? 0 : Math.Max(0, layoutMap.ContentWidth + TextPaddingRight - TextViewportWidth);

    private void OnSurfaceSizeChanged(object sender, SizeChangedEventArgs e)
    {
        Guard(() =>
        {
            bool widthChanged = Math.Abs(e.NewSize.Width - surfaceWidth) > ExtentTolerance;
            surfaceWidth = e.NewSize.Width;
            surfaceHeight = e.NewSize.Height;
            if (widthChanged && isWordWrapEnabled)
            {
                ResetLayoutKeepingTop();
                return;
            }

            SyncScrollBars();
            Surface.Invalidate();
        });
    }

    private void OnVerticalBarValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        Guard(() =>
        {
            if (!isSyncingBars)
            {
                SetScroll(scrollX, e.NewValue);
            }
        });
    }

    private void OnHorizontalBarValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        Guard(() =>
        {
            if (!isSyncingBars)
            {
                SetScroll(e.NewValue, scrollY);
            }
        });
    }

    private void OnSurfacePointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        Guard(() =>
        {
            Microsoft.UI.Input.PointerPointProperties properties = e.GetCurrentPoint(Surface).Properties;
            double notches = (double)properties.MouseWheelDelta / WheelNotchDelta;
            if (IsKeyDown(VirtualKey.Control))
            {
                ZoomByWheel(properties.MouseWheelDelta);
            }
            else if (properties.IsHorizontalMouseWheel)
            {
                ScrollBy(notches * WheelScrollPerNotch, 0);
            }
            else if (IsKeyDown(VirtualKey.Shift))
            {
                ScrollBy(-notches * WheelScrollPerNotch, 0);
            }
            else
            {
                ScrollBy(0, -notches * WheelScrollPerNotch);
            }

            e.Handled = true;
        });
    }

    /// <summary>Turns wheel movement into whole zoom steps.</summary>
    private void ZoomByWheel(int delta)
    {
        wheelRemainder += delta;
        int steps = wheelRemainder / WheelNotchDelta;
        if (steps == 0)
        {
            return;
        }

        wheelRemainder -= steps * WheelNotchDelta;
        ZoomFactor = EditZoom.StepBy(zoomFactor, steps);
    }

    private void ScrollBy(double deltaX, double deltaY)
    {
        SetScroll(scrollX + deltaX, scrollY + deltaY);
    }

    private void SetScroll(double x, double y)
    {
        double clampedX = Math.Clamp(x, 0, MaxScrollX);
        double clampedY = Math.Clamp(y, 0, MaxScrollY);
        if (clampedX == scrollX && clampedY == scrollY)
        {
            return;
        }

        scrollX = clampedX;
        scrollY = clampedY;
        SyncBarValues();
        Surface.Invalidate();
    }

    /// <summary>Brings the scroll bars and the scroll offsets in line with the current content and view size.</summary>
    private void SyncScrollBars()
    {
        syncedHeight = layoutMap.TotalHeight;
        syncedWidth = layoutMap.ContentWidth;
        scrollX = Math.Clamp(scrollX, 0, MaxScrollX);
        scrollY = Math.Clamp(scrollY, 0, MaxScrollY);
        isSyncingBars = true;
        try
        {
            ConfigureBar(VerticalBar, MaxScrollY, surfaceHeight, scrollY);
            ConfigureBar(HorizontalBar, MaxScrollX, TextViewportWidth, scrollX);
        }
        finally
        {
            isSyncingBars = false;
        }
    }

    private void ConfigureBar(ScrollBar bar, double maximum, double viewport, double value)
    {
        bar.Maximum = maximum;
        bar.ViewportSize = viewport;
        bar.LargeChange = viewport;
        bar.SmallChange = measurer.LineHeight * SmallChangeRows;
        bar.Value = value;
        bar.Visibility = maximum > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SyncBarValues()
    {
        isSyncingBars = true;
        try
        {
            VerticalBar.Value = scrollY;
            HorizontalBar.Value = scrollX;
        }
        finally
        {
            isSyncingBars = false;
        }
    }

    /// <summary>Syncs the scroll bars once after drawing found that the content turned out taller or wider than assumed.</summary>
    private void ScheduleExtentSync()
    {
        if (isExtentSyncQueued)
        {
            return;
        }

        isExtentSyncQueued = true;
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => Guard(() =>
        {
            isExtentSyncQueued = false;
            SyncScrollBars();
            Surface.Invalidate();
        }));
    }

    private bool IsExtentStale()
    {
        return Math.Abs(layoutMap.TotalHeight - syncedHeight) > ExtentTolerance || Math.Abs(layoutMap.ContentWidth - syncedWidth) > ExtentTolerance;
    }

    // A paragraph above the view that turns out taller or shorter would move the text under the reader, so the offset follows it.
    private void OnParagraphHeightChanged(object? sender, EditParagraphHeightChangedEventArgs e)
    {
        if (layoutMap.GetParagraphTop(e.Paragraph) + e.OldHeight <= scrollY)
        {
            scrollY = Math.Max(0, scrollY + e.NewHeight - e.OldHeight);
        }
    }

    private ScrollAnchor CaptureScrollAnchor()
    {
        int paragraph = layoutMap.FindParagraphAt(scrollY);
        return new ScrollAnchor(paragraph, scrollY - layoutMap.GetParagraphTop(paragraph));
    }

    private void RestoreScrollAnchor(ScrollAnchor anchor)
    {
        int paragraph = Math.Min(anchor.Paragraph, layoutMap.ParagraphCount - 1);
        scrollY = layoutMap.GetParagraphTop(paragraph) + Math.Min(anchor.Offset, layoutMap.GetParagraphHeight(paragraph));
        if (isWordWrapEnabled)
        {
            scrollX = 0;
        }
    }

    /// <summary>Scrolls the least that brings the caret into view, keeping the caret above the extra bottom padding.</summary>
    private void EnsureCaretVisible()
    {
        if (surfaceHeight <= 0)
        {
            return;
        }

        EditLayoutPoint point = layoutMap.GetPoint(caret.Position, caret.IsUpstream);
        double visibleHeight = Math.Max(measurer.LineHeight, surfaceHeight - extraBottomPadding);
        double y = scrollY;
        if (point.Y < y)
        {
            y = point.Y;
        }
        else if (point.Y + point.Height > y + visibleHeight)
        {
            y = point.Y + point.Height - visibleHeight;
        }

        SetScroll(GetScrollXToShow(point.X), y);
    }

    private double GetScrollXToShow(double x)
    {
        if (isWordWrapEnabled)
        {
            return 0;
        }

        double margin = CaretMarginCells * measurer.SpaceWidth;
        double visibleWidth = TextViewportWidth - TextPaddingRight;
        if (x < scrollX)
        {
            return Math.Max(0, x - margin);
        }

        return x > scrollX + visibleWidth ? x - visibleWidth + margin : scrollX;
    }

    /// <summary>Scrolls so the position is in the middle of the view above the bottom padding, moving sideways only when it is out of sight.</summary>
    private void CenterPosition(int position)
    {
        EditLayoutPoint point = layoutMap.GetPoint(position, false);
        double visibleHeight = Math.Max(measurer.LineHeight, surfaceHeight - extraBottomPadding);
        SetScroll(GetScrollXToShow(point.X), point.Y + point.Height * Half - visibleHeight * Half);
    }

    private readonly record struct ScrollAnchor(int Paragraph, double Offset);
}
