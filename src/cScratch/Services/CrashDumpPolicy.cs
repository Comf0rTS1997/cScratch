using System.Runtime.InteropServices;

namespace cScratch.Services;

/// <summary>Keeps heap memory, where the editor text lives, out of the crash dumps Windows Error Reporting makes.</summary>
public sealed class CrashDumpPolicy
{
    // WER_FAULT_REPORTING_FLAG_NOHEAP from werapi.h.
    private const uint NoHeapFlag = 1;

    /// <summary>Applies the policy for this process, which writes nothing; throws when Windows refuses.</summary>
    public void Apply()
    {
        int result = NativeMethods.WerSetFlags(NoHeapFlag);
        if (result < 0)
        {
            throw new InvalidOperationException($"WerSetFlags failed with 0x{result:X8}.", Marshal.GetExceptionForHR(result));
        }
    }
}
