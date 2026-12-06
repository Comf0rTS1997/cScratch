using cScratch.Services;

namespace cScratch.Editor;

/// <summary>The Edit menu actions; every failure is reported through OperationFailed like the key and pointer handlers do.</summary>
public sealed partial class CanvasEditor
{
    void IEditorEditActions.Undo()
    {
        Guard(ApplyUndo);
    }

    void IEditorEditActions.Redo()
    {
        Guard(ApplyRedo);
    }

    void IEditorEditActions.Cut()
    {
        Guard(CutSelection);
    }

    void IEditorEditActions.Copy()
    {
        Guard(() => TryCopySelection());
    }

    // The task never faults because GuardAsync reports failures itself, so it is safe to leave unobserved.
    void IEditorEditActions.Paste()
    {
        _ = GuardAsync(PasteClipboardAsync);
    }

    void IEditorEditActions.SelectAll()
    {
        Guard(SelectEverything);
    }
}
