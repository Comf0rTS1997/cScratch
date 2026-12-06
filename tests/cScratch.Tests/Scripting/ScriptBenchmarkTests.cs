using System.Diagnostics;
using System.Globalization;
using System.Text;
using cScratch.Core.Scripting;
using Xunit.Abstractions;

namespace cScratch.Tests.Scripting;

/// <summary>Times real built-in scripts on large documents; opt in with CSCRATCH_BENCHMARKS=1.</summary>
[Trait(ScriptBenchmarkFactAttribute.CategoryTrait, ScriptBenchmarkFactAttribute.BenchmarkCategory)]
public sealed class ScriptBenchmarkTests
{
    private const string FilterVariable = "CSCRATCH_BENCHMARK_FILTER";
    private const int SelectionCount = 1000;
    private const double BytesPerMegabyte = ScriptBenchmarkData.Megabyte;
    private const int MaxNoteLength = 60;
    private const string WholeNumberFormat = "F0";
    private const string ColumnSeparator = " | ";
    private const string ListSeparator = "; ";
    private const string Ellipsis = "...";
    private const string InputsPrefix = "Inputs: ";
    private const char LineBreak = '\n';
    private const string TableHeader =
        "| Script | Input | Cold ms | Warm ms | Peak managed MB | Peak working set MB | Warm allocated MB | Output chars | Messages |\n" +
        "|---|---|---:|---:|---:|---:|---:|---:|---|";

    private static readonly TimeSpan benchmarkTimeout = TimeSpan.FromSeconds(120);

    private readonly ITestOutputHelper output;

