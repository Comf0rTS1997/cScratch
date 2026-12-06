namespace cScratch.Core.Editing;

/// <summary>Finds the minimal single-range change between two texts via common prefix and suffix.</summary>
public static class EditTextDiff
{
    private const int SuffixBlockLength = 256;

    public static EditTextChange Compute(string oldText, string newText)
    {
        ArgumentNullException.ThrowIfNull(oldText);
        ArgumentNullException.ThrowIfNull(newText);
        return Compute(oldText.AsSpan(), newText.AsSpan());
    }

    public static EditTextChange Compute(ReadOnlySpan<char> oldText, ReadOnlySpan<char> newText)
    {
        Overlap overlap = Measure(oldText, newText);
        return new EditTextChange(overlap.Prefix, overlap.Removed(oldText.Length), overlap.Inserted(newText.Length));
    }

    /// <summary>Like Compute, but when repeated characters make the change ambiguous it picks the alignment touching the anchor.</summary>
    public static EditTextChange ComputeAt(ReadOnlySpan<char> oldText, ReadOnlySpan<char> newText, EditSelection anchor)
    {
        Overlap overlap = Measure(oldText, newText);
        int removed = overlap.Removed(oldText.Length);
        int earliestStart = overlap.Prefix - (overlap.Suffix - overlap.ClampedSuffix);
        int preferredStart = Math.Min(overlap.Prefix, anchor.End);
        int start = preferredStart >= Math.Max(earliestStart, anchor.Start - removed) ? preferredStart : overlap.Prefix;
        return new EditTextChange(start, removed, overlap.Inserted(newText.Length));
    }

    public static bool Touches(EditTextChange change, EditSelection selection)
    {
        return change.Start <= selection.End && change.Start + change.OldLength >= selection.Start;
    }

    /// <summary>True when some minimal alignment of the change touches the selection, i.e. the edit happened at the selection.</summary>
    public static bool IsChangeAtSelection(string oldText, string newText, EditSelection selection)
    {
        ArgumentNullException.ThrowIfNull(oldText);
        ArgumentNullException.ThrowIfNull(newText);
        return Touches(ComputeAt(oldText, newText, selection), selection);
    }

    private static Overlap Measure(ReadOnlySpan<char> oldText, ReadOnlySpan<char> newText)
    {
        int shorter = Math.Min(oldText.Length, newText.Length);
        int prefix = oldText.CommonPrefixLength(newText);
        int suffix = CommonSuffixLength(oldText, newText, shorter);
        return new Overlap(prefix, suffix, Math.Min(suffix, shorter - prefix));
    }

    // Compares whole blocks with vectorized SequenceEqual so multi-megabyte texts stay cheap.
    private static int CommonSuffixLength(ReadOnlySpan<char> oldText, ReadOnlySpan<char> newText, int limit)
    {
        int length = 0;
        while (length < limit)
        {
            int block = Math.Min(SuffixBlockLength, limit - length);
            ReadOnlySpan<char> oldBlock = oldText.Slice(oldText.Length - length - block, block);
            ReadOnlySpan<char> newBlock = newText.Slice(newText.Length - length - block, block);
            if (!oldBlock.SequenceEqual(newBlock))
            {
                return length + CommonSuffixLengthWithin(oldBlock, newBlock);
            }

            length += block;
        }

        return length;
    }

    private static int CommonSuffixLengthWithin(ReadOnlySpan<char> oldBlock, ReadOnlySpan<char> newBlock)
    {
        int length = 0;
        while (length < oldBlock.Length && oldBlock[oldBlock.Length - 1 - length] == newBlock[newBlock.Length - 1 - length])
        {
            length++;
        }

        return length;
    }

    private readonly record struct Overlap(int Prefix, int Suffix, int ClampedSuffix)
    {
        public int Removed(int oldLength)
        {
            return oldLength - Prefix - ClampedSuffix;
        }

        public int Inserted(int newLength)
        {
            return newLength - Prefix - ClampedSuffix;
        }
    }
}
