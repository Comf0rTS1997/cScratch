using cScratch.Core.Editing;

namespace cScratch.Editor;

/// <summary>What the text input needs from the editor: the selection to type into, a way to apply what was typed or composed, and the editor's own paste.</summary>
internal interface ICanvasEditorTextTarget
{
    int TextLength { get; }

    EditSelection Selection { get; }

    bool IsEditingSuspended { get; }

    /// <summary>Applies typed or composed text that replaces a range and puts the caret at the given selection afterwards.</summary>
    void ApplyInputReplacement(int start, int length, string text, EditSelection selectionAfter);

    /// <summary>Redraws after the composition changed.</summary>
    void RequestRedraw();

    /// <summary>Pastes the clipboard through the editor, so the text box never pastes anything itself.</summary>
    void RequestPaste();

    /// <summary>Runs an input event handler so that a failure is reported instead of ending the process.</summary>
    void RunGuarded(Action action);
}
