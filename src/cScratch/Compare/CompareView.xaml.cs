using System.ComponentModel;
using System.Windows.Input;
using cScratch.Core.Diff;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace cScratch.Compare;

/// <summary>The compare content shared by the workbench page and the pop-out window; wires scrolling and focus to the view model.</summary>
public sealed partial class CompareView : UserControl
{
    public static readonly DependencyProperty PopOutCommandProperty = DependencyProperty.Register(
        nameof(PopOutCommand),
        typeof(ICommand),
        typeof(CompareView),
        new PropertyMetadata(null));

    private const string LineScrollResourceKey = "CompareLineScroll";
    private const string FontSizeResourceKey = "CompareFontSize";
    private const string GranularityGroupName = "CompareGranularity";
    private const int NoRow = -1;

    // Rows kept above a revealed change so it does not sit flush against the header.
    private const int RevealContextRows = 2;

    // Cascadia Mono and Consolas advance just under 0.6 em, so this slightly overestimates line widths.
    private const double MonospaceAdvanceRatio = 0.6;

    private readonly CompareLineScroll lineScroll;
    private ScrollViewer? rowsScrollViewer;
    private bool isAttached;

    public CompareView(CompareViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        lineScroll = (CompareLineScroll)Resources[LineScrollResourceKey];
        lineScroll.SetWrapping(viewModel.WrapLines);
        AddGranularityItems();

        // The list's ScrollViewer marks wheel input handled, so listen for handled events too.
        RowsList.AddHandler(UIElement.PointerWheelChangedEvent, new PointerEventHandler(OnRowsPointerWheelChanged), true);
    }

    public CompareViewModel ViewModel { get; }

    /// <summary>Shows the "Open in new window" button while a command is set.</summary>
    public ICommand? PopOutCommand
    {
        get => (ICommand?)GetValue(PopOutCommandProperty);
        set => SetValue(PopOutCommandProperty, value);
    }

    public static Visibility ToVisibility(ICommand? command)
    {
        return command is null ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Shows the notice panel only while one of its notices is open, so an empty panel adds no margin.</summary>
    public static Visibility ToVisibilityWhenAny(bool hasError, bool isApproximate, bool isIdentical)
    {
        return hasError || isApproximate || isIdentical ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Stops following the view model and drops the bindings, for a view that is being discarded.</summary>
    public void Release()
    {
        Detach();
        Bindings.StopTracking();
    }

    public void FocusRows()
    {
        RowsList.Focus(FocusState.Programmatic);
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject parent)
    {
        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int index = 0; index < count; index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is ScrollViewer scrollViewer)
            {
                return scrollViewer;
            }

            if (FindScrollViewer(child) is ScrollViewer nested)
            {
                return nested;
            }
        }

        return null;
    }

    private void Attach()
    {
        if (isAttached)
        {
            return;
        }

        isAttached = true;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.RowRevealRequested += OnRowRevealRequested;
        lineScroll.ExtentChanged += OnLineExtentChanged;
        lineScroll.OffsetChanged += OnLineOffsetChanged;

        // ListView exposes no scroll events of its own, so listen on the ScrollViewer in its template.
        rowsScrollViewer = FindScrollViewer(RowsList)
            ?? throw new InvalidOperationException("The rows list template has no ScrollViewer to follow.");
        rowsScrollViewer.ViewChanged += OnRowsViewChanged;

        // The view model kept changing while the view was away, so catch up on what it missed.
        lineScroll.SetWrapping(ViewModel.WrapLines);
        ResetLineExtent();
        ReportVisibleRows();
    }

    private void Detach()
    {
        if (!isAttached)
        {
            return;
        }

        isAttached = false;
        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        ViewModel.RowRevealRequested -= OnRowRevealRequested;
        lineScroll.ExtentChanged -= OnLineExtentChanged;
        lineScroll.OffsetChanged -= OnLineOffsetChanged;
        if (rowsScrollViewer is not null)
        {
            rowsScrollViewer.ViewChanged -= OnRowsViewChanged;
            rowsScrollViewer = null;
        }
    }

