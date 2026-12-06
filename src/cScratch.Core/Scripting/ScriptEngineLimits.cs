namespace cScratch.Core.Scripting;

/// <summary>V8 heap and stack limits for the runtime that all script engines share.</summary>
/// <param name="MaxOldSpaceMegabytes">Hard heap limit; V8 aborts the process past it, so it must sit well above the soft limit.</param>
/// <param name="SoftHeapLimitMegabytes">Heap size at which the running script is stopped with a fatal error instead.</param>
/// <param name="MaxStackUsageKilobytes">Stack budget that turns deep recursion into a RangeError well before the thread stack ends.</param>
internal sealed record ScriptEngineLimits(int MaxOldSpaceMegabytes, int SoftHeapLimitMegabytes, int MaxStackUsageKilobytes)
{
    private const int DefaultMaxOldSpaceMegabytes = 4096;
    private const int DefaultSoftHeapLimitMegabytes = 3072;
    private const int DefaultMaxStackUsageKilobytes = 512;

    /// <summary>Room for multi-megabyte documents and their intermediate copies.</summary>
    public static ScriptEngineLimits Default { get; } = new(DefaultMaxOldSpaceMegabytes, DefaultSoftHeapLimitMegabytes, DefaultMaxStackUsageKilobytes);
}
