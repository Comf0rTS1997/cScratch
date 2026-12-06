using System.Collections.ObjectModel;
using System.Globalization;
using cScratch.Core.Diff;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Compare;

/// <summary>State and commands of one compare view: which selections to diff, how, and where the changes are.</summary>
public sealed partial class CompareViewModel : ObservableObject, IDisposable
{
    private const int MinimumSelectionCount = 2;

    // Coalesces bursts such as a swap, which changes both sides, into a single diff run.
    private static readonly TimeSpan DiffDebounceDelay = TimeSpan.FromMilliseconds(100);

    private const int NoRow = -1;
    private const int NoSelection = -1;
    private const int LeftDefaultIndex = 0;
    private const int RightDefaultIndex = 1;
    private const char CarriageReturn = '\r';
    private const char LineFeed = '\n';
    private const string StatisticsFormat = "+{0:N0} −{1:N0} ~{2:N0} lines";

    // Editor text only holds '\n', so the one ending difference left is a missing final newline, which a selection rarely means.
    private const bool IgnoreLineEndings = true;

    private readonly ITextDiffer differ;
    private readonly ObservableCollection<CompareSelectionOption> selections = [];
    private CancellationTokenSource? diffCancellation;
    private IReadOnlyList<TextDiffRow> allRows = [];
    private int[] changeStarts = [];
    private int currentRowIndex = NoRow;
    private int firstVisibleRow;
    private int lastVisibleRow;
    private bool followsCurrentChange;
    private bool isStarted;
    private bool isDisposed;
    private bool isInterrupted;

    public CompareViewModel(ITextDiffer differ)
    {
        ArgumentNullException.ThrowIfNull(differ);
        this.differ = differ;
        Selections = new ReadOnlyObservableCollection<CompareSelectionOption>(selections);
        GranularityOptions =
        [
            new CompareGranularityOption(TextDiffGranularity.Character, "Characters"),
            new CompareGranularityOption(TextDiffGranularity.Word, "Words")
        ];
        Rows = [];
        StatisticsText = string.Empty;
        LeftIndex = NoSelection;
        RightIndex = NoSelection;
        CollapseUnchanged = true;
        NeedsMoreSelections = true;
    }

    /// <summary>Raised with a row index the view should scroll into view.</summary>
    public event EventHandler<int>? RowRevealRequested;

    /// <summary>The selections on offer; changed in place, so the pickers bound to it keep what is chosen.</summary>
    public ReadOnlyObservableCollection<CompareSelectionOption> Selections { get; }

    public IReadOnlyList<CompareGranularityOption> GranularityOptions { get; }

    /// <summary>True while fewer than two selections exist, so there is nothing to diff.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SwapCommand))]
    public partial bool NeedsMoreSelections { get; private set; }

    [ObservableProperty]
    public partial int LeftIndex { get; set; }

    [ObservableProperty]
    public partial int RightIndex { get; set; }

    [ObservableProperty]
    public partial bool IgnoreWhitespace { get; set; }

    [ObservableProperty]
    public partial bool IgnoreCase { get; set; }

    [ObservableProperty]
    public partial int SelectedGranularityIndex { get; set; }

    [ObservableProperty]
    public partial bool CollapseUnchanged { get; set; }

    [ObservableProperty]
    public partial bool WrapLines { get; set; }

    /// <summary>Rows on display; replaced as a whole, so the list never changes under the view.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<TextDiffRow> Rows { get; private set; }

    /// <summary>Length in UTF-16 units of the longest line of either side, for sizing the horizontal scroll range.</summary>
    [ObservableProperty]
    public partial int LongestLineLength { get; private set; }

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    public partial string StatisticsText { get; private set; }

    [ObservableProperty]
    public partial bool IsIdentical { get; private set; }

    [ObservableProperty]
    public partial bool IsApproximate { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; private set; }

    public bool HasError => ErrorMessage is not null;

    /// <summary>Next goes to the first change after this row: the last jump target, or the row above the viewport once the user scrolled away.</summary>
    private int NextAnchor => followsCurrentChange ? currentRowIndex : firstVisibleRow - 1;

    /// <summary>Previous goes to the last change before this row.</summary>
    private int PreviousAnchor => followsCurrentChange ? currentRowIndex : firstVisibleRow;

