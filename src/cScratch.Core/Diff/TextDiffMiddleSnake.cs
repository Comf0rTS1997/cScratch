namespace cScratch.Core.Diff;

/// <summary>Bidirectional linear-space Myers search, run one D round at a time, for where the forward and reverse paths meet.</summary>
/// <remarks>Follows the diff-match-patch bisect, which drops diagonals that ran off the grid; dead values never count as overlaps.</remarks>
internal ref struct TextDiffMiddleSnake
{
    private const int Unreached = -1;
    private const int DiagonalStep = 2;

    private readonly ReadOnlySpan<int> a;
    private readonly ReadOnlySpan<int> b;
    private readonly Span<int> forward;
    private readonly Span<int> reverse;
    private readonly int offset;
    private readonly int delta;
    private readonly bool overlapsOnForward;
    private int forwardLow;
    private int forwardHigh;
    private int reverseLow;
    private int reverseHigh;

    public TextDiffMiddleSnake(ReadOnlySpan<int> a, ReadOnlySpan<int> b, Span<int> forward, Span<int> reverse)
    {
        int length = BufferLength(a.Length, b.Length);
        ArgumentOutOfRangeException.ThrowIfLessThan(forward.Length, length);
        ArgumentOutOfRangeException.ThrowIfLessThan(reverse.Length, length);

        this.a = a;
        this.b = b;
        this.forward = forward[..length];
        this.reverse = reverse[..length];
        MaxRounds = (a.Length + b.Length + 1) / 2;
        offset = MaxRounds;
        delta = a.Length - b.Length;
        overlapsOnForward = (delta & 1) != 0;
        this.forward.Fill(Unreached);
        this.reverse.Fill(Unreached);
        this.forward[offset + 1] = 0;
        this.reverse[offset + 1] = 0;
    }

    public int MaxRounds { get; }

    /// <summary>Diagonals visited plus snake steps taken so far, used as the cost measure.</summary>
    public long Work { get; private set; }

    public int SplitA { get; private set; }

    public int SplitB { get; private set; }

    public static int BufferLength(int aLength, int bLength)
    {
        return (2 * ((aLength + bLength + 1) / 2)) + DiagonalStep;
    }

    /// <summary>Extends every forward path by one edit and returns true once a path overlaps a reverse path.</summary>
    public bool AdvanceForward(int d)
    {
        for (int k = -d + forwardLow; k <= d - forwardHigh; k += DiagonalStep)
        {
            int index = offset + k;
            bool fromAbove = k == -d || (k != d && forward[index - 1] < forward[index + 1]);
            int x = fromAbove ? forward[index + 1] : forward[index - 1] + 1;
            int y = x - k;
            int snakeStart = x;
            while (x < a.Length && y < b.Length && a[x] == b[y])
            {
                x++;
                y++;
            }

            Work += x - snakeStart + 1;
            forward[index] = x;
            if (x > a.Length)
            {
                forwardHigh += DiagonalStep;
            }
            else if (y > b.Length)
            {
                forwardLow += DiagonalStep;
            }
            else if (overlapsOnForward && ReverseCovers(offset + delta - k, x))
            {
                SplitA = x;
                SplitB = y;
                return true;
            }
        }

        return false;
    }

    /// <summary>Extends every reverse path by one edit and returns true once a path overlaps a forward path.</summary>
    public bool AdvanceReverse(int d)
    {
        for (int k = -d + reverseLow; k <= d - reverseHigh; k += DiagonalStep)
        {
            int index = offset + k;
            bool fromAbove = k == -d || (k != d && reverse[index - 1] < reverse[index + 1]);
            int x = fromAbove ? reverse[index + 1] : reverse[index - 1] + 1;
            int y = x - k;
            int snakeStart = x;
            while (x < a.Length && y < b.Length && a[a.Length - x - 1] == b[b.Length - y - 1])
            {
                x++;
                y++;
            }

            Work += x - snakeStart + 1;
            reverse[index] = x;
            if (x > a.Length)
            {
                reverseHigh += DiagonalStep;
            }
            else if (y > b.Length)
            {
                reverseLow += DiagonalStep;
            }
            else if (!overlapsOnForward && ForwardCovers(offset + delta - k, a.Length - x))
            {
                return true;
            }
        }

        return false;
    }

    private readonly bool ReverseCovers(int reverseIndex, int forwardX)
    {
        if (reverseIndex < 0 || reverseIndex >= reverse.Length)
        {
            return false;
        }

        int reverseX = reverse[reverseIndex];
        if (reverseX == Unreached || !IsInside(reverseX, reverseX - (reverseIndex - offset)))
        {
            return false;
        }

        return forwardX >= a.Length - reverseX;
    }

    private bool ForwardCovers(int forwardIndex, int mirroredReverseX)
    {
        if (forwardIndex < 0 || forwardIndex >= forward.Length)
        {
            return false;
        }

        int forwardX = forward[forwardIndex];
        int forwardY = forwardX - (forwardIndex - offset);
        if (forwardX == Unreached || !IsInside(forwardX, forwardY) || forwardX < mirroredReverseX)
        {
            return false;
        }

        SplitA = forwardX;
        SplitB = forwardY;
        return true;
    }

    private readonly bool IsInside(int x, int y)
    {
        return x >= 0 && y >= 0 && x <= a.Length && y <= b.Length;
    }
}
