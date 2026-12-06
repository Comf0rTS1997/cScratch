using System.Globalization;

namespace cScratch.Core.Scripting;

/// <summary>Runs scripts against editor input and caches one runtime per script; callers must serialize access.</summary>
internal sealed class ScriptRunner
{
    private const string UnknownScriptName = "Unknown script";
    private const string ErrorMessageFormat = "[{0}] Error: {1}";
    private const string InvalidSelectionsMessage = "Selections must lie inside the text and must not overlap.";
    private const int LargeTextLength = 1 << 20;

    private readonly ScriptModuleLoader modules;
    private readonly ScriptEngineFactory engines;
    private readonly TimeSpan timeout;
    private readonly Action<ScriptMessage> messageSink;
    private readonly Dictionary<Script, ScriptRuntime> runtimes = [];

    public ScriptRunner(ScriptModuleLoader modules, ScriptEngineFactory engines, TimeSpan timeout, Action<ScriptMessage> messageSink)
    {
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(engines);
        ArgumentNullException.ThrowIfNull(messageSink);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);

        this.modules = modules;
        this.engines = engines;
        this.timeout = timeout;
        this.messageSink = messageSink;
    }

    public ScriptRunResult Run(Script script, ScriptInput input)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(input);

        IReadOnlyList<ScriptTextSpan> selections = OrderSelections(input);
        ScriptRuntime? runtime = TryGetRuntime(script);
        if (runtime is null)
        {
            return new ScriptRunResult([]);
        }

        ScriptRunResult result = selections.Count == 0
            ? RunOnFullText(runtime, script, input.FullText, input.CaretIndex)
            : RunOnSelections(runtime, script, input.FullText, selections);
        CollectGarbageAfterLargeRun(input, selections, result);
        return result;
    }

    /// <summary>Disposes every engine and the shared V8 runtime; the next run starts afresh.</summary>
    public void DisposeRuntimes()
    {
        foreach (ScriptRuntime runtime in runtimes.Values)
        {
            runtime.Dispose();
        }

        runtimes.Clear();
        engines.Reset();
    }

    private ScriptRunResult RunOnFullText(ScriptRuntime runtime, Script script, string fullText, int caretIndex)
    {
        ScriptExecution execution = new(null, fullText, caretIndex, messageSink);
        Execute(runtime, script, execution);

        List<ScriptReplacement> replacements = [];
        AddIfChanged(replacements, fullText, new ScriptTextSpan(0, fullText.Length), execution.Text);
        return new ScriptRunResult(replacements);
    }

    // Selection mode ignores fullText writes, as the original does.
    private ScriptRunResult RunOnSelections(ScriptRuntime runtime, Script script, string fullText, IReadOnlyList<ScriptTextSpan> selections)
    {
        List<ScriptReplacement> replacements = [];
        foreach (ScriptTextSpan span in selections)
        {
            ScriptExecution execution = new(fullText.Substring(span.Start, span.Length), fullText, null, messageSink);
            bool runtimeAlive = Execute(runtime, script, execution);
            AddIfChanged(replacements, fullText, span, execution.Text);
            if (!runtimeAlive)
            {
                break;
            }
        }

        return new ScriptRunResult(replacements);
    }

    private static ScriptTextSpan[] OrderSelections(ScriptInput input)
    {
        ScriptTextSpan[] spans = [.. input.Selections.OrderBy(span => span.Start)];
        int previousEnd = 0;
        foreach (ScriptTextSpan span in spans)
        {
            if (span.Start < previousEnd || span.Length < 0 || span.End > input.FullText.Length)
            {
                throw new ArgumentException(InvalidSelectionsMessage, nameof(input));
            }

            previousEnd = span.End;
        }

        return spans;
    }

    // Compares in place against the original text so no copy of the span is needed.
    private static void AddIfChanged(List<ScriptReplacement> replacements, string fullText, ScriptTextSpan span, string? result)
    {
        string newText = result ?? string.Empty;
        if (!fullText.AsSpan(span.Start, span.Length).SequenceEqual(newText))
        {
            replacements.Add(new ScriptReplacement(span, newText));
        }
    }

    // A full collection costs tens of milliseconds and returns hundreds of megabytes after multi-megabyte runs.
    private void CollectGarbageAfterLargeRun(ScriptInput input, IReadOnlyList<ScriptTextSpan> selections, ScriptRunResult result)
    {
        long inputLength = selections.Count == 0 ? input.FullText.Length : selections.Sum(span => (long)span.Length);
        long outputLength = result.Replacements.Sum(replacement => (long)replacement.NewText.Length);
        if (Math.Max(inputLength, outputLength) >= LargeTextLength)
        {
            engines.CollectGarbage();
        }
    }

    private ScriptRuntime? TryGetRuntime(Script script)
    {
        if (runtimes.TryGetValue(script, out ScriptRuntime? cached))
        {
            return cached;
        }

        try
        {
            ScriptRuntime runtime = ScriptRuntime.Start(script, modules, engines, timeout);
            runtimes.Add(script, runtime);
            return runtime;
        }
        catch (ScriptRunException exception)
        {
            Report(script, exception);
            return null;
        }
    }

    // Partial edits made before a failure still apply, matching the original; returns false once the runtime is gone.
    private bool Execute(ScriptRuntime runtime, Script script, ScriptExecution execution)
    {
        try
        {
            runtime.Run(execution);
            return true;
        }
        catch (ScriptRunException exception)
        {
            return Report(script, exception);
        }
    }

    // A fatal failure poisons the shared V8 runtime, so every engine on it is dropped; returns false in that case.
    private bool Report(Script script, ScriptRunException exception)
    {
        string name = script.Metadata.Name ?? UnknownScriptName;
        string text = string.Format(CultureInfo.InvariantCulture, ErrorMessageFormat, name, exception.Message);
        messageSink(new ScriptMessage(ScriptMessageKind.Error, text));
        if (exception.IsFatal)
        {
            DisposeRuntimes();
        }

        return !exception.IsFatal;
    }
}
