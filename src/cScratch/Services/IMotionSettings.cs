namespace cScratch.Services;

/// <summary>Tells the shell whether the user allows animations.</summary>
public interface IMotionSettings
{
    bool AreAnimationsEnabled { get; }
}
