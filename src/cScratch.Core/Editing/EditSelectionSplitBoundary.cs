using System.Globalization;

namespace cScratch.Core.Editing;

/// <summary>Moves a caret index onto the nearest boundary between user-perceived characters, so a split never cuts a surrogate pair or a grapheme cluster.</summary>
public static class EditSelectionSplitBoundary
{
    private const int MaxLookBack = 2048;
    private const char LineFeed = '\n';

    /// <summary>Clamps the index to the text; inside a cluster it moves to the nearer edge, and to the later one when both are equally near.</summary>
    public static int Snap(string text, int index)
    {
        ArgumentNullException.ThrowIfNull(text);
        int target = Math.Clamp(index, 0, text.Length);
        if (target == 0 || target == text.Length)
        {
            return target;
        }

        int position = FindWalkStart(text, target);
        while (position < target)
        {
            int next = position + StringInfo.GetNextTextElementLength(text.AsSpan(position));
            if (next > target)
            {
                return target - position < next - target ? position : next;
            }

            position = next;
        }

        return target;
    }

    // A line feed always ends a cluster, and the look-back bound keeps one huge line from being walked in full.
    private static int FindWalkStart(string text, int target)
    {
        int windowStart = Math.Max(0, target - MaxLookBack);
        int lineFeed = text.AsSpan(windowStart, target - windowStart).LastIndexOf(LineFeed);
        return lineFeed < 0 ? windowStart : windowStart + lineFeed + 1;
    }
}
