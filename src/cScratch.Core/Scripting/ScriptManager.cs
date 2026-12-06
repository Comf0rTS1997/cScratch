using System.Collections.Immutable;
using cScratch.Core.Search;
using cScratch.Core.Settings;

namespace cScratch.Core.Scripting;

/// <summary>Loads scripts and runs them on a background thread, one operation at a time.</summary>
public sealed class ScriptManager : IScriptManager
{
    /// <summary>Wall-clock budget for a single script evaluation or main() call, sized for multi-megabyte documents.</summary>
    public const int DefaultTimeoutSeconds = 30;

    private const string ReloadedMessage = "Scripts reloaded.";

    private readonly IScriptSearch search;
    private readonly ScriptLoader loader;
    private readonly ScriptRunner runner;

    // The shared V8 runtime and its engines are used one call at a time, so loads, reloads and runs all queue on this gate.
    private readonly SemaphoreSlim gate = new(1, 1);

    private volatile IReadOnlyList<Script> scripts = ImmutableArray<Script>.Empty;
    private volatile Script? lastScript;

    public ScriptManager(ScriptPaths paths, IAppSettingsStore settingsStore, IScriptSearch search)
        : this(paths, settingsStore, search, TimeSpan.FromSeconds(DefaultTimeoutSeconds))
    {
    }

    internal ScriptManager(ScriptPaths paths, IAppSettingsStore settingsStore, IScriptSearch search, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(settingsStore);
        ArgumentNullException.ThrowIfNull(search);

        this.search = search;
        loader = new ScriptLoader(paths, settingsStore);
        runner = new ScriptRunner(new ScriptModuleLoader(paths.BuiltInFolder), new ScriptEngineFactory(ScriptEngineLimits.Default), timeout, PostMessage);
    }

    public event EventHandler<ScriptMessage>? MessagePosted;

    public IReadOnlyList<Script> Scripts => scripts;

    public Script? LastScript => lastScript;

    public Task LoadAsync()
    {
        return RunExclusiveAsync(LoadScripts);
    }

    public Task ReloadAsync()
    {
        return RunExclusiveAsync(ReloadScripts);
    }

    public IReadOnlyList<Script> Search(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return search.Search(scripts, query);
    }

    public Task<ScriptRunResult> RunAsync(Script script, ScriptInput input)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(input);

        return RunExclusiveAsync(() => RunScript(script, input));
    }

    private void LoadScripts()
    {
        runner.DisposeRuntimes();
        scripts = loader.LoadAll(PostMessage);
    }

    private void ReloadScripts()
    {
        lastScript = null;
        LoadScripts();
        PostMessage(new ScriptMessage(ScriptMessageKind.Success, ReloadedMessage));
    }

    private ScriptRunResult RunScript(Script script, ScriptInput input)
    {
        lastScript = script;
        return runner.Run(script, input);
    }

    private async Task RunExclusiveAsync(Action work)
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await Task.Run(work).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<T> RunExclusiveAsync<T>(Func<T> work)
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            return await Task.Run(work).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private void PostMessage(ScriptMessage message)
    {
        MessagePosted?.Invoke(this, message);
    }
}
