using System.Runtime.ExceptionServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Automation;

namespace cScratch.Editor;

/// <summary>Runs automation calls on the UI thread; XAML already calls providers there, so the hop only guards against a call that arrives on another thread.</summary>
internal sealed class CanvasEditorAutomationThread
{
    private const string UnavailableMessage = "The editor is shutting down and cannot answer automation calls.";
    private const string TimeoutMessage = "The UI thread did not answer an automation call in time.";

    /// <summary>Longest a caller off the UI thread waits, so a stuck UI thread cannot hang a screen reader forever.</summary>
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(10);

    private readonly DispatcherQueue queue;

    public CanvasEditorAutomationThread(DispatcherQueue queue)
    {
        ArgumentNullException.ThrowIfNull(queue);
        this.queue = queue;
    }

    public T Run<T>(Func<T> function)
    {
        ArgumentNullException.ThrowIfNull(function);
        if (queue.HasThreadAccess)
        {
            return function();
        }

        return RunOnQueue(function);
    }

    public void Run(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Run(() =>
        {
            action();
            return true;
        });
    }

    // The UI thread never blocks on the caller, so the wait cannot deadlock; the timeout only covers a UI thread that is busy for long.
    private T RunOnQueue<T>(Func<T> function)
    {
        T result = default!;
        ExceptionDispatchInfo? failure = null;
        // Not disposed, because after a timeout the queued work may still signal it.
        ManualResetEventSlim done = new(false);
        bool isQueued = queue.TryEnqueue(() =>
        {
            try
            {
                result = function();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                done.Set();
            }
        });

        if (!isQueued)
        {
            throw new ElementNotAvailableException(UnavailableMessage);
        }

        if (!done.Wait(CallTimeout))
        {
            throw new TimeoutException(TimeoutMessage);
        }

        failure?.Throw();
        return result;
    }
}