    public ScriptBenchmarkTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [ScriptBenchmarkFact]
    public async Task Run_BuiltInScriptsOnLargeInputs_ReportsTimings()
    {
        string? filter = Environment.GetEnvironmentVariable(FilterVariable);
        List<ScriptBenchmarkCase> cases = CreateCases();
        StringBuilder table = new(DescribeInputs(cases));
        table.Append(LineBreak).Append(TableHeader).Append(LineBreak);
        foreach (ScriptBenchmarkCase benchmarkCase in cases)
        {
            if (!string.IsNullOrEmpty(filter) && !benchmarkCase.Label.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string row = await MeasureAsync(benchmarkCase);
            output.WriteLine(row);
            table.Append(row).Append(LineBreak);
        }

        output.WriteLine(table.ToString());
        string? outputPath = Environment.GetEnvironmentVariable(ScriptBenchmarkFactAttribute.OutputVariable);
        if (!string.IsNullOrEmpty(outputPath))
        {
            await File.WriteAllTextAsync(outputPath, table.ToString());
        }
    }

    private static List<ScriptBenchmarkCase> CreateCases()
    {
        string csvSmall = ScriptBenchmarkData.Csv(ScriptBenchmarkData.Megabyte);
        string csvLarge = ScriptBenchmarkData.Csv(20 * ScriptBenchmarkData.Megabyte);
        string json = ScriptBenchmarkData.Json(10 * ScriptBenchmarkData.Megabyte);
        string base64 = ScriptBenchmarkData.Base64(csvLarge);
        IReadOnlyList<ScriptTextSpan> lineSelections = ScriptBenchmarkData.LineSelections(csvLarge, SelectionCount);

        return
        [
            new("CSV to JSON", "CSV 1 MB", csvSmall, []),
            new("CSV to JSON", "CSV 20 MB", csvLarge, []),
            new("JSON to CSV", "JSON 10 MB", json, []),
            new("Format JSON", "JSON 10 MB", json, []),
            new("Minify JSON", "JSON 10 MB", json, []),
            new("Sort lines", "CSV 20 MB", csvLarge, []),
            new("Natural Sort Lines", "CSV 20 MB", csvLarge, []),
            new("Remove Duplicate Lines", "CSV 20 MB", csvLarge, []),
            new("Count Lines", "CSV 20 MB", csvLarge, []),
            new("Count Words", "CSV 20 MB", csvLarge, []),
            new("Reverse Lines", "CSV 20 MB", csvLarge, []),
            new("Base64 Encode", "CSV 20 MB", csvLarge, []),
            new("Base64 Decode", "Base64 of CSV 20 MB", base64, []),
            new("URL Encode", "CSV 20 MB", csvLarge, []),
            new("Upcase", "CSV 20 MB", csvLarge, []),
            new("Trim", "CSV 20 MB", csvLarge, []),
            new("MD5 Checksum", "CSV 1 MB", csvSmall, []),
            new("MD5 Checksum", "CSV 20 MB", csvLarge, []),
            new("SHA256 Hash", "CSV 1 MB", csvSmall, []),
            new("SHA256 Hash", "CSV 20 MB", csvLarge, []),
            new("Upcase", "CSV 20 MB, 1000 line selections", csvLarge, lineSelections)
        ];
    }

    private static string DescribeInputs(List<ScriptBenchmarkCase> cases)
    {
        IEnumerable<string> inputs = cases
            .Where(benchmarkCase => benchmarkCase.Selections.Count == 0)
            .DistinctBy(benchmarkCase => benchmarkCase.InputLabel)
            .Select(benchmarkCase => string.Create(
                CultureInfo.InvariantCulture,
                $"{benchmarkCase.InputLabel}: {benchmarkCase.Text.Length:N0} chars, {benchmarkCase.Text.Count(character => character == LineBreak) + 1:N0} lines"));
        return InputsPrefix + string.Join(ListSeparator, inputs) + LineBreak;
    }

    private static async Task<ScriptBenchmarkRun> MeasureRunAsync(ScriptTestHost host, Script script, ScriptInput input)
    {
        host.ClearMessages();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        long allocatedBefore = GC.GetTotalAllocatedBytes(true);
        ScriptBenchmarkSampler sampler = ScriptBenchmarkSampler.Start();
        Stopwatch stopwatch = Stopwatch.StartNew();
        ScriptRunResult result;
        using (sampler)
        {
            result = await host.Manager.RunAsync(script, input);
            stopwatch.Stop();
        }

        long allocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
        int outputLength = result.Replacements.Sum(replacement => replacement.NewText.Length);
        string messages = string.Join(ListSeparator, host.Messages.Select(message => message.Text));
        return new ScriptBenchmarkRun(stopwatch.Elapsed, sampler.PeakManagedGrowth, sampler.PeakWorkingSetGrowth, allocated, outputLength, messages);
    }

    private static string Megabytes(long bytes)
    {
        return (bytes / BytesPerMegabyte).ToString(WholeNumberFormat, CultureInfo.InvariantCulture);
    }

    private static string Milliseconds(TimeSpan elapsed)
    {
        return elapsed.TotalMilliseconds.ToString(WholeNumberFormat, CultureInfo.InvariantCulture);
    }

    private static string Shorten(string text)
    {
        return text.Length <= MaxNoteLength ? text : text[..MaxNoteLength] + Ellipsis;
    }

    private async Task<string> MeasureAsync(ScriptBenchmarkCase benchmarkCase)
    {
        ScriptTestHost host = new(ScriptTestPaths.BuiltInFolder, null, benchmarkTimeout);
        await host.Manager.LoadAsync();
        Script script = host.GetScript(benchmarkCase.ScriptName);
        ScriptInput input = new(benchmarkCase.Text, benchmarkCase.Selections, benchmarkCase.Text.Length);

        ScriptBenchmarkRun cold = await MeasureRunAsync(host, script, input);
        ScriptBenchmarkRun warm = await MeasureRunAsync(host, script, input);
        await host.Manager.ReloadAsync();

        return string.Join(
            ColumnSeparator,
            "| " + benchmarkCase.ScriptName,
            benchmarkCase.InputLabel,
            Milliseconds(cold.Elapsed),
            Milliseconds(warm.Elapsed),
            Megabytes(Math.Max(cold.PeakManagedGrowth, warm.PeakManagedGrowth)),
            Megabytes(Math.Max(cold.PeakWorkingSetGrowth, warm.PeakWorkingSetGrowth)),
            Megabytes(warm.Allocated),
            warm.OutputLength.ToString(CultureInfo.InvariantCulture),
            Shorten(warm.Messages) + " |");
    }
}

internal sealed record ScriptBenchmarkCase(string ScriptName, string InputLabel, string Text, IReadOnlyList<ScriptTextSpan> Selections)
{
    public string Label => ScriptName + " " + InputLabel;
}

internal sealed record ScriptBenchmarkRun(TimeSpan Elapsed, long PeakManagedGrowth, long PeakWorkingSetGrowth, long Allocated, int OutputLength, string Messages);
