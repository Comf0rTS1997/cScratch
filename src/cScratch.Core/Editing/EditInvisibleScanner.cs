using System.Globalization;

namespace cScratch.Core.Editing;

/// <summary>Finds the characters the editor marks in a window of the text, in one pass over only that window.</summary>
public static class EditInvisibleScanner
{
    /// <summary>Characters before this have no combining forms, so a pair of them is always two clusters and needs no segmentation.</summary>
    private const int ClusterFreeLimit = 0x0300;

    /// <summary>How many characters a slice should hold before and after its window, so the clusters the window starts and ends in are whole; the longest emoji sequences are well under it.</summary>
    public const int ClusterMargin = 64;

    /// <summary>Marks in [start, end) in ascending order, stopping after maxMarks; a mark that begins before end is reported whole.</summary>
    public static IReadOnlyList<EditInvisibleMark> Scan(string text, int start, int end, int maxMarks)
    {
        return ScanSlice(text, 0, start, end, maxMarks);
    }

    /// <summary>Like Scan for a slice that begins at the document position sliceStart; start, end and the reported positions are document positions.</summary>
    public static IReadOnlyList<EditInvisibleMark> ScanSlice(string slice, int sliceStart, int start, int end, int maxMarks)
    {
        ArgumentNullException.ThrowIfNull(slice);
        ArgumentOutOfRangeException.ThrowIfNegative(sliceStart);
        ArgumentOutOfRangeException.ThrowIfNegative(maxMarks);
        int windowStart = (int)Math.Clamp((long)start - sliceStart, 0, slice.Length);
        int windowEnd = (int)Math.Clamp((long)end - sliceStart, windowStart, slice.Length);
        List<EditInvisibleMark> marks = [];
        if (windowEnd == windowStart || maxMarks == 0)
        {
            return marks;
        }

        int index = AlignToClusterStart(slice, windowStart);
        while (index < windowEnd && marks.Count < maxMarks)
        {
            int length = GetClusterLength(slice, index);
            AddClusterMarks(slice, index, length, new EditTextWindow(windowStart, windowEnd), maxMarks, marks);
            index += length;
        }

        return sliceStart == 0 ? marks : ShiftMarks(marks, sliceStart);
    }

    private static List<EditInvisibleMark> ShiftMarks(List<EditInvisibleMark> marks, int offset)
    {
        for (int index = 0; index < marks.Count; index++)
        {
            EditInvisibleMark mark = marks[index];
            marks[index] = mark with { Position = mark.Position + offset };
        }

        return marks;
    }

    // The window may begin inside a cluster, and a joiner seen without its base would look stray, so the scan starts at the base.
    private static int AlignToClusterStart(string text, int start)
    {
        int limit = Math.Max(0, start - ClusterMargin);
        int index = start;
        while (index > limit && ContinuesCluster(text, index))
        {
            index--;
        }

        return index > 0 && char.IsLowSurrogate(text[index]) && char.IsHighSurrogate(text[index - 1]) ? index - 1 : index;
    }

    private static bool ContinuesCluster(string text, int index)
    {
        if (index > 0 && char.IsLowSurrogate(text[index]) && char.IsHighSurrogate(text[index - 1]))
        {
            return true;
        }

        return EditInvisibleCluster.ContinuesCluster(EditInvisibleCluster.ReadCodePoint(text, index, out _));
    }

    private static int GetClusterLength(string text, int index)
    {
        bool isSingle = text[index] < ClusterFreeLimit && (index + 1 == text.Length || text[index + 1] < ClusterFreeLimit);
        return isSingle ? 1 : StringInfo.GetNextTextElementLength(text.AsSpan(index));
    }

    private static void AddClusterMarks(string text, int clusterStart, int clusterLength, EditTextWindow window, int maxMarks, List<EditInvisibleMark> marks)
    {
        ReadOnlySpan<char> cluster = text.AsSpan(clusterStart, clusterLength);
        int offset = 0;
        while (offset < cluster.Length && clusterStart + offset < window.End && marks.Count < maxMarks)
        {
            int codePoint = EditInvisibleCluster.ReadCodePoint(cluster, offset, out int units);
            EditInvisibleKind kind = EditInvisibleClassifier.Classify(codePoint);
            if (kind != EditInvisibleKind.None && clusterStart + offset >= window.Start && !IsPartOfSequence(codePoint, kind, cluster, offset))
            {
                marks.Add(new EditInvisibleMark(clusterStart + offset, units, kind));
            }

            offset += units;
        }
    }

    // A character that opens its cluster has no base to belong to, so only later ones can be part of a sequence.
    private static bool IsPartOfSequence(int codePoint, EditInvisibleKind kind, ReadOnlySpan<char> cluster, int offset)
    {
        return kind == EditInvisibleKind.Invisible && offset > 0 && EditInvisibleCluster.IsPartOfSequence(codePoint, cluster);
    }
}
