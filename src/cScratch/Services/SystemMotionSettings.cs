using Windows.UI.ViewManagement;

namespace cScratch.Services;

public sealed class SystemMotionSettings : IMotionSettings
{
    private readonly UISettings uiSettings = new();

    /// <summary>Read live so a change in the Windows settings applies without a restart.</summary>
    public bool AreAnimationsEnabled => uiSettings.AnimationsEnabled;
}
