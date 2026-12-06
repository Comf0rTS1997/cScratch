namespace cScratch.Tests.Scripting;

/// <summary>A fact that is skipped unless the benchmark environment variable is set to 1.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class ScriptBenchmarkFactAttribute : FactAttribute
{
    public const string EnabledVariable = "CSCRATCH_BENCHMARKS";
    public const string OutputVariable = "CSCRATCH_BENCHMARK_OUTPUT";
    public const string CategoryTrait = "Category";
    public const string BenchmarkCategory = "Benchmark";

    private const string EnabledValue = "1";
    private const string SkipReason = "Benchmark: set " + EnabledVariable + "=" + EnabledValue + " to run.";

    public ScriptBenchmarkFactAttribute()
    {
        if (Environment.GetEnvironmentVariable(EnabledVariable) != EnabledValue)
        {
            Skip = SkipReason;
        }
    }
}
