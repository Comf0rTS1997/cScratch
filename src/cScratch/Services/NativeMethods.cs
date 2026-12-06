using System.Runtime.InteropServices;

namespace cScratch.Services;

internal static class NativeMethods
{
    private const string User32 = "user32.dll";
    private const string Kernel32 = "kernel32.dll";

    [DllImport(User32, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool MessageBeep(uint type);

    [DllImport(User32)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern uint GetDpiForWindow(nint windowHandle);

    /// <summary>Sets this process's Windows Error Reporting flags and returns an HRESULT.</summary>
    [DllImport(Kernel32)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern int WerSetFlags(uint flags);
}
