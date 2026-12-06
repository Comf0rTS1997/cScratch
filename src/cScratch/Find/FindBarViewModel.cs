using cScratch.Core.Editing;
using cScratch.Core.Scripting;
using cScratch.Editor;
using cScratch.Services;
using cScratch.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Find;

/// <summary>The floating find bar: the query and its options, the debounced search off the UI thread, and which match is current.</summary>
public sealed partial class FindBarViewModel : ObservableObject
{
    public const int SearchDelayMilliseconds = 150;

    private const int NoMatch = -1;
    private const long NothingSearchedYet = -1;
    private const string NoResultsText = "No results";
    private const string CountFormat = "{0:N0} of {1:N0}";
    private const string TruncatedFormat = "{0:N0}+ results";

    private readonly IEditorHost editorHost;
    private readonly ITextFinder finder;
    private readonly IOneShotTimer timer;
    private readonly ShellAvailability availability;
    private readonly IMotionSettings motionSettings;
    private readonly StatusBarViewModel status;
    private IReadOnlyList<ScriptTextSpan> matches = [];
    private CancellationTokenSource? searchSource;
    private IScratchEditorSurface? watchedEditor;
    private long searchedTextVersion = NothingSearchedYet;
    private bool isTruncated;
    private int currentIndex = NoMatch;

    public FindBarViewModel(
        IEditorHost editorHost,
        ITextFinder finder,
        IOneShotTimer timer,
        ShellAvailability availability,
        IMotionSettings motionSettings,
        StatusBarViewModel status)
    {
        this.editorHost = editorHost;
        this.finder = finder;
        this.timer = timer;
        this.availability = availability;
        this.motionSettings = motionSettings;
        this.status = status;
        Query = string.Empty;
        CounterText = string.Empty;
        ErrorText = string.Empty;
        this.timer.Elapsed += OnSearchDelayElapsed;
        this.availability.Changed += OnAvailabilityChanged;
    }

    /// <summary>Raised when the bar opens, including a repeated Ctrl+F, so the view can focus the box.</summary>
    public event EventHandler? Opened;

    /// <summary>Raised after the bar closed so focus can return to the editor.</summary>
    public event EventHandler? Closed;

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    [ObservableProperty]
    public partial string Query { get; set; }

    [ObservableProperty]
    public partial bool MatchCase { get; set; }

    [ObservableProperty]
    public partial bool WholeWord { get; set; }

    [ObservableProperty]
    public partial bool UseRegex { get; set; }

