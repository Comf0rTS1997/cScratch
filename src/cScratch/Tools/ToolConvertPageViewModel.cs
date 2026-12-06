using System.ComponentModel;
using cScratch.Core.Scripting;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Tools;

/// <summary>The live conversion shared by the text conversion pages: the editor target converted off the UI thread, ready to copy or put back.</summary>
/// <typeparam name="TOptions">An immutable snapshot of the page options, which also tells whether a result is still current.</typeparam>
public abstract partial class ToolConvertPageViewModel<TOptions> : ToolPageViewModel
{
    // Larger inputs wait for the Convert button, so typing in a big document never starts a long conversion.
    private const int MaxAutoConvertCharacters = 500_000;

    // A wrapping TextBox lays out all of its text, so very long results are previewed rather than shown whole.
    private const int MaxPreviewCharacters = 20_000;

    private static readonly TimeSpan InputTypingDelay = TimeSpan.FromMilliseconds(400);

    private readonly IToolClipboard clipboard;
    private readonly ToolLatestRun convertRun = new();
    private ToolTargetSnapshot? outputSource;
    private ConvertRunKey? lastRun;

    protected ToolConvertPageViewModel(ToolTargetTracker target, IToolClipboard clipboard)
        : base(target)
    {
        this.clipboard = clipboard;
        Output = string.Empty;
        Summary = string.Empty;
        Hint = string.Empty;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOutput), nameof(OutputPreview), nameof(OutputNote), nameof(HasOutputNote), nameof(OutputSourceText))]
    [NotifyCanExecuteChangedFor(nameof(CopyOutputCommand), nameof(ReplaceInEditorCommand))]
    public partial string Output { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSummary))]
    public partial string Summary { get; private set; }

    /// <summary>Explains an empty result that is not an error, such as text without anything to convert.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHint))]
    public partial string Hint { get; private set; }

    /// <summary>True while the input is too large to convert on every change, so the Convert button runs it.</summary>
    [ObservableProperty]
    public partial bool NeedsManualConvert { get; private set; }

    public bool HasSummary => Summary.Length > 0;

    public bool HasHint => Hint.Length > 0;

    public bool ShowConvert => !IsBusy;

    public bool ShowCancel => IsBusy;

    public bool HasOutput => Output.Length > 0;

    /// <summary>The result as shown; Copy and Replace in editor always use the whole Output.</summary>
    public string OutputPreview => HasOutputNote ? Output[..PreviewLength()] : Output;

    public bool HasOutputNote => Output.Length > MaxPreviewCharacters;

    public string OutputNote => HasOutputNote
        ? $"Showing the first {PreviewLength():N0} of {Output.Length:N0} characters. Copy and Replace in editor use the whole result."
        : string.Empty;

    /// <summary>Says which text the result belongs to, because Replace in editor puts it back exactly there.</summary>
    public string OutputSourceText => HasOutput && outputSource is { } source
        ? $"Made from {(source.Target.IsSelection ? "the selection" : "the whole text")}, {source.Target.Text.Length:N0} characters. Replace in editor puts the result back there."
        : string.Empty;

    protected override void OnActivated()
    {
        ScheduleConvert(TimeSpan.Zero);
    }

    /// <summary>Stops a running conversion and drops the result, which belongs to text the page no longer follows.</summary>
    protected override void OnDeactivated()
    {
        convertRun.Cancel();
        ClearOutput();
        Summary = string.Empty;
    }

    protected override void OnTargetChanged()
    {
        ScheduleConvert(InputTypingDelay);
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(IsBusy))
        {
            OnPropertyChanged(nameof(ShowConvert));
            OnPropertyChanged(nameof(ShowCancel));
        }
    }

    /// <summary>Reads the page options on the UI thread; the snapshot keys the run and is handed to ConvertText.</summary>
    protected abstract TOptions CaptureOptions();

    /// <summary>Converts the text on a worker thread, so it may only use the options and state that never changes.</summary>
    protected abstract ToolConvertResult ConvertText(string text, TOptions options);

    /// <summary>Converts again right away, for a derived page whose option changed.</summary>
    protected void OnOptionChanged()
    {
        ScheduleConvert(TimeSpan.Zero);
    }

    [RelayCommand]
    private Task ConvertAsync()
    {
        if (!IsActive)
        {
            return Task.CompletedTask;
        }

        CancellationToken cancellationToken = convertRun.Restart();
        return RunReportedAsync(token => ConvertCoreAsync(TimeSpan.Zero, true, token), cancellationToken);
    }

    [RelayCommand]
    private void CancelConvert()
    {
        convertRun.Cancel();
    }

    [RelayCommand(CanExecute = nameof(HasOutput))]
    private void CopyOutput()
    {
        RunReported(() => clipboard.SetText(Output));
    }

    [RelayCommand(CanExecute = nameof(HasOutput))]
    private void ReplaceInEditor()
    {
        RunReported(() =>
        {
            ToolTargetSnapshot source = outputSource ?? throw new InvalidOperationException("The result has no source text.");
            Target.Replace(source, Output);

            // The replaced text is a new target, so the result is made again for it.
            ClearOutput();
            ScheduleConvert(TimeSpan.Zero);
        });
    }

    private void ScheduleConvert(TimeSpan delay)
    {
        if (!IsActive)
        {
            return;
        }

        CancellationToken cancellationToken = convertRun.Restart();

        // RunReportedAsync reports every failure itself, so the task never faults and needs no observer.
        _ = RunReportedAsync(token => ConvertCoreAsync(delay, false, token), cancellationToken);
    }

    private async Task ConvertCoreAsync(TimeSpan delay, bool force, CancellationToken cancellationToken)
    {
        await Task.Delay(delay, cancellationToken);
        bool isLarge = Target.TargetLength > MaxAutoConvertCharacters;
        NeedsManualConvert = isLarge;
        if (isLarge && !force)
        {
            ClearOutput();
            Summary = $"Over {MaxAutoConvertCharacters:N0} characters. Press Convert to convert it.";
            return;
        }

        Summary = string.Empty;
        ToolTargetSnapshot source;
        ConvertRunKey runKey;
        ToolConvertResult result;
        try
        {
            // The target is read when the run starts, so the result always belongs to one known text.
            source = Target.Capture();
            TOptions options = CaptureOptions();
            runKey = new ConvertRunKey(source.TextVersion, source.Target.Span, options);

            // The result already belongs to this exact text and these options, so converting again would change nothing.
            if (!force && runKey == lastRun)
            {
                return;
            }

            string text = source.Target.Text;
            result = await Task.Run(() => ConvertText(text, options), cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsUserFacing(exception))
        {
            ClearOutput();
            throw;
        }

        cancellationToken.ThrowIfCancellationRequested();
        outputSource = source;
        lastRun = runKey;
        Output = result.Text;
        Hint = result.Hint;

        // The result text can be the same as before while its source differs, which the property setter would not report.
        OnPropertyChanged(nameof(OutputSourceText));
    }

    private void ClearOutput()
    {
        outputSource = null;
        lastRun = null;
        Output = string.Empty;
        Hint = string.Empty;
    }

    /// <summary>Keeps a surrogate pair whole at the cut.</summary>
    private int PreviewLength()
    {
        return char.IsHighSurrogate(Output[MaxPreviewCharacters - 1]) ? MaxPreviewCharacters - 1 : MaxPreviewCharacters;
    }

    /// <summary>Which text version, span and options the current result was made from.</summary>
    private sealed record ConvertRunKey(long TextVersion, ScriptTextSpan Span, TOptions Options);
}