    private void ResetLineExtent()
    {
        int visibleLength = CompareRowFormatter.DisplayLength(ViewModel.LongestLineLength);
        double fontSize = (double)Resources[FontSizeResourceKey];
        lineScroll.ResetContentWidth(visibleLength * fontSize * MonospaceAdvanceRatio);
    }

    private void UpdateHorizontalBar()
    {
        double scrollableWidth = lineScroll.ScrollableWidth;
        HorizontalBar.Visibility = scrollableWidth > 0 ? Visibility.Visible : Visibility.Collapsed;
        HorizontalBar.Maximum = scrollableWidth;
        HorizontalBar.ViewportSize = lineScroll.ViewportWidth;
        HorizontalBar.LargeChange = lineScroll.ViewportWidth;
    }

    private void RevealRow(int rowIndex)
    {
        IReadOnlyList<TextDiffRow> rows = ViewModel.Rows;
        if (rowIndex < 0 || rowIndex >= rows.Count)
        {
            return;
        }

        RowsList.ScrollIntoView(rows[rowIndex], ScrollIntoViewAlignment.Leading);
    }

    private void ReportVisibleRows()
    {
        if (RowsList.ItemsPanelRoot is not ItemsStackPanel panel)
        {
            return;
        }

        ViewModel.UpdateVisibleRows(panel.FirstVisibleIndex, panel.LastVisibleIndex);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Attach();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Detach();
    }

    private void OnRowsViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        // Settled views are enough for navigation and keep the per-frame cost of scrolling at zero.
        if (e.IsIntermediate)
        {
            return;
        }

        ReportVisibleRows();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(CompareViewModel.WrapLines):
                lineScroll.SetWrapping(ViewModel.WrapLines);
                break;
            case nameof(CompareViewModel.LongestLineLength):
                ResetLineExtent();
                break;
        }
    }

    private void OnRowRevealRequested(object? sender, int rowIndex)
    {
        RevealRow(Math.Max(0, rowIndex - RevealContextRows));
    }

    private void OnRowClicked(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not TextDiffRow row || !ViewModel.ExpandRowCommand.CanExecute(row))
        {
            return;
        }

        // The rows list is replaced on expansion, so pin the top row by index to keep the view steady.
        int firstVisibleRow = RowsList.ItemsPanelRoot is ItemsStackPanel panel ? panel.FirstVisibleIndex : NoRow;
        ViewModel.ExpandRowCommand.Execute(row);
        RevealRow(firstVisibleRow);
    }

    private void OnRowsPointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(RowsList);
        if (!point.Properties.IsHorizontalMouseWheel || lineScroll.ScrollableWidth <= 0)
        {
            return;
        }

        lineScroll.ScrollTo(lineScroll.Offset + point.Properties.MouseWheelDelta);
        e.Handled = true;
    }

    private void OnHorizontalBarValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        lineScroll.ScrollTo(e.NewValue);
    }

    private void OnLineExtentChanged(object? sender, EventArgs e)
    {
        UpdateHorizontalBar();
    }

    private void OnLineOffsetChanged(object? sender, EventArgs e)
    {
        if (HorizontalBar.Value == lineScroll.Offset)
        {
            return;
        }

        HorizontalBar.Value = lineScroll.Offset;
    }

    /// <summary>A menu cannot bind its items, so the highlight choices are built from the view model's options once.</summary>
    private void AddGranularityItems()
    {
        for (int index = 0; index < ViewModel.GranularityOptions.Count; index++)
        {
            int optionIndex = index;
            RadioMenuFlyoutItem item = new() { Text = ViewModel.GranularityOptions[index].Label, GroupName = GranularityGroupName };
            item.Click += (sender, args) => ViewModel.SelectedGranularityIndex = optionIndex;
            GranularityMenu.Items.Add(item);
        }
    }

    private void OnOptionsFlyoutOpening(object sender, object e)
    {
        for (int index = 0; index < GranularityMenu.Items.Count; index++)
        {
            ((RadioMenuFlyoutItem)GranularityMenu.Items[index]).IsChecked = index == ViewModel.SelectedGranularityIndex;
        }
    }
}
