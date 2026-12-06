using System.Diagnostics;
using System.Runtime.InteropServices;
using cScratch.Core.Scripting;
using cScratch.ViewModels;

namespace cScratch.Services;

/// <summary>Shows failures that escaped every other handler as an Error status, keeping the app alive where that is safe.</summary>
public sealed class AppFailureReporter
{
    private const string UnobservedSource = "Unobserved task";

    private readonly StatusBarViewModel status;
    private readonly IUiDispatcher uiDispatcher;
    private readonly IAppLog log;

    public AppFailureReporter(StatusBarViewModel status, IUiDispatcher uiDispatcher, IAppLog log)
    {
        this.status = status;
        this.uiDispatcher = uiDispatcher;
        this.log = log;
    }

    /// <summary>Shows an exception raised on the UI thread, which the caller has already logged, and returns true when the app can safely keep running.</summary>
    public bool TryReportUnhandled(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (!IsRecoverable(exception))
        {
            Debug.WriteLine(exception.ToString());
            return false;
        }

        status.Enqueue(new ScriptMessage(ScriptMessageKind.Error, exception.Message));
        return true;
    }

    /// <summary>Reports a faulted task nobody awaited; this is raised on the finalizer thread.</summary>
    public void ReportUnobserved(AggregateException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        Exception first = exception.Flatten().InnerExceptions.FirstOrDefault() ?? exception;

        // The log gets the whole aggregate, while the status shows only the first message.
        log.WriteFailure(UnobservedSource, exception);

        // A false result only means the app is shutting down, so there is no status to show it in.
        if (!uiDispatcher.TryPost(() => status.Enqueue(new ScriptMessage(ScriptMessageKind.Error, first.Message))))
        {
            Debug.WriteLine(exception.ToString());
        }
    }

    /// <summary>Corrupted-state and runtime failures leave the process unreliable, so those still end it.</summary>
    private static bool IsRecoverable(Exception exception)
    {
        return exception is not (OutOfMemoryException
            or AccessViolationException
            or SEHException
            or InvalidProgramException
            or BadImageFormatException
            or TypeInitializationException
            or StackOverflowException);
    }
}
