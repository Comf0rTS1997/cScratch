namespace cScratch.Services;

/// <summary>The editing actions behind the Edit menu, implemented by the editor surface that owns the history, selections and clipboard handling.</summary>
public interface IEditorEditActions
{
    void Undo();

    void Redo();

    void Cut();

    void Copy();

    void Paste();

    void SelectAll();

    /// <summary>Keeps the current selection as a mark so the next selection starts a new one.</summary>
    void AddSelection();
}