    [ObservableProperty]
    public partial string CounterText { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(IsCounterVisible))]
    public partial string ErrorText { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NextCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand))]
    public partial bool HasMatches { get; private set; }

    public bool HasError => ErrorText.Length > 0;

    public bool IsCounterVisible => !HasError;

    /// <summary>How far the editor keeps its text above the bottom edge while the bar is open; the view works it out from the bar's metrics.</summary>
    public double EditorBottomPadding { get; set; }

    /// <summary>Read live so a change in the Windows settings applies to the next open or close.</summary>
    public bool AreAnimationsEnabled => motionSettings.AreAnimationsEnabled;

    /// <summary>Opens the bar, or refocuses it, prefilled with a single-line selection, and searches.</summary>
    public void Open()
    {
        if (!availability.CanUseEditor)
        {
            return;
        }

        IScratchEditorSurface editor = editorHost.Surface;
        string? selectedText = ReadSingleLineSelection(editor.CaptureInput());
        if (selectedText is not null)
        {
            Query = selectedText;
        }

        if (!IsOpen)
        {
            IsOpen = true;
            editor.ExtraBottomPadding = EditorBottomPadding;
            WatchEditor(editor);
        }

        Opened?.Invoke(this, EventArgs.Empty);
        SearchNow();
    }

    partial void OnQueryChanged(string value)
    {
        ScheduleSearch();
    }

    partial void OnMatchCaseChanged(bool value)
    {
        ScheduleSearch();
    }

    partial void OnWholeWordChanged(bool value)
    {
        ScheduleSearch();
    }

    partial void OnUseRegexChanged(bool value)
    {
        ScheduleSearch();
    }

    private static string? ReadSingleLineSelection(ScriptInput input)
    {
        if (input.Selections.Count != 1)
        {
            return null;
        }

        ScriptTextSpan span = input.Selections[0];
        ReadOnlySpan<char> text = input.FullText.AsSpan(span.Start, span.Length);
        return text.IsEmpty || text.Contains('\n') ? null : text.ToString();
    }

    // Matches come in ascending order, so the first one at or after the caret is found by halving.
    private static int FirstMatchAtOrAfter(IReadOnlyList<ScriptTextSpan> matches, int position)
    {
        int low = 0;
        int high = matches.Count;
        while (low < high)
        {
            int middle = low + ((high - low) / 2);
            if (matches[middle].Start < position)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low == matches.Count ? 0 : low;
    }

    private bool CanMove()
    {
        return HasMatches;
    }

    [RelayCommand(CanExecute = nameof(CanMove))]
    private void Next()
    {
        status.RunAndReport(() => MoveBy(1));
    }

    [RelayCommand(CanExecute = nameof(CanMove))]
    private void Previous()
    {
        status.RunAndReport(() => MoveBy(-1));
    }

    [RelayCommand]
    private void Close()
    {
        status.RunAndReport(CloseBar);
    }

    private void MoveBy(int offset)
    {
        if (matches.Count == 0)
        {
            return;
        }

        currentIndex = (currentIndex + offset + matches.Count) % matches.Count;
        editorHost.Surface.ShowFindMatches(matches, currentIndex);
        UpdateCounter();
    }

    private void CloseBar()
    {
        if (!IsOpen)
        {
            return;
        }

        timer.Stop();
        CancelSearch();
        IsOpen = false;
        IScratchEditorSurface editor = editorHost.Surface;
        UnwatchEditor();
        editor.ExtraBottomPadding = 0;
        editor.ClearFindMatches();
        ResetResults();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void ScheduleSearch()
    {
        if (!IsOpen)
        {
            return;
        }

        timer.Start(TimeSpan.FromMilliseconds(SearchDelayMilliseconds));
    }

    private void SearchNow()
    {
        timer.Stop();
        _ = status.RunAndReportAsync(SearchAsync);
    }

    private void OnSearchDelayElapsed(object? sender, EventArgs e)
    {
        // RunAndReportAsync reports every failure itself, so the task never faults and needs no observer.
        _ = status.RunAndReportAsync(SearchAsync);
    }

    private async Task SearchAsync()
    {
        if (!IsOpen)
        {
            return;
        }

        CancelSearch();
        CancellationTokenSource source = new();
        searchSource = source;
        IScratchEditorSurface editor = editorHost.Surface;
        ScriptInput input = editor.CaptureInput();
        long textVersion = editor.TextVersion;
        string query = Query;
        TextFindOptions options = new(MatchCase, WholeWord, UseRegex);
        TextFindResult result;
        try
        {
            result = await Task.Run(() => finder.FindAll(input.FullText, query, options, source.Token), source.Token);
        }
        catch (OperationCanceledException)
        {
            // A newer search replaced this one, and that one reports its own result.
            return;
        }

        if (source.IsCancellationRequested || !IsOpen)
        {
            return;
        }

        searchedTextVersion = textVersion;
        ApplyResult(result, input.CaretIndex);
    }

    private void CancelSearch()
    {
        searchSource?.Cancel();
        searchSource = null;
    }

    private void ApplyResult(TextFindResult result, int caretIndex)
    {
        matches = result.Matches;
        isTruncated = result.IsTruncated;
        ErrorText = result.Error ?? string.Empty;
        HasMatches = matches.Count > 0;
        currentIndex = HasMatches ? FirstMatchAtOrAfter(matches, caretIndex) : NoMatch;
        UpdateCounter();
        ShowMatches();
    }

    private void ShowMatches()
    {
        IScratchEditorSurface editor = editorHost.Surface;
        if (HasMatches)
        {
            editor.ShowFindMatches(matches, currentIndex);
            return;
        }

        editor.ClearFindMatches();
    }

    private void ResetResults()
    {
        matches = [];
        isTruncated = false;
        currentIndex = NoMatch;
        searchedTextVersion = NothingSearchedYet;
        HasMatches = false;
        ErrorText = string.Empty;
        CounterText = string.Empty;
    }

    private void UpdateCounter()
    {
        if (Query.Length == 0 || HasError)
        {
            CounterText = string.Empty;
            return;
        }

        if (!HasMatches)
        {
            CounterText = NoResultsText;
            return;
        }

        CounterText = isTruncated
            ? string.Format(TruncatedFormat, matches.Count)
            : string.Format(CountFormat, currentIndex + 1, matches.Count);
    }

    private void WatchEditor(IScratchEditorSurface editor)
    {
        watchedEditor = editor;
        editor.CaretMoved += OnEditorChanged;
        editor.SelectionsChanged += OnEditorChanged;
    }

    private void UnwatchEditor()
    {
        if (watchedEditor is not { } editor)
        {
            return;
        }

        editor.CaretMoved -= OnEditorChanged;
        editor.SelectionsChanged -= OnEditorChanged;
        watchedEditor = null;
    }

    // Typing moves the caret, so a changed text version here means the matches may have moved.
    private void OnEditorChanged(object? sender, EventArgs e)
    {
        if (IsOpen && editorHost.Surface.TextVersion != searchedTextVersion)
        {
            ScheduleSearch();
        }
    }

    private void OnAvailabilityChanged(object? sender, EventArgs e)
    {
        if (IsOpen && !availability.CanUseEditor)
        {
            Close();
        }
    }
}
