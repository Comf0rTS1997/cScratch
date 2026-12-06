using Microsoft.ClearScript;

namespace cScratch.Core.Scripting;

/// <summary>Interrupts an engine once a guarded call outlives its time budget.</summary>
internal sealed class ScriptWatchdog : IDisposable
{
    private readonly Lock gate = new();
    private readonly ScriptEngine engine;
    private readonly Timer timer;
    private bool stopped;
    private bool fired;

    private ScriptWatchdog(ScriptEngine engine, TimeSpan timeout)
    {
        this.engine = engine;
        timer = new Timer(OnElapsed, null, timeout, Timeout.InfiniteTimeSpan);
    }

    /// <summary>True when the budget ran out and the engine was interrupted.</summary>
    public bool HasFired
    {
        get
        {
            lock (gate)
            {
                return fired;
            }
        }
    }

    public static ScriptWatchdog Start(ScriptEngine engine, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(engine);
        return new ScriptWatchdog(engine, timeout);
    }

    public void Dispose()
    {
        // Taken under the gate so no interrupt can land after the guarded call has returned.
        lock (gate)
        {
            stopped = true;
        }

        timer.Dispose();
    }

    private void OnElapsed(object? state)
    {
        lock (gate)
        {
            if (stopped)
            {
                return;
            }

            fired = true;
            engine.Interrupt();
        }
    }
}
