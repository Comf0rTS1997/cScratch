using System.Globalization;
using Microsoft.ClearScript;
using Microsoft.ClearScript.V8;

namespace cScratch.Core.Scripting;

/// <summary>One long-lived V8 engine per script, mirroring the original JSContext per script.</summary>
internal sealed class ScriptRuntime : IDisposable
{
    private const string MissingMainMessage = "TypeError: main is not a function";
    private const string TimeoutMessageFormat = "Script timed out after {0} seconds.";

    private readonly Script script;
    private readonly TimeSpan timeout;
    private readonly V8ScriptEngine engine;
    private readonly ScriptObject run;

    private ScriptRuntime(Script script, ScriptModuleLoader modules, V8ScriptEngine engine, TimeSpan timeout)
    {
        this.script = script;
        this.engine = engine;
        this.timeout = timeout;

        engine.AccessContext = ScriptBridge.HostAccessContext;
        Func<string, string?> loadModule = ScriptModuleGateway.CreateLoader(script, modules);
        run = Guard(() => CreateRunFunction(loadModule));
    }

    /// <summary>Evaluates the script source once; on failure disposes the engine and throws ScriptRunException.</summary>
    public static ScriptRuntime Start(Script script, ScriptModuleLoader modules, ScriptEngineFactory engines, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(engines);

        V8ScriptEngine engine = engines.CreateEngine();
        bool started = false;
        try
        {
            ScriptRuntime runtime = new(script, modules, engine, timeout);
            runtime.Guard(() => runtime.ExecuteScript());
            started = true;
            return runtime;
        }
        finally
        {
            if (!started)
            {
                engine.Dispose();
            }
        }
    }

    /// <summary>Calls the script's global main with a state object over the execution; throws ScriptRunException on failure.</summary>
    public void Run(ScriptExecution execution)
    {
        ArgumentNullException.ThrowIfNull(execution);

        object hasMain = Guard(() => run.Invoke(false, execution));
        if (hasMain is not true)
        {
            throw new ScriptRunException(MissingMainMessage);
        }
    }

    public void Dispose()
    {
        run.Dispose();
        engine.Dispose();
    }

    private static DocumentInfo Transient(string name)
    {
        return new DocumentInfo(name) { Flags = DocumentFlags.IsTransient };
    }

    private ScriptObject CreateRunFunction(Func<string, string?> loadModule)
    {
        using (ScriptObject setup = (ScriptObject)engine.Evaluate(Transient(ScriptBridge.DocumentName), ScriptBridge.Source))
        {
            return (ScriptObject)setup.Invoke(false, loadModule);
        }
    }

    private bool ExecuteScript()
    {
        engine.Execute(Transient(script.FilePath), script.Code);
        return true;
    }

    private T Guard<T>(Func<T> action)
    {
        using (ScriptWatchdog watchdog = ScriptWatchdog.Start(engine, timeout))
        {
            try
            {
                return action();
            }
            catch (Exception exception) when (exception is IScriptEngineException failure)
            {
                throw Translate(exception, failure, watchdog.HasFired);
            }
        }
    }

    private ScriptRunException Translate(Exception exception, IScriptEngineException failure, bool timedOut)
    {
        if (timedOut && exception is ScriptInterruptedException)
        {
            string message = string.Format(CultureInfo.InvariantCulture, TimeoutMessageFormat, timeout.TotalSeconds);
            return new ScriptRunException(message, exception);
        }

        return new ScriptRunException(failure.Message, exception, failure.IsFatal);
    }
}
