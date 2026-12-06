namespace cScratch.Tests.Scripting;

/// <summary>Polls managed heap size and process working set on a background thread to find their peaks.</summary>
internal sealed class ScriptBenchmarkSampler : IDisposable
{
    private static readonly TimeSpan sampleInterval = TimeSpan.FromMilliseconds(10);

    private readonly ManualResetEventSlim stopSignal = new(false);
    private readonly Thread thread;
    private readonly long managedBaseline;
    private readonly long workingSetBaseline;
    private long peakManaged;
    private long peakWorkingSet;
    private bool disposed;

    private ScriptBenchmarkSampler()
    {
        managedBaseline = GC.GetTotalMemory(false);
        workingSetBaseline = Environment.WorkingSet;
        peakManaged = managedBaseline;
        peakWorkingSet = workingSetBaseline;
        thread = new Thread(SampleUntilStopped) { IsBackground = true };
    }

    /// <summary>Peak managed heap growth over the baseline; valid after Dispose.</summary>
    public long PeakManagedGrowth => peakManaged - managedBaseline;

    /// <summary>Peak working set growth over the baseline, which includes native script engine heaps; valid after Dispose.</summary>
    public long PeakWorkingSetGrowth => peakWorkingSet - workingSetBaseline;

    public static ScriptBenchmarkSampler Start()
    {
        ScriptBenchmarkSampler sampler = new();
        sampler.thread.Start();
        return sampler;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        stopSignal.Set();
        thread.Join();
        Sample();
        stopSignal.Dispose();
    }

    private void SampleUntilStopped()
    {
        while (!stopSignal.Wait(sampleInterval))
        {
            Sample();
        }
    }

    private void Sample()
    {
        peakManaged = Math.Max(peakManaged, GC.GetTotalMemory(false));
        peakWorkingSet = Math.Max(peakWorkingSet, Environment.WorkingSet);
    }
}
