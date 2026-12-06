using System.Runtime.InteropServices;

namespace cScratch.Editor;

/// <summary>Reads the caret width and blink time the user chose in Windows, which the self-drawn caret follows.</summary>
internal static class ScratchEditorCaretMetrics
{
    /// <summary>Blink time Windows itself defaults to, used when the system gives none.</summary>
    public const int FallbackBlinkMilliseconds = 530;

    private const uint SpiGetCaretWidth = 0x2006;
    private const uint InfiniteBlinkTime = uint.MaxValue;
    private const int FallbackWidthPixels = 1;

    /// <summary>Caret width in physical pixels, at least one.</summary>
    public static int GetWidthInPixels()
    {
        uint width = 0;
        return SystemParametersInfo(SpiGetCaretWidth, 0, ref width, 0) && width > 0 ? (int)width : FallbackWidthPixels;
    }

    /// <summary>Time the caret stays on and off, or null when the user turned blinking off.</summary>
    public static TimeSpan? GetBlinkInterval()
    {
        uint milliseconds = GetCaretBlinkTime();
        if (milliseconds == InfiniteBlinkTime)
        {
            return null;
        }

        return TimeSpan.FromMilliseconds(milliseconds == 0 ? FallbackBlinkMilliseconds : milliseconds);
    }

    /// <summary>True when the window is the one the user is working in right now.</summary>
    public static bool IsForegroundWindow(IntPtr window)
    {
        return GetForegroundWindow() == window;
    }

    [DllImport("user32.dll")]
    private static extern uint GetCaretBlinkTime();

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint parameter, ref uint value, uint flags);
}
