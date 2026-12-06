using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace cScratch.Core.Diff;

/// <summary>Patience anchoring: elements unique in both sequences, kept as their longest order-preserving chain.</summary>
internal static class TextDiffPatience
{
    private const int NoPrevious = -1;
    private const int Unique = 1;

    /// <summary>Returns ascending (A, B) index pairs of equal elements that occur exactly once on each side.</summary>
    public static List<(int A, int B)> FindAnchors(ReadOnlySpan<int> a, ReadOnlySpan<int> b, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Dictionary<int, Occurrence> occurrences = new(a.Length);
        foreach (int id in a)
        {
            CollectionsMarshal.GetValueRefOrAddDefault(occurrences, id, out _).CountA++;
        }

        for (int index = 0; index < b.Length; index++)
        {
            ref Occurrence entry = ref CollectionsMarshal.GetValueRefOrNullRef(occurrences, b[index]);
            if (Unsafe.IsNullRef(ref entry))
            {
                continue;
            }

            entry.CountB++;
            entry.IndexB = index;
        }

        cancellationToken.ThrowIfCancellationRequested();
        List<(int A, int B)> candidates = [];
        for (int index = 0; index < a.Length; index++)
        {
            Occurrence entry = occurrences[a[index]];
            if (entry.CountA == Unique && entry.CountB == Unique)
            {
                candidates.Add((index, entry.IndexB));
            }
        }

        return LongestIncreasingByB(candidates);
    }

    private static List<(int A, int B)> LongestIncreasingByB(List<(int A, int B)> candidates)
    {
        int[] tails = new int[candidates.Count];
        int[] previous = new int[candidates.Count];
        int length = 0;
        for (int candidate = 0; candidate < candidates.Count; candidate++)
        {
            int position = FirstTailNotBelow(candidates, tails, length, candidates[candidate].B);
            previous[candidate] = position > 0 ? tails[position - 1] : NoPrevious;
            tails[position] = candidate;
            if (position == length)
            {
                length++;
            }
        }

        List<(int A, int B)> anchors = new(length);
        for (int candidate = length == 0 ? NoPrevious : tails[length - 1]; candidate != NoPrevious; candidate = previous[candidate])
        {
            anchors.Add(candidates[candidate]);
        }

        anchors.Reverse();
        return anchors;
    }

    private static int FirstTailNotBelow(List<(int A, int B)> candidates, int[] tails, int length, int value)
    {
        int low = 0;
        int high = length;
        while (low < high)
        {
            int middle = low + ((high - low) / 2);
            if (candidates[tails[middle]].B < value)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private struct Occurrence
    {
        public int CountA;
        public int CountB;
        public int IndexB;
    }
}
