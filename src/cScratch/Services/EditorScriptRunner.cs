using cScratch.Core.Scripting;
using cScratch.Editor;
using cScratch.ViewModels;

namespace cScratch.Services;

public sealed class EditorScriptRunner : IScriptRunner
{
    public const string TextChangedMessage = "The text changed while the script was running, so the result wasn't applied.";
    public const string BusyMessage = "Another script or tool is still running.";

    private readonly IScriptManager scriptManager;
    private readonly IEditorHost editorHost;
    private readonly IEditorRunGate runGate;
    private readonly StatusBarViewModel status;

    public EditorScriptRunner(IScriptManager scriptManager, IEditorHost editorHost, IEditorRunGate runGate, StatusBarViewModel status)
    {
        this.scriptManager = scriptManager;
        this.editorHost = editorHost;
        this.runGate = runGate;
        this.status = status;
    }

    public async Task RunAsync(Script script)
    {
        ArgumentNullException.ThrowIfNull(script);
        if (!await runGate.TryRunAsync(() => RunExclusiveAsync(script)))
        {
            status.Enqueue(new ScriptMessage(ScriptMessageKind.Info, BusyMessage));
        }
    }

    private async Task RunExclusiveAsync(Script script)
    {
        IScratchEditorSurface editor = editorHost.Surface;
        ScriptInput input = editor.CaptureInput();
        long textVersion = editor.TextVersion;
        ScriptRunResult result;

        // The script can run for many seconds, and edits made meanwhile would invalidate its spans.
        using (editor.SuspendEditing())
        {
            result = await scriptManager.RunAsync(script, input);
        }

        if (result.Replacements.Count == 0)
        {
            return;
        }

        if (!editor.TryApplyReplacements(result.Replacements, textVersion))
        {
            status.Enqueue(new ScriptMessage(ScriptMessageKind.Error, TextChangedMessage));
        }
    }
}