    /// <summary>Runs the first diff; called once the window exists so early property changes do not start runs.</summary>
    public void Start()
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        isStarted = true;
        ScheduleDiff();
    }

    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;
        diffCancellation?.Cancel();
    }

    /// <summary>Stops a diff that is still running while the view is hidden; Resume runs it again.</summary>
    public void Suspend()
    {
        if (diffCancellation is null)
        {
            return;
        }

        diffCancellation.Cancel();
        diffCancellation = null;
        IsBusy = false;
        isInterrupted = true;
    }

    /// <summary>Runs the diff that Suspend stopped; does nothing when none was stopped.</summary>
    public void Resume()
    {
        if (!isInterrupted)
        {
            return;
        }

        isInterrupted = false;
        ScheduleDiff();
    }

    public CompareSettings CaptureSettings()
    {
        return new CompareSettings(LeftIndex, RightIndex, IgnoreWhitespace, IgnoreCase, SelectedGranularityIndex, CollapseUnchanged, WrapLines);
    }

    /// <summary>Takes over the choices of another view; call it before Start so no diff runs for each one.</summary>
    public void ApplySettings(CompareSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        LeftIndex = settings.LeftIndex;
        RightIndex = settings.RightIndex;
        IgnoreWhitespace = settings.IgnoreWhitespace;
        IgnoreCase = settings.IgnoreCase;
        SelectedGranularityIndex = settings.SelectedGranularityIndex;
        CollapseUnchanged = settings.CollapseUnchanged;
        WrapLines = settings.WrapLines;
    }

    /// <summary>The selections on offer as they are now, so a pop-out window can compare the same texts.</summary>
    public IReadOnlyList<CompareSelectionSnapshot> CaptureSelections()
    {
        return selections.Select(option => new CompareSelectionSnapshot(option.Text, option.ColorIndex)).ToArray();
    }

    /// <summary>Takes over the selections, keeping the chosen sides while both still exist and falling back to the first two otherwise.</summary>
    public void UpdateSelections(IReadOnlyList<CompareSelectionSnapshot> snapshots)
    {
        ArgumentNullException.ThrowIfNull(snapshots);
        int count = snapshots.Count;
        bool changed = ReplaceOptionTexts(snapshots) || selections.Count != count;
        bool keepsSides = IsValidIndex(LeftIndex, count) && IsValidIndex(RightIndex, count);

        // Options are only appended before and removed after the pickers move, so each picker always points at an option that exists.
        AppendOptions(snapshots);
        LeftIndex = keepsSides ? LeftIndex : DefaultIndex(LeftDefaultIndex, count);
        RightIndex = keepsSides ? RightIndex : DefaultIndex(RightDefaultIndex, count);
        RemoveSurplusOptions(count);
        NeedsMoreSelections = count < MinimumSelectionCount;
        if (changed)
        {
            ScheduleDiff();
        }
    }

    /// <summary>Tells navigation which rows are on screen, so Next and Previous continue from where the user scrolled.</summary>
    public void UpdateVisibleRows(int firstRowIndex, int lastRowIndex)
    {
        firstVisibleRow = Math.Max(0, firstRowIndex);
        lastVisibleRow = Math.Max(firstVisibleRow, lastRowIndex);

        // A jump's own scroll keeps its target on screen, so only scrolling it out of view hands navigation to the viewport.
        if (currentRowIndex < firstVisibleRow || currentRowIndex > lastVisibleRow)
        {
            followsCurrentChange = false;
        }

        NotifyNavigationChanged();
    }

    partial void OnLeftIndexChanged(int value)
    {
        ScheduleDiff();
    }

    partial void OnRightIndexChanged(int value)
    {
        ScheduleDiff();
    }

    partial void OnIgnoreWhitespaceChanged(bool value)
    {
        ScheduleDiff();
    }

    partial void OnIgnoreCaseChanged(bool value)
    {
        ScheduleDiff();
    }

    partial void OnSelectedGranularityIndexChanged(int value)
    {
        ScheduleDiff();
    }

    partial void OnCollapseUnchangedChanged(bool value)
    {
        ShowRows(BuildDisplayRows());
    }

    [RelayCommand(CanExecute = nameof(CanSwap))]
    private void Swap()
    {
        (LeftIndex, RightIndex) = (RightIndex, LeftIndex);
    }

    [RelayCommand(CanExecute = nameof(CanGoToNextChange))]
    private void GoToNextChange()
    {
        int position = Array.BinarySearch(changeStarts, NextAnchor + 1);
        RevealChange(changeStarts[position >= 0 ? position : ~position]);
    }

    [RelayCommand(CanExecute = nameof(CanGoToPreviousChange))]
    private void GoToPreviousChange()
    {
        int position = Array.BinarySearch(changeStarts, PreviousAnchor);
        RevealChange(changeStarts[(position >= 0 ? position : ~position) - 1]);
    }

    [RelayCommand(CanExecute = nameof(CanExpandRow))]
    private void ExpandRow(TextDiffRow? row)
    {
        if (row?.CollapsedFirstRowIndex is not int firstHidden)
        {
            return;
        }

        int index = IndexOfRow(row);
        if (index == NoRow)
        {
            return;
        }

        List<TextDiffRow> expanded = new(Rows.Count + row.CollapsedLineCount - 1);
        AppendRange(expanded, Rows, 0, index);
        AppendRange(expanded, allRows, firstHidden, row.CollapsedLineCount);
        AppendRange(expanded, Rows, index + 1, Rows.Count - index - 1);
        if (currentRowIndex > index)
        {
            currentRowIndex += row.CollapsedLineCount - 1;
        }

        SetRows(expanded);
    }

    private static int DefaultIndex(int index, int count)
    {
        return IsValidIndex(index, count) ? index : NoSelection;
    }

    private static bool CanExpandRow(TextDiffRow? row)
    {
        return row is { Kind: TextDiffRowKind.Collapsed, CollapsedFirstRowIndex: not null };
    }

    private static bool IsChange(TextDiffRow row)
    {
        return row.Kind is TextDiffRowKind.Inserted or TextDiffRowKind.Deleted or TextDiffRowKind.Modified;
    }

    private static int[] FindChangeStarts(IReadOnlyList<TextDiffRow> rows)
    {
        List<int> starts = [];
        bool previousWasChange = false;
        for (int index = 0; index < rows.Count; index++)
        {
            bool isChange = IsChange(rows[index]);
            if (isChange && !previousWasChange)
            {
                starts.Add(index);
            }

            previousWasChange = isChange;
        }

        return [.. starts];
    }

    private static void AppendRange(List<TextDiffRow> target, IReadOnlyList<TextDiffRow> source, int start, int count)
    {
        for (int index = start; index < start + count; index++)
        {
            target.Add(source[index]);
        }
    }

    private static int LongestLineLengthOf(string text)
    {
        ReadOnlySpan<char> remaining = text;
        int longest = 0;
        while (true)
        {
            int end = remaining.IndexOfAny(CarriageReturn, LineFeed);
            if (end < 0)
            {
                return Math.Max(longest, remaining.Length);
            }

            longest = Math.Max(longest, end);
            remaining = remaining[(end + 1)..];
        }
    }

    private static string FormatStatistics(TextDiffStatistics statistics)
    {
        return string.Format(
            CultureInfo.CurrentCulture,
            StatisticsFormat,
            statistics.LinesAdded,
            statistics.LinesDeleted,
            statistics.LinesModified);
    }

    private bool CanSwap()
    {
        return !NeedsMoreSelections;
    }

    private bool CanGoToNextChange()
    {
        return changeStarts.Length > 0 && changeStarts[^1] > NextAnchor;
    }

    private bool CanGoToPreviousChange()
    {
        return changeStarts.Length > 0 && changeStarts[0] < PreviousAnchor;
    }

    private void RevealChange(int rowIndex)
    {
        currentRowIndex = rowIndex;
        followsCurrentChange = true;
        NotifyNavigationChanged();
        RowRevealRequested?.Invoke(this, rowIndex);
    }

    private void NotifyNavigationChanged()
    {
        GoToNextChangeCommand.NotifyCanExecuteChanged();
        GoToPreviousChangeCommand.NotifyCanExecuteChanged();
    }

    private int IndexOfRow(TextDiffRow row)
    {
        for (int index = 0; index < Rows.Count; index++)
        {
            if (ReferenceEquals(Rows[index], row))
            {
                return index;
            }
        }

        return NoRow;
    }

    /// <summary>Updates the options both lists share and returns whether any text or colour changed.</summary>
    private bool ReplaceOptionTexts(IReadOnlyList<CompareSelectionSnapshot> snapshots)
    {
        bool changed = false;
        int shared = Math.Min(selections.Count, snapshots.Count);
        for (int index = 0; index < shared; index++)
        {
            changed |= selections[index].Update(snapshots[index].Text, snapshots[index].ColorIndex);
        }

        return changed;
    }

    private void AppendOptions(IReadOnlyList<CompareSelectionSnapshot> snapshots)
    {
        for (int index = selections.Count; index < snapshots.Count; index++)
        {
            selections.Add(new CompareSelectionOption(index + 1, snapshots[index].Text, snapshots[index].ColorIndex));
        }
    }

    private void RemoveSurplusOptions(int count)
    {
        while (selections.Count > count)
        {
            selections.RemoveAt(selections.Count - 1);
        }
    }

    private IReadOnlyList<TextDiffRow> BuildDisplayRows()
    {
        return CollapseUnchanged
            ? TextDiffRowCollapser.CollapseUnchanged(allRows, TextDiffRowCollapser.DefaultContextLines)
            : allRows;
    }

    private void ShowRows(IReadOnlyList<TextDiffRow> rows)
    {
        currentRowIndex = NoRow;
        followsCurrentChange = false;
        SetRows(rows);
    }

    private void SetRows(IReadOnlyList<TextDiffRow> rows)
    {
        changeStarts = FindChangeStarts(rows);
        Rows = rows;
        NotifyNavigationChanged();
    }

    private static bool IsValidIndex(int index, int count)
    {
        return index >= 0 && index < count;
    }

    private TextDiffOptions? CreateOptions()
    {
        // Selector controls briefly report -1 while their items load, which is no request to diff.
        if (!IsValidIndex(LeftIndex, selections.Count)
            || !IsValidIndex(RightIndex, selections.Count)
            || !IsValidIndex(SelectedGranularityIndex, GranularityOptions.Count))
        {
            return null;
        }

        TextDiffGranularity granularity = GranularityOptions[SelectedGranularityIndex].Granularity;
        return new TextDiffOptions(IgnoreWhitespace, IgnoreCase, IgnoreLineEndings, granularity);
    }

    private void ScheduleDiff()
    {
        if (!isStarted || isDisposed)
        {
            return;
        }

        if (selections.Count < MinimumSelectionCount)
        {
            ClearDiff();
            return;
        }

        if (CreateOptions() is not TextDiffOptions options)
        {
            return;
        }

        isInterrupted = false;
        diffCancellation?.Cancel();
        CancellationTokenSource cancellation = new();
        diffCancellation = cancellation;

        // RunDiffAsync reports its own failures, so the task needs no observer.
        _ = RunDiffAsync(selections[LeftIndex].Text, selections[RightIndex].Text, options, cancellation);
    }

    private async Task RunDiffAsync(string left, string right, TextDiffOptions options, CancellationTokenSource cancellation)
    {
        CancellationToken token = cancellation.Token;
        try
        {
            await Task.Delay(DiffDebounceDelay, token);
            IsBusy = true;
            (TextDiffResult result, int longestLine) = await Task.Run(() => Compute(left, right, options, token), token);
            if (IsCurrent(cancellation))
            {
                ApplyResult(result, longestLine);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // A newer request or the closing window superseded this run.
        }
        catch (Exception exception)
        {
            ShowNoRows(exception.Message);
        }
        finally
        {
            if (IsCurrent(cancellation))
            {
                diffCancellation = null;
                IsBusy = false;
            }

            cancellation.Dispose();
        }
    }

    private (TextDiffResult Result, int LongestLine) Compute(string left, string right, TextDiffOptions options, CancellationToken token)
    {
        TextDiffResult result = differ.Diff(left, right, options, token);
        return (result, Math.Max(LongestLineLengthOf(left), LongestLineLengthOf(right)));
    }

    private bool IsCurrent(CancellationTokenSource cancellation)
    {
        return ReferenceEquals(diffCancellation, cancellation) && !cancellation.IsCancellationRequested;
    }

    private void ApplyResult(TextDiffResult result, int longestLine)
    {
        allRows = result.Rows;
        LongestLineLength = longestLine;
        StatisticsText = FormatStatistics(result.Statistics);
        IsIdentical = result.IsIdentical;
        IsApproximate = result.IsApproximate;
        ErrorMessage = null;
        ShowRows(BuildDisplayRows());
    }

    /// <summary>Drops the rows and the run that would produce them, for selections that are too few to compare.</summary>
    private void ClearDiff()
    {
        diffCancellation?.Cancel();
        diffCancellation = null;
        IsBusy = false;
        isInterrupted = false;
        ShowNoRows(null);
    }

    private void ShowNoRows(string? errorMessage)
    {
        allRows = [];
        LongestLineLength = 0;
        StatisticsText = string.Empty;
        IsIdentical = false;
        IsApproximate = false;
        ErrorMessage = errorMessage;
        ShowRows(allRows);
    }
}
