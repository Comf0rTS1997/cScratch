using System.ComponentModel;
using cScratch.Core.Scripting;
using cScratch.Core.Tools.Encodings;
using cScratch.Core.Tools.Hashing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Tools;

/// <summary>Calculate hash page: every algorithm at once on the live editor target, optionally as HMAC, computed off the UI thread.</summary>
public sealed partial class HashPageViewModel : ToolPageViewModel
{
    // Larger inputs wait for the Compute button, so typing in a big document never starts a long hash run.
    private const int MaxAutoComputeCharacters = 1_000_000;

    private static readonly TimeSpan InputTypingDelay = TimeSpan.FromMilliseconds(400);

    private readonly IHashService hashService;
    private readonly IToolClipboard clipboard;
    private readonly ToolLatestRun computeRun = new();
    private IReadOnlyList<HashResult> results = [];
    private IReadOnlyList<HashRowViewModel> allRows = [];
    private ToolTargetSnapshot? resultSource;
    private HashRunKey? lastRun;

    public HashPageViewModel(ToolTargetTracker target, IHashService hashService, IToolClipboard clipboard)
        : base(target)
    {
        this.hashService = hashService;
        this.clipboard = clipboard;
        EncodingNames = ToolOptions.Names(ToolEncodingCatalog.Encodings);
        FormatNames = ToolOptions.Names(ToolEncodingCatalog.Formats);

        // The text properties come first because the option setters below read them.
        HmacKey = string.Empty;
        Filter = string.Empty;
        Rows = [];
        CountText = string.Empty;
        CountDescription = string.Empty;
        ManualComputeHint = string.Empty;
        SelectedInputEncodingIndex = ToolOptions.IndexOf(ToolEncodingCatalog.Encodings, ToolEncoding.Utf8);
        SelectedKeyEncodingIndex = ToolOptions.IndexOf(ToolEncodingCatalog.Encodings, ToolEncoding.Utf8);
        SelectedOutputFormatIndex = ToolOptions.IndexOf(ToolEncodingCatalog.Formats, ToolEncodingFormat.HexLower);
    }

    public IReadOnlyList<string> EncodingNames { get; }

    public IReadOnlyList<string> FormatNames { get; }

    [ObservableProperty]
    public partial int SelectedInputEncodingIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedOutputFormatIndex { get; set; }

    [ObservableProperty]
    public partial bool IsHmac { get; set; }

    [ObservableProperty]
    public partial string HmacKey { get; set; }

    [ObservableProperty]
    public partial int SelectedKeyEncodingIndex { get; set; }

