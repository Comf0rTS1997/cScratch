using System.Numerics;

namespace cScratch.Core.Editing;

/// <summary>Heights of the paragraphs with prefix sums, so the top of any paragraph and the paragraph at any y are found in logarithmic time.</summary>
public sealed class EditHeightTree
{
    // Heights are kept in fixed point so updates add and subtract exactly and the sums never drift.
    private const double Scale = 1024.0;

    private readonly List<long> values = [];
    private long[] tree = [0];

    public int Count => values.Count;

    public double Total => ToHeight(Prefix(values.Count));

    public void Rebuild(IReadOnlyList<double> heights)
    {
        ArgumentNullException.ThrowIfNull(heights);
        values.Clear();
        foreach (double height in heights)
        {
            values.Add(ToFixed(height));
        }

        BuildTree();
    }

    /// <summary>Replaces oldCount heights from first with the new ones, which rebuilds the sums in linear time.</summary>
    public void Splice(int first, int oldCount, IReadOnlyList<double> newHeights)
    {
        ArgumentNullException.ThrowIfNull(newHeights);
        values.RemoveRange(first, oldCount);
        values.InsertRange(first, newHeights.Select(ToFixed));
        BuildTree();
    }

    public double GetHeight(int index)
    {
        return ToHeight(values[index]);
    }

    public void SetHeight(int index, double height)
    {
        long delta = ToFixed(height) - values[index];
        if (delta == 0)
        {
            return;
        }

        values[index] += delta;
        for (int node = index + 1; node < tree.Length; node += node & -node)
        {
            tree[node] += delta;
        }
    }

    /// <summary>Sum of the heights before the index, which is the top of that paragraph.</summary>
    public double GetTop(int index)
    {
        return ToHeight(Prefix(index));
    }

    /// <summary>Index of the paragraph whose extent holds y; clamps to the first and last paragraph.</summary>
    public int FindIndex(double y)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        long remaining = ToFixed(y);
        int position = 0;
        for (int step = (int)BitOperations.RoundUpToPowerOf2((uint)values.Count + 1) >> 1; step > 0; step >>= 1)
        {
            int next = position + step;
            if (next < tree.Length && tree[next] <= remaining)
            {
                remaining -= tree[next];
                position = next;
            }
        }

        return Math.Min(position, values.Count - 1);
    }

    private static long ToFixed(double height)
    {
        return (long)Math.Round(height * Scale);
    }

    private static double ToHeight(long value)
    {
        return value / Scale;
    }

    private long Prefix(int count)
    {
        long sum = 0;
        for (int node = count; node > 0; node -= node & -node)
        {
            sum += tree[node];
        }

        return sum;
    }

    private void BuildTree()
    {
        tree = new long[values.Count + 1];
        for (int index = 0; index < values.Count; index++)
        {
            tree[index + 1] += values[index];
            int parent = index + 1 + ((index + 1) & -(index + 1));
            if (parent < tree.Length)
            {
                tree[parent] += tree[index + 1];
            }
        }
    }
}
