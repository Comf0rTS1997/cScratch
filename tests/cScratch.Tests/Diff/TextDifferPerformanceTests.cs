using System.Diagnostics;
using System.Text;
using cScratch.Core.Diff;
using Xunit.Abstractions;

namespace cScratch.Tests.Diff;

/// <summary>Coarse timing guards for large inputs; budgets are generous because other test classes run in parallel.</summary>
public sealed class TextDifferPerformanceTests
{
    private const int CsvLineCount = 300_000;
    private const int ChangeSpacing = 1_000;
    private const int ChangesPerKind = CsvLineCount / ChangeSpacing / 3;
    private const int RandomTextLength = 5_000_000;
    private const int PoolSize = 4_000;
    private const int CsvSeed = 42;
    private const int LeftSeed = 7;
    private const int RightSeed = 8;
    private const int CancelAfterMilliseconds = 300;

    private static readonly TimeSpan csvBudget = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan differentTextBudget = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan cancellationLatencyBudget = TimeSpan.FromMilliseconds(500);

    private static readonly string[] names = ["Alice", "Bob", "Carol", "Dave", "Eve", "Frank", "Grace", "Heidi", "Ivan", "Judy"];
    private static readonly string[] cities = ["Berlin", "Tokyo", "Lima", "Oslo", "Cairo", "Quito", "Perth", "Seoul"];

    private readonly ITestOutputHelper output;
    private readonly TextDiffer differ = new();

