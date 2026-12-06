using cScratch.Core.Scripting;

namespace cScratch.Core.Editing;

/// <summary>Picks the matches that touch a window of the text out of an ascending, non-overlapping match list.</summary>
public static class TextFindWindow
{
    /// <summary>First match that reaches past the position, or the count when none does.</summary>
    public static int FirstEndingAfter(IReadOnlyList<ScriptTextSpan> matches, int position)
    {
        ArgumentNullException.ThrowIfNull(matches);
        int low = 0;
        int high = matches.Count;
        while (low < high)
        {
            int middle = low + (high - low) / 2;
            if (matches[middle].End > position)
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

    /// <summary>Index and count of the matches that intersect [windowStart, windowEnd), limited to maxCount from the first one.</summary>
    public static (int First, int Count) Locate(IReadOnlyList<ScriptTextSpan> matches, int windowStart, int windowEnd, int maxCount)
    {
        ArgumentNullException.ThrowIfNull(matches);
        ArgumentOutOfRangeException.ThrowIfNegative(maxCount);
        int first = FirstEndingAfter(matches, windowStart);
        int count = 0;
        while (first + count < matches.Count && count < maxCount && matches[first + count].Start < windowEnd)
        {
            count++;
        }

        return (first, count);
    }
}
