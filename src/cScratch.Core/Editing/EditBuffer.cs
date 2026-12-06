namespace cScratch.Core.Editing;

/// <summary>Piece table that holds the document text, so typing at the caret costs the same on a 20 MB text as on a short one.</summary>
public sealed class EditBuffer
{
    /// <summary>Most pieces kept before the table is flattened into one, which bounds the cost of finding a position.</summary>
    public const int MaxPieces = 512;

    private const int MaxPiecewiseChanges = 8;
    private const int InitialAddCapacity = 1024;
    private const int MaxRetainedAddCapacity = 1 << 20;

    private readonly List<Piece> pieces = [];
    private string original;
    private char[] added = new char[InitialAddCapacity];
    private int addedLength;

    public EditBuffer(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        original = text;
        Length = text.Length;
        ResetPieces();
    }

    public int Length { get; private set; }

    public int PieceCount => pieces.Count;

    public static EditBuffer Empty()
    {
        return new EditBuffer(string.Empty);
    }

    public char CharAt(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Length);
        int offset = 0;
        foreach (Piece piece in pieces)
        {
            if (index < offset + piece.Length)
            {
                return GetSpan(piece)[index - offset];
            }

            offset += piece.Length;
        }

        throw new InvalidOperationException("The piece table is shorter than the text length.");
    }

    public string GetText(int start, int length)
    {
        ValidateRange(start, length);
        return string.Create(length, (this, start), static (destination, state) => state.Item1.CopyTo(state.start, destination));
    }

    public void CopyTo(int start, Span<char> destination)
    {
        ValidateRange(start, destination.Length);
        int offset = 0;
        int written = 0;
        foreach (Piece piece in pieces)
        {
            if (written == destination.Length)
            {
                return;
            }

            int pieceEnd = offset + piece.Length;
            if (start + written < pieceEnd)
            {
                int from = start + written - offset;
                int count = Math.Min(piece.Length - from, destination.Length - written);
                GetSpan(piece).Slice(from, count).CopyTo(destination[written..]);
                written += count;
            }

            offset = pieceEnd;
        }
    }

    public override string ToString()
    {
        return GetText(0, Length);
    }

    /// <summary>Throws when a change lies outside the text, is out of order, or does not remove the text it claims to.</summary>
    public void Validate(IReadOnlyList<EditChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        int previousEnd = 0;
        foreach (EditChange change in changes)
        {
            if (change.Offset < previousEnd || change.RemovedEnd > Length || !IsTextAt(change.Offset, change.RemovedText))
            {
                throw new InvalidOperationException($"Change at {change.Offset} does not match the text it replaces.");
            }

            previousEnd = change.RemovedEnd;
        }
    }

    /// <summary>Applies ascending, non-overlapping changes whose offsets refer to the text before the call.</summary>
    public void Apply(IReadOnlyList<EditChange> changes)
    {
        Validate(changes);
        if (changes.Count == 0)
        {
            return;
        }

        if (changes.Count > MaxPiecewiseChanges)
        {
            Reset(EditChangeSet.Apply(ToString(), changes));
            return;
        }

        for (int index = changes.Count - 1; index >= 0; index--)
        {
            Replace(changes[index].Offset, changes[index].RemovedText.Length, changes[index].InsertedText);
        }
    }

    public void Replace(int start, int length, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ValidateRange(start, length);
        if (length == 0 && text.Length == 0)
        {
            return;
        }

        int first = SplitAt(start);
        int last = length == 0 ? first : SplitAt(start + length);
        pieces.RemoveRange(first, last - first);
        if (text.Length > 0)
        {
            AppendAdded(text);
            pieces.Insert(first, new Piece(true, addedLength - text.Length, text.Length));
        }

        Length += text.Length - length;
        MergeAround(first);
        if (pieces.Count > MaxPieces)
        {
            Reset(ToString());
        }
    }

    private static bool CanJoin(Piece left, Piece right)
    {
        return left.IsAdded == right.IsAdded && left.Start + left.Length == right.Start;
    }

    private ReadOnlySpan<char> GetSpan(Piece piece)
    {
        return piece.IsAdded ? added.AsSpan(piece.Start, piece.Length) : original.AsSpan(piece.Start, piece.Length);
    }

    private void ValidateRange(int start, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        if ((long)start + length > Length)
        {
            throw new ArgumentOutOfRangeException(nameof(length), length, "The range reaches past the end of the text.");
        }
    }

    private bool IsTextAt(int start, string text)
    {
        return start + text.Length <= Length && string.Equals(GetText(start, text.Length), text, StringComparison.Ordinal);
    }

    private void Reset(string text)
    {
        original = text;
        Length = text.Length;
        addedLength = 0;
        if (added.Length > MaxRetainedAddCapacity)
        {
            added = new char[InitialAddCapacity];
        }

        ResetPieces();
    }

    private void ResetPieces()
    {
        pieces.Clear();
        if (Length > 0)
        {
            pieces.Add(new Piece(false, 0, Length));
        }
    }

    private void AppendAdded(string text)
    {
        if (addedLength + text.Length > added.Length)
        {
            Array.Resize(ref added, Math.Max(added.Length * 2, addedLength + text.Length));
        }

        text.CopyTo(0, added, addedLength, text.Length);
        addedLength += text.Length;
    }

    // Splits the piece that spans the position, so a piece boundary exists there, and returns the index of the piece that starts at it.
    private int SplitAt(int position)
    {
        int offset = 0;
        for (int index = 0; index < pieces.Count; index++)
        {
            if (position == offset)
            {
                return index;
            }

            Piece piece = pieces[index];
            if (position < offset + piece.Length)
            {
                int head = position - offset;
                pieces[index] = piece with { Length = head };
                pieces.Insert(index + 1, new Piece(piece.IsAdded, piece.Start + head, piece.Length - head));
                return index + 1;
            }

            offset += piece.Length;
        }

        return pieces.Count;
    }

    private void MergeAround(int index)
    {
        TryJoin(index);
        TryJoin(index - 1);
    }

    private void TryJoin(int leftIndex)
    {
        if (leftIndex < 0 || leftIndex + 1 >= pieces.Count || !CanJoin(pieces[leftIndex], pieces[leftIndex + 1]))
        {
            return;
        }

        pieces[leftIndex] = pieces[leftIndex] with { Length = pieces[leftIndex].Length + pieces[leftIndex + 1].Length };
        pieces.RemoveAt(leftIndex + 1);
    }
    private readonly record struct Piece(bool IsAdded, int Start, int Length);
}