    public TextDifferPerformanceTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Fact]
    public void Diff_LargeCsvWithScatteredChanges_IsFastAndExact()
    {
        string[] lines = CreateCsvLines(CsvLineCount, CsvSeed);
        string left = string.Join('\n', lines);
        string right = string.Join('\n', ApplyScatteredChanges(lines));
        WarmUp();

        Stopwatch stopwatch = Stopwatch.StartNew();
        TextDiffResult result = differ.Diff(left, right, TextDiffTestOptions.Exact, CancellationToken.None);
        stopwatch.Stop();

        output.WriteLine($"CSV {left.Length / 1_000_000.0:F1}M chars, {CsvLineCount} lines: {stopwatch.ElapsedMilliseconds} ms");
        Assert.True(stopwatch.Elapsed < csvBudget, $"Took {stopwatch.ElapsedMilliseconds} ms.");
        Assert.False(result.IsApproximate);
        Assert.Equal(ChangesPerKind, result.Statistics.LinesModified);
        Assert.Equal(ChangesPerKind, result.Statistics.LinesAdded);
        Assert.Equal(ChangesPerKind, result.Statistics.LinesDeleted);
    }

    [Fact]
    public void Diff_CompletelyDifferentTexts_FinishQuickly()
    {
        string left = CreateRandomText(new Random(LeftSeed), RandomTextLength);
        string right = CreateRandomText(new Random(RightSeed), RandomTextLength);
        WarmUp();

        Stopwatch stopwatch = Stopwatch.StartNew();
        TextDiffResult result = differ.Diff(left, right, TextDiffTestOptions.Exact, CancellationToken.None);
        stopwatch.Stop();

        output.WriteLine($"Unrelated 2 x {RandomTextLength / 1_000_000}M chars: {stopwatch.ElapsedMilliseconds} ms, approximate {result.IsApproximate}");
        Assert.True(stopwatch.Elapsed < differentTextBudget, $"Took {stopwatch.ElapsedMilliseconds} ms.");
        Assert.False(result.IsIdentical);
    }

    [Fact]
    public void Diff_ShuffledSharedLines_FallsBackQuickly()
    {
        string[] pool = CreateCsvLines(PoolSize, CsvSeed);
        string left = CreateShuffledText(new Random(LeftSeed), pool, RandomTextLength);
        string right = CreateShuffledText(new Random(RightSeed), pool, RandomTextLength);
        WarmUp();

        Stopwatch stopwatch = Stopwatch.StartNew();
        TextDiffResult result = differ.Diff(left, right, TextDiffTestOptions.Exact, CancellationToken.None);
        stopwatch.Stop();

        output.WriteLine($"Shuffled 2 x {RandomTextLength / 1_000_000}M chars: {stopwatch.ElapsedMilliseconds} ms, approximate {result.IsApproximate}");
        Assert.True(stopwatch.Elapsed < differentTextBudget, $"Took {stopwatch.ElapsedMilliseconds} ms.");
        Assert.True(result.IsApproximate);
    }

    [Fact]
    public async Task Diff_CancelledMidway_StopsPromptly()
    {
        string[] pool = CreateCsvLines(PoolSize, CsvSeed);
        string left = CreateShuffledText(new Random(LeftSeed), pool, RandomTextLength);
        string right = CreateShuffledText(new Random(RightSeed), pool, RandomTextLength);
        TextDiffer unbounded = new(TextDiffLimits.Default with { MaxLineWork = long.MaxValue });
        using CancellationTokenSource cancellation = new();

        Task<TextDiffResult> diff = Task.Run(() => unbounded.Diff(left, right, TextDiffTestOptions.Exact, cancellation.Token));
        await Task.Delay(CancelAfterMilliseconds);
        Stopwatch stopwatch = Stopwatch.StartNew();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => diff);
        stopwatch.Stop();

        output.WriteLine($"Cancellation observed after {stopwatch.ElapsedMilliseconds} ms");
        Assert.True(stopwatch.Elapsed < cancellationLatencyBudget, $"Took {stopwatch.ElapsedMilliseconds} ms.");
    }

    private void WarmUp()
    {
        differ.Diff("a\nb\nc d", "a\nc e\nd", TextDiffTestOptions.Exact, CancellationToken.None);
    }

    private static string[] CreateCsvLines(int count, int seed)
    {
        Random random = new(seed);
        string[] lines = new string[count];
        for (int index = 0; index < count; index++)
        {
            string name = names[random.Next(names.Length)];
            string city = cities[random.Next(cities.Length)];
            string amount = $"{random.Next(1_000_000)}.{random.Next(100):D2}";
            string date = $"2026-{random.Next(1, 13):D2}-{random.Next(1, 29):D2}";
            lines[index] = $"{index},{name},{city},{amount},{date},{random.NextInt64():X16},{random.Next()}";
        }

        return lines;
    }

    /// <summary>Every ChangeSpacing lines, alternately edits one field, inserts a new row or deletes a row.</summary>
    private static List<string> ApplyScatteredChanges(string[] lines)
    {
        List<string> changed = new(lines.Length);
        for (int index = 0; index < lines.Length; index++)
        {
            int position = index / ChangeSpacing;
            bool isChangePoint = index % ChangeSpacing == ChangeSpacing / 2;
            if (!isChangePoint)
            {
                changed.Add(lines[index]);
                continue;
            }

            switch (position % 3)
            {
                case 0:
                    changed.Add(lines[index].Replace(",2026-", ",2027-"));
                    break;
                case 1:
                    changed.Add($"new-{index},Zed,Nowhere,0.00,2026-01-01,0");
                    changed.Add(lines[index]);
                    break;
                default:
                    break;
            }
        }

        return changed;
    }

    private static string CreateRandomText(Random random, int length)
    {
        const string alphabet = "abcdefghijklmnopqrstuvwxyz0123456789 ,.;";
        const int maxLineLength = 120;
        StringBuilder text = new(length);
        while (text.Length < length)
        {
            int lineLength = random.Next(1, maxLineLength);
            for (int index = 0; index < lineLength; index++)
            {
                text.Append(alphabet[random.Next(alphabet.Length)]);
            }

            text.Append('\n');
        }

        return text.ToString();
    }

    private static string CreateShuffledText(Random random, string[] pool, int length)
    {
        StringBuilder text = new(length);
        while (text.Length < length)
        {
            text.Append(pool[random.Next(pool.Length)]).Append('\n');
        }

        return text.ToString();
    }
}
