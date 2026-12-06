using System.ComponentModel;

namespace cScratch.Services;

public sealed class MessageBeepSystemBeep : ISystemBeep
{
    // MB_OK plays the user's "Default Beep" sound, the closest match to NSBeep.
    private const uint DefaultBeepType = 0x00000000;

    public void Beep()
    {
        if (!NativeMethods.MessageBeep(DefaultBeepType))
        {
            throw new Win32Exception();
        }
    }
}
