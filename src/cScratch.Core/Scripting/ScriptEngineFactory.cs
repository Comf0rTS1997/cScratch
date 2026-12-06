using Microsoft.ClearScript;
using Microsoft.ClearScript.V8;

namespace cScratch.Core.Scripting;

/// <summary>Creates V8 engines on one shared, lazily created V8 runtime; callers must serialize access.</summary>
internal sealed class ScriptEngineFactory : IDisposable
{
    /// <summary>Engine flags that open a TCP inspector listener or wait for a debugger; none may ever be set.</summary>
    internal const V8ScriptEngineFlags DebuggingEngineFlags =
        V8ScriptEngineFlags.EnableDebugging | V8ScriptEngineFlags.EnableRemoteDebugging | V8ScriptEngineFlags.AwaitDebuggerAndPauseOnStart;

    /// <summary>Runtime flags that open a TCP inspector listener; none may ever be set.</summary>
    internal const V8RuntimeFlags DebuggingRuntimeFlags = V8RuntimeFlags.EnableDebugging | V8RuntimeFlags.EnableRemoteDebugging;

    /// <summary>No debugging flags and no dynamic import(), so a script can neither be inspected over TCP nor pull in a remote module.</summary>
    internal const V8ScriptEngineFlags EngineFlags = V8ScriptEngineFlags.DisableGlobalMembers | V8ScriptEngineFlags.HideHostExceptions;

    internal const V8RuntimeFlags RuntimeFlags = V8RuntimeFlags.None;

    /// <summary>ClearScript's default loader can fetch modules from disk or over HTTP; no access flags means it loads nothing.</summary>
    internal const DocumentAccessFlags DocumentAccess = DocumentAccessFlags.None;

    private const ulong BytesPerKilobyte = 1024;
    private const ulong BytesPerMegabyte = BytesPerKilobyte * BytesPerKilobyte;

    private readonly ScriptEngineLimits limits;
    private V8Runtime? runtime;

    public ScriptEngineFactory(ScriptEngineLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        this.limits = limits;
    }

    /// <summary>Creates an engine without a debug port; require() is the only way in for other code.</summary>
    public V8ScriptEngine CreateEngine()
    {
        runtime ??= CreateRuntime();
        V8ScriptEngine engine = runtime.CreateScriptEngine(EngineFlags);
        engine.DocumentSettings = new DocumentSettings { AccessFlags = DocumentAccess };
        return engine;
    }

    /// <summary>Runs a full collection; V8 otherwise keeps a large run's garbage until some later script allocates.</summary>
    public void CollectGarbage()
    {
        runtime?.CollectGarbage(true);
    }

    /// <summary>Disposes the runtime so the next engine starts on a fresh one; dispose its engines first.</summary>
    public void Reset()
    {
        runtime?.Dispose();
        runtime = null;
    }

    public void Dispose()
    {
        Reset();
    }

    private V8Runtime CreateRuntime()
    {
        V8RuntimeConstraints constraints = new() { MaxOldSpaceSize = limits.MaxOldSpaceMegabytes };

        return new V8Runtime(constraints, RuntimeFlags)
        {
            MaxHeapSize = (UIntPtr)((ulong)limits.SoftHeapLimitMegabytes * BytesPerMegabyte),
            MaxStackUsage = (UIntPtr)((ulong)limits.MaxStackUsageKilobytes * BytesPerKilobyte)
        };
    }
}
