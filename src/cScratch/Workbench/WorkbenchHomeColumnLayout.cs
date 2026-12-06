using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace cScratch.Workbench;

/// <summary>Lays the home page tools out in equal columns, each row as tall as its tallest card so a wrapped description is never clipped.</summary>
public sealed class WorkbenchHomeColumnLayout : NonVirtualizingLayout
{
    private const int MinimumColumnCount = 1;

    public static readonly DependencyProperty ColumnCountProperty = DependencyProperty.Register(
        nameof(ColumnCount),
        typeof(int),
        typeof(WorkbenchHomeColumnLayout),
        new PropertyMetadata(MinimumColumnCount, OnLayoutPropertyChanged));

    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing),
        typeof(double),
        typeof(WorkbenchHomeColumnLayout),
        new PropertyMetadata(0d, OnLayoutPropertyChanged));

    public int ColumnCount
    {
        get => (int)GetValue(ColumnCountProperty);
        set => SetValue(ColumnCountProperty, value);
    }

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    private int Columns => Math.Max(MinimumColumnCount, ColumnCount);

    protected override Size MeasureOverride(NonVirtualizingLayoutContext context, Size availableSize)
    {
        IReadOnlyList<UIElement> children = context.Children;
        double columnWidth = ColumnWidth(availableSize.Width);
        Size slot = new(columnWidth, double.PositiveInfinity);
        foreach (UIElement child in children)
        {
            child.Measure(slot);
        }

        double height = 0;
        for (int rowStart = 0; rowStart < children.Count; rowStart += Columns)
        {
            height += RowHeight(children, rowStart) + (rowStart == 0 ? 0 : Spacing);
        }

        return new Size(double.IsInfinity(availableSize.Width) ? WidestChild(children) : availableSize.Width, height);
    }

    protected override Size ArrangeOverride(NonVirtualizingLayoutContext context, Size finalSize)
    {
        IReadOnlyList<UIElement> children = context.Children;
        double columnWidth = ColumnWidth(finalSize.Width);
        double top = 0;
        for (int rowStart = 0; rowStart < children.Count; rowStart += Columns)
        {
            double rowHeight = RowHeight(children, rowStart);
            for (int column = 0; column < Columns && rowStart + column < children.Count; column++)
            {
                double left = column * (columnWidth + Spacing);
                children[rowStart + column].Arrange(new Rect(left, top, columnWidth, rowHeight));
            }

            top += rowHeight + Spacing;
        }

        return finalSize;
    }

    private static void OnLayoutPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((WorkbenchHomeColumnLayout)sender).InvalidateMeasure();
    }

    private static double WidestChild(IReadOnlyList<UIElement> children)
    {
        return children.Count == 0 ? 0 : children.Max(child => child.DesiredSize.Width);
    }

    private double RowHeight(IReadOnlyList<UIElement> children, int rowStart)
    {
        double height = 0;
        for (int index = rowStart; index < rowStart + Columns && index < children.Count; index++)
        {
            height = Math.Max(height, children[index].DesiredSize.Height);
        }

        return height;
    }

    private double ColumnWidth(double availableWidth)
    {
        if (double.IsInfinity(availableWidth))
        {
            return double.PositiveInfinity;
        }

        return Math.Max(0, (availableWidth - (Spacing * (Columns - 1))) / Columns);
    }
}
