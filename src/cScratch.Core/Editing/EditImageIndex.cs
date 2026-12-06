namespace cScratch.Core.Editing;

/// <summary>Knows the document position and the payload of every object marker, and follows each text change without reading the text.</summary>
public sealed class EditImageIndex
{
    private const string MarkerCountMessage = "The tracked objects do not match the object markers of the text.";

    private readonly List<int> positions = [];
    private readonly List<IEditPayload?> payloads = [];

    public int Count => positions.Count;

    /// <summary>Document position of the marker with the given ordinal; markers are numbered in document order.</summary>
    public int GetPosition(int ordinal)
    {
        return positions[ordinal];
    }

    /// <summary>Payload of the marker, which is null when nothing is known about it.</summary>
    public IEditPayload? GetPayload(int ordinal)
    {
        return payloads[ordinal];
    }

    /// <summary>Number of markers before the position, which is also the ordinal of the first marker at or after it.</summary>
    public int CountBefore(int position)
    {
        int found = positions.BinarySearch(position);
        return found >= 0 ? found : ~found;
    }

    /// <summary>Ordinal of the marker at the position, or -1 when the character there is no marker.</summary>
    public int FindOrdinal(int position)
    {
        int found = positions.BinarySearch(position);
        return found >= 0 ? found : -1;
    }

    /// <summary>Forgets every payload and tracks each marker of the text as unknown, which repairs an index that lost step with its text.</summary>
    public void Rebuild(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        positions.Clear();
        payloads.Clear();
        foreach (int position in EditObjectMarker.IndexesIn(text))
        {
            positions.Add(position);
            payloads.Add(null);
        }
    }

    /// <summary>Attaches payloads to the markers a change removes; inserted markers without one take the removed marker at the same place.</summary>
    public IReadOnlyList<EditChange> Bind(IReadOnlyList<EditChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        if (IsUntouched(changes))
        {
            return changes;
        }

        List<EditChange> bound = new(changes.Count);
        foreach (EditChange change in changes)
        {
            bound.Add(BindChange(change));
        }

        return bound;
    }

    /// <summary>Updates the tracked markers for changes about to be applied; the changes carry the attachments of what they insert and nothing is touched when they do not match.</summary>
    public void Commit(IReadOnlyList<EditChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        if (changes.Count == 0 || IsUntouched(changes))
        {
            return;
        }

        int first = CountBefore(changes[0].Offset);
        List<int> movedPositions = [];
        List<IEditPayload?> movedPayloads = [];
        int index = first;
        int shift = 0;
        foreach (EditChange change in changes)
        {
            index = MoveBefore(change.Offset, index, shift, movedPositions, movedPayloads);
            int removedEnd = CountBefore(change.RemovedEnd);
            if (removedEnd - index != EditObjectMarker.Count(change.RemovedText))
            {
                throw new InvalidOperationException(MarkerCountMessage);
            }

            index = removedEnd;
            foreach (int marker in EditObjectMarker.IndexesIn(change.InsertedText))
            {
                movedPositions.Add(change.Offset + shift + marker);
                movedPayloads.Add(FindPayload(change.InsertedAttachments, marker));
            }

            shift += change.Delta;
        }

        MoveBefore(int.MaxValue, index, shift, movedPositions, movedPayloads);
        positions.RemoveRange(first, positions.Count - first);
        payloads.RemoveRange(first, payloads.Count - first);
        positions.AddRange(movedPositions);
        payloads.AddRange(movedPayloads);
    }

    private static bool HasMarker(EditChange change)
    {
        return EditObjectMarker.Contains(change.RemovedText) || EditObjectMarker.Contains(change.InsertedText);
    }

    private static IEditPayload? FindPayload(IReadOnlyList<EditAttachment> attachments, int index)
    {
        foreach (EditAttachment attachment in attachments)
        {
            if (attachment.Index == index)
            {
                return attachment.Payload;
            }
        }

        return null;
    }

    private static void AddIfKnown(List<EditAttachment> attachments, int index, IEditPayload? payload)
    {
        if (payload is not null)
        {
            attachments.Add(new EditAttachment(index, payload));
        }
    }

    private bool IsUntouched(IReadOnlyList<EditChange> changes)
    {
        return positions.Count == 0 && !changes.Any(HasMarker);
    }

    // Copies the markers from the ordinal on that lie before the limit, moved by the shift, and returns the ordinal where it stopped.
    private int MoveBefore(int limit, int ordinal, int shift, List<int> movedPositions, List<IEditPayload?> movedPayloads)
    {
        int index = ordinal;
        while (index < positions.Count && positions[index] < limit)
        {
            movedPositions.Add(positions[index] + shift);
            movedPayloads.Add(payloads[index]);
            index++;
        }

        return index;
    }

    private EditChange BindChange(EditChange change)
    {
        int first = CountBefore(change.Offset);
        int removedCount = CountBefore(change.RemovedEnd) - first;
        if (removedCount != EditObjectMarker.Count(change.RemovedText))
        {
            throw new InvalidOperationException(MarkerCountMessage);
        }

        IReadOnlyList<int> insertedIndexes = EditObjectMarker.IndexesIn(change.InsertedText);
        if (removedCount == 0 && insertedIndexes.Count == 0)
        {
            return change;
        }

        List<EditAttachment> removed = [];
        for (int index = 0; index < removedCount; index++)
        {
            AddIfKnown(removed, positions[first + index] - change.Offset, payloads[first + index]);
        }

        List<EditAttachment> inserted = [];
        for (int index = 0; index < insertedIndexes.Count; index++)
        {
            IEditPayload? payload = FindPayload(change.InsertedAttachments, insertedIndexes[index])
                ?? (index < removedCount ? payloads[first + index] : null);
            AddIfKnown(inserted, insertedIndexes[index], payload);
        }

        return change with { RemovedAttachments = removed, InsertedAttachments = inserted };
    }
}
