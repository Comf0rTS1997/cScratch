using cScratch.Core.Editing;

namespace cScratch.Editor;

/// <summary>A drag that started in the editor, which lasts until the shell reports that it ended.</summary>
internal sealed class CanvasEditorDragSession
{
    public CanvasEditorDragSession(EditDropSource source, EditDropEffect allowed)
    {
        ArgumentNullException.ThrowIfNull(source);
        Source = source;
        Allowed = allowed;
    }

    public EditDropSource Source { get; }

    /// <summary>What the drag offers; a move is left out while editing is suspended.</summary>
    public EditDropEffect Allowed { get; }

    /// <summary>True once a drop onto this editor moved the text itself, so the source text must not be removed again.</summary>
    public bool IsMoveDropped { get; private set; }

    public void MarkMoveDropped()
    {
        IsMoveDropped = true;
    }
}
