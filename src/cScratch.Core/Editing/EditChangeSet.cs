namespace cScratch.Core.Editing;

/// <summary>Helpers for ascending, non-overlapping changes whose offsets all refer to the text before the set is applied.</summary>
public static class EditChangeSet
{
    public static IReadOnlyList<EditChange> Diff(string oldText, string newText)
    {
        ArgumentNullException.ThrowIfNull(oldText);
        return Narrow(oldText, 0, oldText.Length, newText);
    }

    /// <summary>Change that replaces text[start, start + length) with replacement, narrowed to the characters that differ.</summary>
    public static IReadOnlyList<EditChange> Narrow(string text, int start, int length, string replacement)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(replacement);
        EditTextChange change = EditTextDiff.Compute(text.AsSpan(start, length), replacement);
        if (change.IsEmpty)
        {
            return [];
        }

        return [new EditChange(start + change.Start, text.Substring(start + change.Start, change.OldLength), replacement.Substring(change.Start, change.NewLength))];
    }

    /// <summary>Narrows each replacement of ascending, non-overlapping spans and drops the ones that change nothing.</summary>
    public static IReadOnlyList<EditChange> FromReplacements(string text, IEnumerable<(int Start, int Length, string Replacement)> replacements)
    {
        ArgumentNullException.ThrowIfNull(replacements);
        return replacements.SelectMany(replacement => Narrow(text, replacement.Start, replacement.Length, replacement.Replacement)).ToArray();
    }

    /// <summary>Applies the changes, failing loudly when a change's removed text does not match the text it claims to replace.</summary>
    public static string Apply(string text, IReadOnlyList<EditChange> changes)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(changes);
        int copied = 0;
        foreach (EditChange change in changes)
        {
            if (change.Offset < copied || change.RemovedEnd > text.Length || !text.AsSpan(change.Offset, change.RemovedText.Length).SequenceEqual(change.RemovedText))
            {
                throw new InvalidOperationException($"Change at {change.Offset} does not match the text it replaces.");
            }

            copied = change.RemovedEnd;
        }

        // One exact-size copy keeps undo on multi-megabyte documents to a single pass.
        return string.Create(text.Length + changes.Sum(change => change.Delta), (text, changes), static (destination, state) => Copy(destination, state.text, state.changes));
    }

    private static void Copy(Span<char> destination, string text, IReadOnlyList<EditChange> changes)
    {
        int copied = 0;
        int written = 0;
        foreach (EditChange change in changes)
        {
            text.AsSpan(copied, change.Offset - copied).CopyTo(destination[written..]);
            written += change.Offset - copied;
            change.InsertedText.CopyTo(destination[written..]);
            written += change.InsertedText.Length;
            copied = change.RemovedEnd;
        }

        text.AsSpan(copied).CopyTo(destination[written..]);
    }

    /// <summary>Returns the changes that undo the set, with offsets in the coordinates of the text after the set.</summary>
    public static IReadOnlyList<EditChange> Invert(IReadOnlyList<EditChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        List<EditChange> inverted = new(changes.Count);
        int shift = 0;
        foreach (EditChange change in changes)
        {
            inverted.Add(new EditChange(change.Offset + shift, change.InsertedText, change.RemovedText, change.InsertedAttachments, change.RemovedAttachments));
            shift += change.Delta;
        }

        return inverted;
    }
}
