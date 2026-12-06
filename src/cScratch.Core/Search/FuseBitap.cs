// Ported from fuse-swift (https://github.com/IvanMathy/fuse-swift), MIT, Copyright (c) 2017 Kirollos Risk.
namespace cScratch.Core.Search;

/// <summary>One run of fuse-swift's bitap search of a pattern over an already lowered text.</summary>
internal sealed class FuseBitap
{
    public const double ExactMatchScore = 0;
    public const double NoMatchScore = 1;

    private readonly FusePattern pattern;
    private readonly string text;
    private readonly int location;
    private readonly int distance;
    private double threshold;
    private double score;

    private FuseBitap(FusePattern pattern, string text, double threshold, int location, int distance)
    {
        this.pattern = pattern;
        this.text = text;
        this.threshold = threshold;
        this.location = location;
        this.distance = distance;
        score = NoMatchScore;
    }

    /// <summary>Returns the match score, where 0 is exact and 1 means no match.</summary>
    public static double Score(FusePattern pattern, string loweredText, double threshold, int location, int distance)
    {
        return new FuseBitap(pattern, loweredText, threshold, location, distance).Run();
    }

    public static double CalculateScore(int patternLength, int errors, int expectedLocation, int actualLocation, int distance)
    {
        double accuracy = (double)errors / patternLength;
        int proximity = Math.Abs(expectedLocation - actualLocation);
        if (distance == 0)
        {
            return proximity != 0 ? NoMatchScore : accuracy;
        }

        return accuracy + ((double)proximity / distance);
    }

    private double Run()
    {
        if (pattern.Text == text)
        {
            return ExactMatchScore;
        }

        SeedThreshold();
        int binMax = pattern.Length + text.Length;
        long[] lastBitArr = [];
        for (int errors = 0; errors < pattern.Length; errors++)
        {
            int binMid = FindMatchRadius(errors, binMax);
            binMax = binMid;
            int start = Math.Max(1, location - binMid + 1);
            int finish = Math.Min(location + binMid, text.Length) + pattern.Length;
            long[] bitArr = new long[finish + 2];
            bitArr[finish + 1] = FusePattern.ShiftLeft(1, errors) - 1;
            if (start > finish)
            {
                continue;
            }

            ScanErrorLevel(errors, start, bitArr, lastBitArr);
            if (CalculateScore(pattern.Length, errors + 1, location, location, distance) > threshold)
            {
                break;
            }

            lastBitArr = bitArr;
        }

        return score;
    }

    private void SeedThreshold()
    {
        int firstIndex = IndexOf(pattern.Text, location);
        if (firstIndex < 0)
        {
            return;
        }

        threshold = Math.Min(threshold, CalculateScore(pattern.Length, 0, location, firstIndex, distance));
        int lastIndex = LastIndexOf(pattern.Text, location + pattern.Length);
        if (lastIndex < 0)
        {
            return;
        }

        threshold = Math.Min(threshold, CalculateScore(pattern.Length, 0, location, lastIndex, distance));
    }

    private int FindMatchRadius(int errors, int binMax)
    {
        int binMin = 0;
        int binMid = binMax;
        while (binMin < binMid)
        {
            if (CalculateScore(pattern.Length, errors, location, location + binMid, distance) <= threshold)
            {
                binMin = binMid;
            }
            else
            {
                binMax = binMid;
            }

            binMid = ((binMax - binMin) / 2) + binMin;
        }

        return binMid;
    }

    private void ScanErrorLevel(int errors, int start, long[] bitArr, long[] lastBitArr)
    {
        for (int j = bitArr.Length - 2; j >= start; j--)
        {
            int currentLocation = j - 1;
            bitArr[j] = ((bitArr[j + 1] << 1) | 1) & CharMatch(currentLocation);
            if (errors > 0)
            {
                bitArr[j] |= (((lastBitArr[j + 1] | lastBitArr[j]) << 1) | 1) | lastBitArr[j + 1];
            }

            if ((bitArr[j] & pattern.Mask) == 0)
            {
                continue;
            }

            // Every hit overwrites the score, even one above the threshold, exactly as fuse-swift does.
            score = CalculateScore(pattern.Length, errors, location, currentLocation, distance);
            if (score > threshold)
            {
                continue;
            }

            threshold = score;

            // fuse-swift also narrows start here, but its reversed range is already built, so only this exit matters.
            if (currentLocation <= location)
            {
                break;
            }
        }
    }

    private long CharMatch(int currentLocation)
    {
        if (currentLocation >= text.Length)
        {
            return 0;
        }

        return pattern.Alphabet.GetValueOrDefault(text[currentLocation]);
    }

    private int IndexOf(string value, int position)
    {
        if (text.Length < position)
        {
            return -1;
        }

        return text.IndexOf(value, position, StringComparison.Ordinal);
    }

    private int LastIndexOf(string value, int position)
    {
        int start = Math.Min(Math.Max(position, 0), text.Length);
        int searchEnd = Math.Min(start + value.Length, text.Length);
        return text.AsSpan(0, searchEnd).LastIndexOf(value, StringComparison.Ordinal);
    }
}
