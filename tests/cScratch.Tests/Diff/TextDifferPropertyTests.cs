using System.Text;
using cScratch.Core.Diff;

namespace cScratch.Tests.Diff;

/// <summary>Random round trips: the rows must rebuild the left text, and applying them to the left must rebuild the right.</summary>
public sealed class TextDifferPropertyTests
{
    private const int Seed = 20261116;
    private const int Iterations = 400;
    private const int MaxLines = 24;
    private const int MaxMutations = 6;

    private static readonly string[] linePool =
    [
        "alpha",
        "beta",
        "gamma delta",
        "gamma delta!",
        string.Empty,
        "  spaced  out  ",
        "épsilon \U0001F600 smile",
        "x",
        "1,John,Smith,42",
        "1,John,Smyth,43"
    ];

    private static readonly string[] endingPool = ["\n", "\n", "\r\n", "\r"];

    private static readonly TextDiffLimits[] limitSets =
    [
        TextDiffLimits.Default,
        new(0, 0, 0, 0, 0, 0),
        new(8, 4, 64, 6, 2, 3)
    ];

    [Theory]
    [InlineData(TextDiffGranularity.Character, 0)]
    [InlineData(TextDiffGranularity.Word, 0)]
    [InlineData(TextDiffGranularity.Character, 1)]
    [InlineData(TextDiffGranularity.Word, 2)]
    [InlineData(TextDiffGranularity.Character, 2)]
    public void Diff_RandomTexts_RowsRebuildLeftAndApplyToRight(TextDiffGranularity granularity, int limitSet)
    {
        TextDiffer differ = new(limitSets[limitSet]);
        TextDiffOptions options = new(false, false, false, granularity);
        Random random = new(Seed + limitSet);
        for (int iteration = 0; iteration < Iterations; iteration++)
        {
            string left = RandomText(random);
            string right = Mutate(random, left);

            TextDiffResult result = differ.Diff(left, right, options, CancellationToken.None);

            Assert.Equal(left, RebuildLeft(result));
            Assert.Equal(right, ApplyToLeft(result));
            Assert.Equal(left == right, result.IsIdentical);
        }
    }

    [Fact]
    public void Diff_RandomTextsUnderEveryOption_RowsRebuildBothSides()
    {
        TextDiffer differ = new();
        Random random = new(Seed);
        foreach (TextDiffOptions options in AllOptions())
        {
            for (int iteration = 0; iteration < Iterations / 4; iteration++)
            {
                string left = RandomText(random);
                string right = Mutate(random, left);

                TextDiffResult result = differ.Diff(left, right, options, CancellationToken.None);

                Assert.Equal(left, RebuildLeft(result));
                Assert.Equal(right, RebuildRight(result));
                AssertModifiedRowsAreCovered(result);
            }
        }
    }

    private static IEnumerable<TextDiffOptions> AllOptions()
    {
        bool[] flags = [false, true];
        return
            from ignoreWhitespace in flags
            from ignoreCase in flags
            from ignoreLineEndings in flags
            from granularity in Enum.GetValues<TextDiffGranularity>()
            select new TextDiffOptions(ignoreWhitespace, ignoreCase, ignoreLineEndings, granularity);
    }

    private static void AssertModifiedRowsAreCovered(TextDiffResult result)
    {
        foreach (TextDiffRow row in result.Rows.Where(row => row.Kind == TextDiffRowKind.Modified))
        {
            AssertCovers(row.LeftText ?? string.Empty, row.LeftSegments, TextDiffSegmentKind.Deleted);
            AssertCovers(row.RightText ?? string.Empty, row.RightSegments, TextDiffSegmentKind.Inserted);
        }
    }

    private static string RebuildLeft(TextDiffResult result)
    {
        StringBuilder text = new();
        foreach (TextDiffRow row in result.Rows.Where(row => row.LeftLineNumber is not null))
        {
            text.Append(row.LeftText).Append(EndingText(row.LeftLineEnding));
        }

        return text.ToString();
    }

    private static string RebuildRight(TextDiffResult result)
    {
        StringBuilder text = new();
        foreach (TextDiffRow row in result.Rows.Where(row => row.RightLineNumber is not null))
        {
            text.Append(row.RightText).Append(EndingText(row.RightLineEnding));
        }

        return text.ToString();
    }

