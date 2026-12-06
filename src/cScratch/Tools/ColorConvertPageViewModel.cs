using cScratch.Core.Tools.Colors;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.Tools;

/// <summary>Convert color page: reads the editor target as one color and shows it in every format, refreshed while the page is visible.</summary>
public sealed partial class ColorConvertPageViewModel : ToolPageViewModel
{
    private const string ReplaceLabel = "Replace in editor";
    private const string BeginHint = "Select a hex or rgb color to begin.";
    private const string ReplaceWithoutResultMessage = "There is no converted color to put in the editor.";

    private static readonly TimeSpan InputTypingDelay = TimeSpan.FromMilliseconds(250);

    private readonly IColorConvertService service;
    private readonly IToolClipboard clipboard;
    private readonly ToolLatestRun refreshRun = new();
    private ToolTargetSnapshot? resultSource;

    public ColorConvertPageViewModel(ToolTargetTracker target, IColorConvertService service, IToolClipboard clipboard)
        : base(target)
    {
        this.service = service;
        this.clipboard = clipboard;
        Output = new ColorConvertOutputViewModel(CopyValue, new ColorConvertOutputAction(ReplaceLabel, ReplaceWithValue));
        Hint = string.Empty;
    }

    public ColorConvertOutputViewModel Output { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHint))]
    public partial string Hint { get; private set; }

    public bool HasHint => Hint.Length > 0;

    protected override void OnActivated()
    {
        Schedule(TimeSpan.Zero);
    }

    protected override void OnDeactivated()
    {
        refreshRun.Cancel();
        ClearResult();
        Hint = string.Empty;
        ClearError();
    }

    protected override void OnTargetChanged()
    {
        Schedule(InputTypingDelay);
    }

    private void Schedule(TimeSpan delay)
    {
        if (!IsActive)
        {
            return;
        }

        CancellationToken cancellationToken = refreshRun.Restart();
        if (delay == TimeSpan.Zero)
        {
            RunReported(ShowTargetColor);
            return;
        }

        _ = RefreshAfterDelayAsync(delay, cancellationToken);
    }

    private async Task RefreshAfterDelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // A newer change of the target superseded this refresh.
            return;
        }

        if (IsActive && !cancellationToken.IsCancellationRequested)
        {
            RunReported(ShowTargetColor);
        }
    }

    private void ShowTargetColor()
    {
        if (!Target.HasSingleTarget)
        {
            ShowHint(ToolMessages.SingleTarget);
            return;
        }

        // The length is known without reading the text, so a large document is never read to look for a color.
        if (Target.TargetLength > ColorConvertParser.MaxTextLength)
        {
            ShowHint(BeginHint);
            return;
        }

        ToolTargetSnapshot source = Target.Capture();
        if (!service.TryConvert(source.Target.Text, out ColorConvertResult? result, out _))
        {
            ShowHint(BeginHint);
            return;
        }

        Hint = string.Empty;
        resultSource = source;
        Output.Show(result);
    }

    private void ShowHint(string hint)
    {
        ClearResult();
        Hint = hint;
    }

    private void ClearResult()
    {
        resultSource = null;
        Output.Clear();
    }

    private void CopyValue(string value)
    {
        RunReported(() => clipboard.SetText(value));
    }

    private void ReplaceWithValue(string value)
    {
        RunReported(() =>
        {
            ToolTargetSnapshot source = resultSource ?? throw new InvalidOperationException(ReplaceWithoutResultMessage);
            Target.Replace(source, value);

            // The replaced text is a new target, so the formats are made again for it.
            Schedule(TimeSpan.Zero);
        });
    }
}
