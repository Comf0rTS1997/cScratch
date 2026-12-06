namespace cScratch.Core.Diff;

/// <summary>Line-level driver: trims the common ends and drops lines with no counterpart, which can never match, before Myers runs.</summary>
internal static class TextDiffLineMatcher
{
    /// <summary>Flags changed lines on both sides; returns false when cost limits forced a coarser alignment.</summary>
    public static bool Match(TextDiffInternedLines lines, Span<bool> leftChanged, Span<bool> rightChanged, TextDiffMyers myers, long workLimit)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(myers);

        ReadOnlySpan<int> left = lines.Left;
        ReadOnlySpan<int> right = lines.Right;
        int prefix = left.CommonPrefixLength(right);
        int suffix = CommonSuffixLength(left[prefix..], right[prefix..]);
        ReadOnlySpan<int> leftMiddle = left[prefix..^suffix];
        ReadOnlySpan<int> rightMiddle = right[prefix..^suffix];
        Span<bool> leftMiddleChanged = leftChanged.Slice(prefix, leftMiddle.Length);
        Span<bool> rightMiddleChanged = rightChanged.Slice(prefix, rightMiddle.Length);
        leftChanged.Clear();
        rightChanged.Clear();

        bool[] inLeft = Presence(leftMiddle, lines.IdCount);
        bool[] inRight = Presence(rightMiddle, lines.IdCount);
        int[] leftKept = KeepMatchable(leftMiddle, inRight, leftMiddleChanged);
        int[] rightKept = KeepMatchable(rightMiddle, inLeft, rightMiddleChanged);
        bool[] leftKeptChanged = new bool[leftKept.Length];
        bool[] rightKeptChanged = new bool[rightKept.Length];
        bool isExact = myers.Diff(Gather(leftMiddle, leftKept), Gather(rightMiddle, rightKept), leftKeptChanged, rightKeptChanged, workLimit);
        Scatter(leftKeptChanged, leftKept, leftMiddleChanged);
        Scatter(rightKeptChanged, rightKept, rightMiddleChanged);
        return isExact;
    }

    private static int CommonSuffixLength(ReadOnlySpan<int> left, ReadOnlySpan<int> right)
    {
        int length = 0;
        int max = Math.Min(left.Length, right.Length);
        while (length < max && left[^(length + 1)] == right[^(length + 1)])
        {
            length++;
        }

        return length;
    }

    private static bool[] Presence(ReadOnlySpan<int> ids, int idCount)
    {
        bool[] present = new bool[idCount];
        foreach (int id in ids)
        {
            present[id] = true;
        }

        return present;
    }

    /// <summary>Flags lines whose id is absent on the other side and returns the indices of the rest.</summary>
    private static int[] KeepMatchable(ReadOnlySpan<int> ids, bool[] presentOnOtherSide, Span<bool> changed)
    {
        int keptCount = 0;
        foreach (int id in ids)
        {
            keptCount += presentOnOtherSide[id] ? 1 : 0;
        }

        int[] kept = new int[keptCount];
        int next = 0;
        for (int index = 0; index < ids.Length; index++)
        {
            if (presentOnOtherSide[ids[index]])
            {
                kept[next++] = index;
                continue;
            }

            changed[index] = true;
        }

        return kept;
    }

    private static int[] Gather(ReadOnlySpan<int> ids, int[] indices)
    {
        int[] gathered = new int[indices.Length];
        for (int index = 0; index < indices.Length; index++)
        {
            gathered[index] = ids[indices[index]];
        }

        return gathered;
    }

    private static void Scatter(bool[] keptChanged, int[] kept, Span<bool> changed)
    {
        for (int index = 0; index < kept.Length; index++)
        {
            changed[kept[index]] = keptChanged[index];
        }
    }
}
