using cScratch.Core.Editing;
using cScratch.Core.Scripting;

namespace cScratch.Editor;

/// <summary>The find matches and the one that is current, drawn behind the text for the rows in view.</summary>
internal sealed class CanvasEditorFindHighlights
{
    /// <summary>Most matches highlighted at once; a view never holds more than a few hundred, so this only bounds a pathological query.</summary>
    private const int MaxHighlightedMatches = 1500;

    private const int NoCurrentMatch = -1;

    private IReadOnlyList<ScriptTextSpan> matches = Array.Empty<ScriptTextSpan>();
    private int currentIndex = NoCurrentMatch;

    /// <summary>Stores the matches and returns the current one, or null when the index points at none.</summary>
    public ScriptTextSpan? Show(IReadOnlyList<ScriptTextSpan> newMatches, int newCurrentIndex)
    {
        ArgumentNullException.ThrowIfNull(newMatches);
        matches = newMatches;
        currentIndex = newCurrentIndex >= 0 && newCurrentIndex < newMatches.Count ? newCurrentIndex : NoCurrentMatch;
        return currentIndex == NoCurrentMatch ? null : newMatches[currentIndex];
    }

    public void Clear()
    {
        matches = Array.Empty<ScriptTextSpan>();
        currentIndex = NoCurrentMatch;
    }

    public void Draw(CanvasEditorFrame frame)
    {
        if (matches.Count == 0 || frame.Rows.Count == 0)
        {
            return;
        }

        (int first, int count) = TextFindWindow.Locate(matches, frame.Rows[0].Start, frame.Rows[^1].EndWithLineBreak, MaxHighlightedMatches);
        for (int index = first; index < first + count; index++)
        {
            ScriptTextSpan match = matches[index];
            if (match.End <= frame.Document.Length)
            {
                frame.FillSpan(match.Start, match.End, index == currentIndex ? frame.Colors.FindCurrent : frame.Colors.FindMatch);
            }
        }
    }
}
