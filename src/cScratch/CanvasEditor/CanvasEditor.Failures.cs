using System.Runtime.ExceptionServices;

namespace cScratch.Editor;

public sealed partial class CanvasEditor
{
    public event EventHandler<Exception>? OperationFailed;

    /// <summary>Handler boundary: failures are reported through OperationFailed instead of crashing the process.</summary>
    private void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            ReportFailure(DescribeFailure(GetOperationName(action), exception));
        }
    }

    private async Task GuardAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            ReportFailure(DescribeFailure(GetOperationName(action), exception));
        }
    }

    private static Exception DescribeFailure(string operation, Exception exception)
    {
        return exception is ScratchEditorOperationException ? exception : new ScratchEditorOperationException(operation, exception);
    }

    // Lambdas compile to methods named after their enclosing method, so the name between the angle brackets says which handler failed.
    private static string GetOperationName(Delegate action)
    {
        string name = action.Method.Name;
        int close = name.IndexOf('>');
        return name.StartsWith('<') && close > 1 ? name[1..close] : name;
    }

    /// <summary>Raises OperationFailed, or rethrows with the original stack when nobody listens so the failure is never silent.</summary>
    private void ReportFailure(Exception exception)
    {
        EventHandler<Exception>? handlers = OperationFailed;
        if (handlers is null)
        {
            ExceptionDispatchInfo.Throw(exception);
        }

        handlers.Invoke(this, exception);
    }

    /// <summary>Runs on the UI thread now, or queues it there when called from another thread.</summary>
    private void RunOnUiThread(Action action)
    {
        if (DispatcherQueue.HasThreadAccess)
        {
            action();
            return;
        }

        // A full queue only happens while the window is shutting down, when there is no editor state left to update.
        DispatcherQueue.TryEnqueue(() => Guard(action));
    }
}
