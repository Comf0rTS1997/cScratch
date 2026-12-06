namespace cScratch.Core.Diff;

/// <summary>Growable parallel arrays of token ids and line-relative spans, reused across rows to avoid per-row allocations.</summary>
internal sealed class TextDiffTokenList
{
    private const int InitialCapacity = 64;

    private int[] ids = new int[InitialCapacity];
    private int[] starts = new int[InitialCapacity];
    private int[] lengths = new int[InitialCapacity];

    public int Count { get; private set; }

    public ReadOnlySpan<int> Ids => ids.AsSpan(0, Count);

    public int StartAt(int index)
    {
        return starts[index];
    }

    public int LengthAt(int index)
    {
        return lengths[index];
    }

    public void Clear()
    {
        Count = 0;
    }

    public void Add(int id, int start, int length)
    {
        if (Count == ids.Length)
        {
            int capacity = ids.Length * 2;
            Array.Resize(ref ids, capacity);
            Array.Resize(ref starts, capacity);
            Array.Resize(ref lengths, capacity);
        }

        ids[Count] = id;
        starts[Count] = start;
        lengths[Count] = length;
        Count++;
    }
}
