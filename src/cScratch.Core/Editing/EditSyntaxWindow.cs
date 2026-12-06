using cScratch.Core.Syntax;

namespace cScratch.Core.Editing;

public static class EditSyntaxWindow
{
    /// <summary>Shifts sorted, non-overlapping spans by spanOffset and keeps only their parts inside the window.</summary>
    public static IReadOnlyList<SyntaxSpan> Clip(IReadOnlyList<SyntaxSpan> spans, int spanOffset, EditTextWindow window)
    {
        ArgumentNullException.ThrowIfNull(spans);
        List<SyntaxSpan> clipped = [];
        for (int index = FindFirstEndingAfter(spans, window.Start - spanOffset); index < spans.Count; index++)
        {
            int start = spans[index].Start + spanOffset;
            if (start >= window.End)
            {
                break;
            }

            int clippedStart = Math.Max(start, window.Start);
            int clippedEnd = Math.Min(start + spans[index].Length, window.End);
            if (clippedEnd > clippedStart)
            {
                clipped.Add(new SyntaxSpan(clippedStart, clippedEnd - clippedStart, spans[index].Type));
            }
        }

        return clipped;
    }

    private static int FindFirstEndingAfter(IReadOnlyList<SyntaxSpan> spans, int position)
    {
        int low = 0;
        int high = spans.Count;
        while (low < high)
        {
            int middle = low + ((high - low) / 2);
            if (spans[middle].Start + spans[middle].Length > position)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        return low;
    }
}
