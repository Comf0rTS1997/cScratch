namespace cScratch.Core.Diff;

/// <summary>Cheap O(n) line similarity: the Dice coefficient of character bigram multisets, counted in a small hashed table.</summary>
internal sealed class TextDiffSimilarity
{
    private const int TableBits = 12;
    private const int TableSize = 1 << TableBits;
    private const int HashShift = 32 - TableBits;
    private const uint PreviousMultiplier = 0x9E3779B1;
    private const uint MixMultiplier = 0x85EBCA6B;
    private const int MinimumBigramLength = 2;
    private const double Identical = 1;
    private const double Unrelated = 0;
    private const double DiceNumerator = 2.0;

    private readonly int[] counts = new int[TableSize];
    private readonly bool ignoreCase;

    public TextDiffSimilarity(bool ignoreCase)
    {
        this.ignoreCase = ignoreCase;
    }

    /// <summary>Returns a ratio from 0 (nothing shared) to 1 (same bigrams); hash collisions can only raise it slightly.</summary>
    public double Ratio(ReadOnlySpan<char> first, ReadOnlySpan<char> second)
    {
        if (first.Length < MinimumBigramLength || second.Length < MinimumBigramLength)
        {
            StringComparison comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return first.Equals(second, comparison) ? Identical : Unrelated;
        }

        for (int index = 1; index < first.Length; index++)
        {
            counts[Bucket(first[index - 1], first[index])]++;
        }

        int shared = 0;
        for (int index = 1; index < second.Length; index++)
        {
            ref int count = ref counts[Bucket(second[index - 1], second[index])];
            if (count > 0)
            {
                count--;
                shared++;
            }
        }

        for (int index = 1; index < first.Length; index++)
        {
            counts[Bucket(first[index - 1], first[index])] = 0;
        }

        return DiceNumerator * shared / (first.Length - 1 + second.Length - 1);
    }

    private int Bucket(char previous, char current)
    {
        uint mixed = (Fold(previous) * PreviousMultiplier) ^ Fold(current);
        return (int)((mixed * MixMultiplier) >> HashShift);
    }

    private uint Fold(char character)
    {
        return ignoreCase ? char.ToUpperInvariant(character) : character;
    }
}
