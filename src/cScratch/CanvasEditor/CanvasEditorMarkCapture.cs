using cScratch.Core.Editing;
using cScratch.Core.Scripting;

namespace cScratch.Editor;

/// <summary>Reads the marks and the current selection out of the document as the selections the shell works with.</summary>
internal static class CanvasEditorMarkCapture
{
    public static IReadOnlyList<ScratchEditorSelection> Capture(EditDocument document, EditMarkSet marks, EditSelection current)
    {
        List<ScratchEditorSelection> selections = new();
        foreach (EditSelectionSplitMark mark in marks.Marks)
        {
            Add(selections, document, mark.Span, mark.ColorIndex);
        }

        Add(selections, document, current, marks.NextColorIndex);
        return selections;
    }

    private static void Add(List<ScratchEditorSelection> selections, EditDocument document, EditSelection span, int colorIndex)
    {
        EditSelection clamped = span.ClampTo(document.Length);
        if (clamped.IsEmpty)
        {
            return;
        }

        string text = document.GetText(clamped.Start, clamped.Length);
        selections.Add(new ScratchEditorSelection(new ScriptTextSpan(clamped.Start, clamped.Length), text, colorIndex));
    }
}