    private static string ApplyToLeft(TextDiffResult result)
    {
        StringBuilder text = new();
        foreach (TextDiffRow row in result.Rows)
        {
            string line = row.Kind switch
            {
                TextDiffRowKind.Unchanged => row.LeftText + EndingText(row.LeftLineEnding),
                TextDiffRowKind.Inserted => row.RightText + EndingText(row.RightLineEnding),
                TextDiffRowKind.Modified => ApplySegments(row) + EndingText(row.RightLineEnding),
                _ => string.Empty
            };
            text.Append(line);
        }

        return text.ToString();
    }

    /// <summary>Rebuilds the right line from the left line's kept text plus the right side's inserted segments.</summary>
    private static string ApplySegments(TextDiffRow row)
    {
        string leftText = row.LeftText ?? throw new InvalidOperationException("A modified row needs left text.");
        string rightText = row.RightText ?? throw new InvalidOperationException("A modified row needs right text.");
        AssertCovers(leftText, row.LeftSegments, TextDiffSegmentKind.Deleted);
        AssertCovers(rightText, row.RightSegments, TextDiffSegmentKind.Inserted);

        string kept = string.Concat(row.LeftSegments.Where(IsUnchanged).Select(segment => leftText.Substring(segment.Offset, segment.Length)));
        StringBuilder line = new();
        int keptCursor = 0;
        foreach (TextDiffSegment segment in row.RightSegments)
        {
            string source = IsUnchanged(segment) ? kept.Substring(keptCursor, segment.Length) : rightText.Substring(segment.Offset, segment.Length);
            keptCursor += IsUnchanged(segment) ? segment.Length : 0;
            line.Append(source);
        }

        Assert.Equal(kept.Length, keptCursor);
        return line.ToString();
    }

    private static void AssertCovers(string text, IReadOnlyList<TextDiffSegment> segments, TextDiffSegmentKind changedKind)
    {
        int offset = 0;
        foreach (TextDiffSegment segment in segments)
        {
            Assert.Equal(offset, segment.Offset);
            Assert.True(segment.Length > 0);
            Assert.True(segment.Kind == TextDiffSegmentKind.Unchanged || segment.Kind == changedKind);
            Assert.False(SplitsSurrogatePair(text, segment.Offset));
            offset += segment.Length;
        }

        Assert.Equal(text.Length, offset);
    }

    private static bool SplitsSurrogatePair(string text, int offset)
    {
        return offset > 0 && offset < text.Length && char.IsHighSurrogate(text[offset - 1]) && char.IsLowSurrogate(text[offset]);
    }

    private static bool IsUnchanged(TextDiffSegment segment)
    {
        return segment.Kind == TextDiffSegmentKind.Unchanged;
    }

    private static string EndingText(TextDiffLineEnding ending)
    {
        return ending switch
        {
            TextDiffLineEnding.None => string.Empty,
            TextDiffLineEnding.LineFeed => "\n",
            TextDiffLineEnding.CarriageReturnLineFeed => "\r\n",
            TextDiffLineEnding.CarriageReturn => "\r",
            _ => throw new ArgumentOutOfRangeException(nameof(ending), ending, null)
        };
    }

    private static string RandomText(Random random)
    {
        int count = random.Next(MaxLines);
        StringBuilder text = new();
        for (int line = 0; line < count; line++)
        {
            text.Append(linePool[random.Next(linePool.Length)]);
            bool isLast = line == count - 1;
            if (!isLast || random.Next(2) == 0)
            {
                text.Append(endingPool[random.Next(endingPool.Length)]);
            }
        }

        return text.ToString();
    }

    private static string Mutate(Random random, string text)
    {
        List<string> lines = [.. text.Split('\n')];
        int mutations = random.Next(MaxMutations);
        for (int mutation = 0; mutation < mutations; mutation++)
        {
            int index = random.Next(lines.Count);
            switch (random.Next(4))
            {
                case 0:
                    lines.RemoveAt(index);
                    break;
                case 1:
                    lines.Insert(index, linePool[random.Next(linePool.Length)]);
                    break;
                case 2:
                    lines[index] = lines[index].Insert(random.Next(lines[index].Length + 1), "z");
                    break;
                default:
                    lines[index] = linePool[random.Next(linePool.Length)] + endingPool[random.Next(endingPool.Length)].TrimEnd('\n');
                    break;
            }

            if (lines.Count == 0)
            {
                lines.Add(string.Empty);
            }
        }

        return string.Join('\n', lines);
    }
}
