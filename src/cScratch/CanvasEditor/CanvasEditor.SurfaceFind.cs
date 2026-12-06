using cScratch.Core.Editing;
using cScratch.Core.Scripting;

namespace cScratch.Editor;

/// <summary>The find highlights: the matches in view are drawn behind the text and the current one is selected and centred.</summary>
public sealed partial class CanvasEditor
{
    private readonly CanvasEditorFindHighlights findHighlights = new();

    /// <summary>Highlights the matches in view, selects the current one and scrolls it to the centre above the bottom padding; an index outside the list only highlights.</summary>
    public void ShowFindMatches(IReadOnlyList<ScriptTextSpan> matches, int currentIndex)
    {
        ArgumentNullException.ThrowIfNull(matches);
        if (findHighlights.Show(matches, currentIndex) is { } current)
        {
            FindSelectAndCenter(current);
        }

        Surface.Invalidate();
    }

    public void ClearFindMatches()
    {
        findHighlights.Clear();
        Surface.Invalidate();
    }

    partial void DrawFindLayer(CanvasEditorFrame frame)
    {
        findHighlights.Draw(frame);
    }

    private void FindSelectAndCenter(ScriptTextSpan match)
    {
        EditSelection selection = new EditSelection(match.Start, match.Length).ClampTo(document.Length);
        SetCaret(EditCaret.FromSelection(selection), false);
        CenterPosition(selection.Start);
    }
}