    [ObservableProperty]
    public partial string Filter { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<HashRowViewModel> Rows { get; private set; }

    /// <summary>The algorithm count as numbers only, 12 when unfiltered and 3/12 when filtered; empty without rows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCount))]
    public partial string CountText { get; private set; }

    /// <summary>The full phrase of the count for screen readers, such as 3 of 12 algorithms.</summary>
    [ObservableProperty]
    public partial string CountDescription { get; private set; }

    /// <summary>Tells why nothing was hashed yet while the input is too large to hash on every change.</summary>
    [ObservableProperty]
    public partial string ManualComputeHint { get; private set; }

    /// <summary>True while the input is too large to hash on every change, so the Compute button runs it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowCompute))]
    public partial bool NeedsManualCompute { get; private set; }

    public bool HasCount => CountText.Length > 0;

    public bool ShowCompute => NeedsManualCompute && !IsBusy;

    public bool ShowCancel => NeedsManualCompute && IsBusy;

    protected override void OnActivated()
    {
        ScheduleCompute(TimeSpan.Zero);
    }

    /// <summary>Stops a running computation and drops the HMAC key and the results.</summary>
    protected override void OnDeactivated()
    {
        computeRun.Cancel();
        HmacKey = string.Empty;
        ClearResults();
    }

    protected override void OnTargetChanged()
    {
        ScheduleCompute(InputTypingDelay);
    }

    partial void OnSelectedInputEncodingIndexChanged(int value)
    {
        ScheduleCompute(TimeSpan.Zero);
    }

    partial void OnIsHmacChanged(bool value)
    {
        ScheduleCompute(TimeSpan.Zero);
    }

    partial void OnHmacKeyChanged(string value)
    {
        if (IsHmac)
        {
            ScheduleCompute(InputTypingDelay);
        }
    }

    partial void OnSelectedKeyEncodingIndexChanged(int value)
    {
        if (IsHmac)
        {
            ScheduleCompute(TimeSpan.Zero);
        }
    }

    partial void OnSelectedOutputFormatIndexChanged(int value)
    {
        BuildRows();
    }

    partial void OnFilterChanged(string value)
    {
        ApplyFilter();
    }

    partial void OnNeedsManualComputeChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowCancel));
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(IsBusy))
        {
            OnPropertyChanged(nameof(ShowCompute));
            OnPropertyChanged(nameof(ShowCancel));
        }
    }

    [RelayCommand]
    private Task ComputeAsync()
    {
        if (!IsActive)
        {
            return Task.CompletedTask;
        }

        CancellationToken cancellationToken = computeRun.Restart();
        return RunReportedAsync(token => ComputeCoreAsync(TimeSpan.Zero, true, token), cancellationToken);
    }

    [RelayCommand]
    private void CancelCompute()
    {
        computeRun.Cancel();
    }

    private void ScheduleCompute(TimeSpan delay)
    {
        if (!IsActive)
        {
            return;
        }

        CancellationToken cancellationToken = computeRun.Restart();

        // RunReportedAsync reports every failure itself, so the task never faults and needs no observer.
        _ = RunReportedAsync(token => ComputeCoreAsync(delay, false, token), cancellationToken);
    }

    private async Task ComputeCoreAsync(TimeSpan delay, bool force, CancellationToken cancellationToken)
    {
        await Task.Delay(delay, cancellationToken);
        bool isLarge = Target.TargetLength > MaxAutoComputeCharacters;
        NeedsManualCompute = isLarge;
        if (isLarge && !force)
        {
            ClearResults();
            ManualComputeHint = $"Over {MaxAutoComputeCharacters:N0} characters. Press Compute to hash it.";
            return;
        }

        IReadOnlyList<HashResult> computed;
        ToolTargetSnapshot source;
        HashRunKey runKey;
        try
        {
            // The target is read when the run starts, so the rows always belong to one known text.
            source = Target.Capture();
            HashInput input = new(
                source.Target.Text,
                ToolOptions.ValueAt(ToolEncodingCatalog.Encodings, SelectedInputEncodingIndex),
                IsHmac,
                HmacKey,
                ToolOptions.ValueAt(ToolEncodingCatalog.Encodings, SelectedKeyEncodingIndex));
            runKey = new HashRunKey(source.TextVersion, source.Target.Span, input.Encoding, input.IsHmac, input.Key, input.KeyEncoding);

            // The rows already belong to this exact text and these options, so hashing again would change nothing.
            if (!force && runKey == lastRun)
            {
                return;
            }

            computed = await Task.Run(() => Compute(input, cancellationToken), cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsUserFacing(exception))
        {
            ClearResults();
            throw;
        }

        cancellationToken.ThrowIfCancellationRequested();
        results = computed;
        resultSource = source;
        lastRun = runKey;
        BuildRows();
        ManualComputeHint = string.Empty;
    }

    private IReadOnlyList<HashResult> Compute(HashInput input, CancellationToken cancellationToken)
    {
        byte[] data = ToolEncodingConverter.GetBytes(input.Text, input.Encoding);
        if (!input.IsHmac)
        {
            return hashService.ComputeAll(data, cancellationToken);
        }

        byte[] key = ToolEncodingConverter.GetBytes(input.Key, input.KeyEncoding);
        return hashService.ComputeAllHmac(key, data, cancellationToken);
    }

    private void ClearResults()
    {
        results = [];
        resultSource = null;
        lastRun = null;
        BuildRows();
        ManualComputeHint = string.Empty;
    }

    private void BuildRows()
    {
        ToolEncodingFormat format = ToolOptions.ValueAt(ToolEncodingCatalog.Formats, SelectedOutputFormatIndex);
        allRows = [.. results.Select(result => new HashRowViewModel(result, format, CopyRow, ReplaceWithRow))];
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string filter = Filter.Trim();
        Rows = filter.Length == 0 ? allRows : [.. allRows.Where(row => row.Matches(filter))];
        if (allRows.Count == 0)
        {
            CountText = string.Empty;
            CountDescription = string.Empty;
            return;
        }

        bool isFiltered = Rows.Count != allRows.Count;
        CountText = isFiltered ? $"{Rows.Count}/{allRows.Count}" : $"{allRows.Count}";
        CountDescription = isFiltered ? $"{Rows.Count} of {allRows.Count} algorithms" : $"{allRows.Count} algorithms";
    }

    private void CopyRow(HashRowViewModel row)
    {
        RunReported(() => clipboard.SetText(row.Value));
    }

    private void ReplaceWithRow(HashRowViewModel row)
    {
        RunReported(() =>
        {
            ToolTargetSnapshot source = resultSource ?? throw new InvalidOperationException("The hashes have no source text.");
            Target.Replace(source, row.Value);

            // The replaced text is a new target, so the rows are made again for it.
            ScheduleCompute(TimeSpan.Zero);
        });
    }

    private sealed record HashInput(string Text, ToolEncoding Encoding, bool IsHmac, string Key, ToolEncoding KeyEncoding);

    /// <summary>Which text version, span and options the current rows were made from; cleared with the rows because it holds the HMAC key.</summary>
    private sealed record HashRunKey(long TextVersion, ScriptTextSpan Span, ToolEncoding Encoding, bool IsHmac, string Key, ToolEncoding KeyEncoding);
}
