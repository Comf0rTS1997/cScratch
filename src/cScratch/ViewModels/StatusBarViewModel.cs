using System.Diagnostics;
using cScratch.Core.Scripting;
using cScratch.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.ViewModels;

/// <summary>The message queue behind the command pill: Normal shows nothing, other messages queue and show for a fixed time each, and wait while the picker is open.</summary>
public sealed partial class StatusBarViewModel : ObservableObject
{
    public const string NormalText = "";

    private const int MessageDurationSeconds = 10;
    private const string CommandSource = "Command";
    private const string ApplicationSource = "Application";

    private readonly Queue<QueuedStatus> pending = new();
    private readonly IOneShotTimer timer;
    private readonly IAppLog log;
    private bool isShowingQueuedStatus;
    private bool isPaused;

    public StatusBarViewModel(IOneShotTimer timer, IAppLog log)
    {
        this.timer = timer;
        this.log = log;
        this.timer.Elapsed += OnTimerElapsed;
        Kind = StatusKind.Normal;
        Text = NormalText;
    }

    [ObservableProperty]
    public partial StatusKind Kind { get; private set; }

    [ObservableProperty]
    public partial string Text { get; private set; }

    public void ShowNormal()
    {
        ShowImmediately(StatusKind.Normal, NormalText);
    }

    /// <summary>Drops the message that was showing, which the user has seen, and keeps new ones queued while the picker is open and the pill is hidden.</summary>
    public void Pause()
    {
        if (isPaused)
        {
            return;
        }

        isPaused = true;
        ShowImmediatelyKeepingQueue();
    }

    /// <summary>Shows the messages that queued up while the picker was open, one after another.</summary>
    public void Resume()
    {
        if (!isPaused)
        {
            return;
        }

        isPaused = false;
        ShowNextQueued();
    }

    public void Enqueue(ScriptMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        pending.Enqueue(new QueuedStatus(ToStatusKind(message.Kind), message.Text));
        ShowNextQueued();
    }

    public void ShowFailure(Exception exception)
    {
        ShowFailure(ApplicationSource, exception);
    }

    /// <summary>Shows the failure as an Error status and records it, with the source that names where it came from, in the log.</summary>
    public void ShowFailure(string source, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(exception);
        Debug.WriteLine(exception.ToString());
        log.WriteFailure(source, exception);
        Enqueue(new ScriptMessage(ScriptMessageKind.Error, exception.Message));
    }

    /// <summary>Runs the action and shows any exception it throws as an Error status.</summary>
    public void RunAndReport(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        try
        {
            action();
        }
        catch (Exception exception)
        {
            ShowFailure(CommandSource, exception);
        }
    }

    /// <summary>Awaits the action and shows any exception it throws as an Error status.</summary>
    public async Task RunAndReportAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            ShowFailure(CommandSource, exception);
        }
    }

    private static StatusKind ToStatusKind(ScriptMessageKind kind)
    {
        return kind switch
        {
            ScriptMessageKind.Info => StatusKind.Info,
            ScriptMessageKind.Error => StatusKind.Error,
            ScriptMessageKind.Success => StatusKind.Success,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown script message kind.")
        };
    }

    private void ShowImmediately(StatusKind kind, string text)
    {
        timer.Stop();
        isShowingQueuedStatus = false;
        pending.Clear();
        Display(kind, text);
    }

    private void ShowImmediatelyKeepingQueue()
    {
        timer.Stop();
        isShowingQueuedStatus = false;
        Display(StatusKind.Normal, NormalText);
    }

    private void ShowNextQueued()
    {
        if (isShowingQueuedStatus || isPaused)
        {
            return;
        }

        if (!pending.TryDequeue(out QueuedStatus next))
        {
            Display(StatusKind.Normal, NormalText);
            return;
        }

        isShowingQueuedStatus = true;
        Display(next.Kind, next.Text);
        timer.Start(TimeSpan.FromSeconds(MessageDurationSeconds));
    }

    private void Display(StatusKind kind, string text)
    {
        Kind = kind;
        Text = text;
    }

    private void OnTimerElapsed(object? sender, EventArgs e)
    {
        isShowingQueuedStatus = false;
        ShowNextQueued();
    }

    private readonly record struct QueuedStatus(StatusKind Kind, string Text);
}
