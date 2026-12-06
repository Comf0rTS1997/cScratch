using cScratch.Core.Diff;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace cScratch.Compare;

/// <summary>Hosts one side's line TextBlock: fills it from the row, clips it to the column, shifts it by the shared offset and highlights changed segments.</summary>
public sealed partial class CompareLinePresenter : Panel
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(
        nameof(Row),
        typeof(object),
        typeof(CompareLinePresenter),
        new PropertyMetadata(null, OnRowChanged));

    public static readonly DependencyProperty HighlightBrushProperty = DependencyProperty.Register(
        nameof(HighlightBrush),
        typeof(SolidColorBrush),
        typeof(CompareLinePresenter),
        new PropertyMetadata(null, OnHighlightInputChanged));

    public static readonly DependencyProperty HighlightForegroundProperty = DependencyProperty.Register(
        nameof(HighlightForeground),
        typeof(SolidColorBrush),
        typeof(CompareLinePresenter),
        new PropertyMetadata(null, OnHighlightInputChanged));

    // Typed object like Row, so the XAML parser never has to type-check a plain CLR value.
    public static readonly DependencyProperty LineScrollProperty = DependencyProperty.Register(
        nameof(LineScroll),
        typeof(object),
        typeof(CompareLinePresenter),
        new PropertyMetadata(null));

    private readonly TranslateTransform offsetTransform = new();
    private readonly TextHighlighter highlighter = new();
    private CompareLineScroll? subscribedScroll;
    private TextDiffRow? shownRow;
    private Size clipSize;

    public CompareLinePresenter()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>The TextDiffRow to show; typed object because the row is a plain CLR type.</summary>
    public object? Row
    {
        get => GetValue(RowProperty);
        set => SetValue(RowProperty, value);
    }

    /// <summary>True for the right column, whose segments mark inserted text; the left column marks deleted text.</summary>
    public bool IsRightSide { get; set; }

    public SolidColorBrush? HighlightBrush
    {
        get => (SolidColorBrush?)GetValue(HighlightBrushProperty);
        set => SetValue(HighlightBrushProperty, value);
    }

    public SolidColorBrush? HighlightForeground
    {
        get => (SolidColorBrush?)GetValue(HighlightForegroundProperty);
        set => SetValue(HighlightForegroundProperty, value);
    }

    public CompareLineScroll? LineScroll
    {
        get => GetValue(LineScrollProperty) as CompareLineScroll;
        set => SetValue(LineScrollProperty, value);
    }

    private bool IsWrapping => LineScroll?.IsWrapping == true;

    protected override Size MeasureOverride(Size availableSize)
    {
        TextBlock line = RequireLine();
        line.TextWrapping = IsWrapping ? TextWrapping.Wrap : TextWrapping.NoWrap;
        if (IsWrapping)
        {
            line.Measure(availableSize);
            return line.DesiredSize;
        }

        // Unbounded width so the line keeps its full length; the column decides how much of it shows.
        line.Measure(new Size(double.PositiveInfinity, availableSize.Height));
        LineScroll?.ReportContentWidth(line.DesiredSize.Width);
        return new Size(0, line.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        TextBlock line = RequireLine();
        double width = IsWrapping ? finalSize.Width : Math.Max(finalSize.Width, line.DesiredSize.Width);
        line.Arrange(new Rect(0, 0, width, finalSize.Height));
        UpdateClip(finalSize);
        LineScroll?.ReportViewportWidth(finalSize.Width);
        return finalSize;
    }

    private static void OnRowChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((CompareLinePresenter)sender).ApplyRow();
    }

    private static void OnHighlightInputChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((CompareLinePresenter)sender).ApplyHighlights();
    }

    private TextBlock? FindLine()
    {
        return Children.Count > 0 ? Children[0] as TextBlock : null;
    }

    private TextBlock RequireLine()
    {
        if (Children.Count != 1 || Children[0] is not TextBlock line)
        {
            throw new InvalidOperationException("A compare line presenter must contain exactly one TextBlock.");
        }

        line.RenderTransform = offsetTransform;
        return line;
    }

    private void UpdateClip(Size finalSize)
    {
        if (finalSize == clipSize)
        {
            return;
        }

        // Clip here rather than on the line, because a layout clip on the line would move with its offset.
        clipSize = finalSize;
        Clip = new RectangleGeometry { Rect = new Rect(0, 0, finalSize.Width, finalSize.Height) };
    }

    private void ApplyRow()
    {
        if (FindLine() is not TextBlock line)
        {
            return;
        }

        // Row text is sliced on every read, so read it exactly once per row; x:Bind functions read their arguments twice.
        TextDiffRow? row = Row as TextDiffRow;
        line.Text = CompareRowFormatter.DisplayText(IsRightSide ? row?.RightText : row?.LeftText);
        shownRow = row;
        ApplyHighlights();
    }

    private void ApplyHighlights()
    {
        if (FindLine() is not TextBlock line)
        {
            return;
        }

        line.TextHighlighters.Clear();
        highlighter.Ranges.Clear();
        if (Row is not TextDiffRow row || HighlightBrush is not SolidColorBrush background)
        {
            return;
        }

        AddChangedRanges(IsRightSide ? row.RightSegments : row.LeftSegments);
        if (highlighter.Ranges.Count == 0)
        {
            return;
        }

        highlighter.Background = background;
        if (HighlightForeground is SolidColorBrush foreground)
        {
            highlighter.Foreground = foreground;
        }

        line.TextHighlighters.Add(highlighter);
    }

    private void AddChangedRanges(IReadOnlyList<TextDiffSegment> segments)
    {
        foreach (TextDiffSegment segment in segments)
        {
            if (segment.Kind == TextDiffSegmentKind.Unchanged || segment.Length == 0)
            {
                continue;
            }

            // Ranges past the displayed prefix would point beyond the truncated text.
            int end = Math.Min(segment.Offset + segment.Length, CompareRowFormatter.MaxDisplayedLineLength);
            if (end <= segment.Offset)
            {
                return;
            }

            highlighter.Ranges.Add(new TextRange { StartIndex = segment.Offset, Length = end - segment.Offset });
        }
    }

    private void ApplyOffset()
    {
        offsetTransform.X = IsWrapping || LineScroll is null ? 0 : -LineScroll.Offset;
    }

    private void Subscribe()
    {
        if (subscribedScroll is not null || LineScroll is not CompareLineScroll scroll)
        {
            return;
        }

        subscribedScroll = scroll;
        scroll.OffsetChanged += OnOffsetChanged;
        scroll.WrappingChanged += OnWrappingChanged;
    }

    private void Unsubscribe()
    {
        if (subscribedScroll is null)
        {
            return;
        }

        subscribedScroll.OffsetChanged -= OnOffsetChanged;
        subscribedScroll.WrappingChanged -= OnWrappingChanged;
        subscribedScroll = null;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Subscribe();
        ApplyOffset();
        InvalidateMeasure();

        // The row can arrive before the TextBlock child exists.
        if (!ReferenceEquals(shownRow, Row))
        {
            ApplyRow();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // Recycled containers can be reloaded before the stale Unloaded arrives, so keep live subscriptions.
        if (IsLoaded)
        {
            return;
        }

        Unsubscribe();
    }

    private void OnOffsetChanged(object? sender, EventArgs e)
    {
        ApplyOffset();
    }

    private void OnWrappingChanged(object? sender, EventArgs e)
    {
        ApplyOffset();
        InvalidateMeasure();
    }
}
