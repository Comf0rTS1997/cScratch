using System.Diagnostics.CodeAnalysis;

namespace cScratch.Core.Editing;

/// <summary>Replaces RemovedText at Offset with InsertedText; Offset refers to the text before the change set is applied.</summary>
public sealed record EditChange(
    int Offset,
    string RemovedText,
    string InsertedText,
    IReadOnlyList<EditAttachment> RemovedAttachments,
    IReadOnlyList<EditAttachment> InsertedAttachments)
{
    public EditChange(int offset, string removedText, string insertedText)
        : this(offset, removedText, insertedText, [], [])
    {
    }

    public int RemovedEnd => Offset + RemovedText.Length;

    public int InsertedEnd => Offset + InsertedText.Length;

    public int Delta => InsertedText.Length - RemovedText.Length;

    /// <summary>Changed characters plus the weight of the payloads, which is what the history caps bound.</summary>
    public long Size => (long)RemovedText.Length + InsertedText.Length + WeightOf(RemovedAttachments) + WeightOf(InsertedAttachments);

    public bool IsEmpty => RemovedText.Length == 0 && InsertedText.Length == 0;

    public bool HasAttachments => RemovedAttachments.Count > 0 || InsertedAttachments.Count > 0;

    public static EditChange FromDiff(string oldText, string newText, EditTextChange change)
    {
        return new EditChange(
            change.Start,
            oldText.Substring(change.Start, change.OldLength),
            newText.Substring(change.Start, change.NewLength));
    }

    /// <summary>Compares the attachment lists by content, since the synthesized record equality would compare the list instances.</summary>
    public bool Equals(EditChange? other)
    {
        return other is not null
            && Offset == other.Offset
            && string.Equals(RemovedText, other.RemovedText, StringComparison.Ordinal)
            && string.Equals(InsertedText, other.InsertedText, StringComparison.Ordinal)
            && RemovedAttachments.SequenceEqual(other.RemovedAttachments)
            && InsertedAttachments.SequenceEqual(other.InsertedAttachments);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Offset, RemovedText, InsertedText, RemovedAttachments.Count, InsertedAttachments.Count);
    }

    /// <summary>Combines this change with the one applied right after it when their regions touch, keeping only the net difference.</summary>
    public bool TryMergeWithNext(EditChange next, [NotNullWhen(true)] out EditChange? merged)
    {
        ArgumentNullException.ThrowIfNull(next);

        // Which payload belongs to which character would be lost by the trimming below, so such steps stay separate.
        if (HasAttachments || next.HasAttachments || next.Offset > InsertedEnd || next.RemovedEnd < Offset)
        {
            merged = null;
            return false;
        }

        // Between this change and the next one, the union region is covered by InsertedText and next.RemovedText.
        int unionStart = Math.Min(Offset, next.Offset);
        string removed = string.Concat(
            next.RemovedText.AsSpan(0, Math.Max(0, Offset - next.Offset)),
            RemovedText,
            next.RemovedText.AsSpan(Math.Min(next.RemovedText.Length, InsertedEnd - next.Offset)));
        string inserted = string.Concat(
            InsertedText.AsSpan(0, Math.Max(0, next.Offset - Offset)),
            next.InsertedText,
            InsertedText.AsSpan(Math.Min(InsertedText.Length, next.RemovedEnd - Offset)));
        merged = Trim(unionStart, removed, inserted);
        return true;
    }

    private static long WeightOf(IReadOnlyList<EditAttachment> attachments)
    {
        long weight = 0;
        foreach (EditAttachment attachment in attachments)
        {
            weight += attachment.Payload.Weight;
        }

        return weight;
    }

    private static EditChange Trim(int offset, string removed, string inserted)
    {
        EditTextChange change = EditTextDiff.Compute(removed, inserted);
        return new EditChange(
            offset + change.Start,
            removed.Substring(change.Start, change.OldLength),
            inserted.Substring(change.Start, change.NewLength));
    }
}
