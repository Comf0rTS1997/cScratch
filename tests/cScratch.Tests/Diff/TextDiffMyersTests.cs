using cScratch.Core.Diff;

namespace cScratch.Tests.Diff;

public sealed class TextDiffMyersTests
{
    private const int Seed = 1986;
    private const int Iterations = 3000;
    private const int MaxLength = 40;
    private const int MaxAlphabet = 6;
    private const int ExactGapLength = 64;
    private const int MaxStarvedWork = 40;
    private const int LongLength = 1500;
    private const int LongAlphabet = 4;

    [Fact]
    public void Diff_RandomSequences_KeepsALongestCommonSubsequence()
    {
        Random random = new(Seed);
        TextDiffMyers myers = new(ExactGapLength, CancellationToken.None);
        for (int iteration = 0; iteration < Iterations; iteration++)
        {
            int alphabet = random.Next(1, MaxAlphabet + 1);
            int[] a = RandomSequence(random, random.Next(MaxLength), alphabet);
            int[] b = RandomSequence(random, random.Next(MaxLength), alphabet);

            int kept = AssertValid(myers, a, b, long.MaxValue, out bool isExact);

            Assert.True(isExact);
            Assert.Equal(LongestCommonSubsequence(a, b), kept);
        }
    }

    [Fact]
    public void Diff_LongRandomSequences_KeepsALongestCommonSubsequence()
    {
        Random random = new(Seed);
        TextDiffMyers myers = new(ExactGapLength, CancellationToken.None);
        int[] a = RandomSequence(random, LongLength, LongAlphabet);
        int[] b = RandomSequence(random, LongLength + 7, LongAlphabet);

        int kept = AssertValid(myers, a, b, long.MaxValue, out _);

        Assert.Equal(LongestCommonSubsequence(a, b), kept);
    }

    [Fact]
    public void Diff_StarvedBudget_StillKeepsACommonSubsequence()
    {
        Random random = new(Seed);
        TextDiffMyers myers = new(random.Next(ExactGapLength), CancellationToken.None);
        bool anyApproximate = false;
        for (int iteration = 0; iteration < Iterations; iteration++)
        {
            int alphabet = random.Next(1, MaxAlphabet + 1);
            int[] a = RandomSequence(random, random.Next(MaxLength), alphabet);
            int[] b = RandomSequence(random, random.Next(MaxLength), alphabet);

            AssertValid(myers, a, b, random.Next(MaxStarvedWork), out bool isExact);
            anyApproximate |= !isExact;
        }

        Assert.True(anyApproximate);
    }

    [Fact]
    public void Diff_ReportsTheWorkItSpent()
    {
        TextDiffMyers myers = new(ExactGapLength, CancellationToken.None);
        int[] a = [1, 2, 3, 4, 5, 6];
        int[] b = [6, 5, 4, 3, 2, 1];

        myers.Diff(a, b, new bool[a.Length], new bool[b.Length], long.MaxValue);

        Assert.True(myers.LastWork > 0);
    }

    /// <summary>Asserts both sides keep the same subsequence and returns its length.</summary>
    private static int AssertValid(TextDiffMyers myers, int[] a, int[] b, long workLimit, out bool isExact)
    {
        bool[] aChanged = new bool[a.Length];
        bool[] bChanged = new bool[b.Length];

        isExact = myers.Diff(a, b, aChanged, bChanged, workLimit);

        int[] keptA = a.Where((_, index) => !aChanged[index]).ToArray();
        int[] keptB = b.Where((_, index) => !bChanged[index]).ToArray();
        Assert.Equal(keptA, keptB);
        return keptA.Length;
    }

    private static int[] RandomSequence(Random random, int length, int alphabet)
    {
        int[] sequence = new int[length];
        for (int index = 0; index < length; index++)
        {
            sequence[index] = random.Next(alphabet);
        }

        return sequence;
    }

    private static int LongestCommonSubsequence(int[] a, int[] b)
    {
        int[] previous = new int[b.Length + 1];
        int[] current = new int[b.Length + 1];
        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                current[j] = a[i - 1] == b[j - 1] ? previous[j - 1] + 1 : Math.Max(previous[j], current[j - 1]);
            }

            (previous, current) = (current, previous);
        }

        return previous[b.Length];
    }
}
