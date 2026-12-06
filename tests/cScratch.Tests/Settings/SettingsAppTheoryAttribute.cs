namespace cScratch.Tests.Settings;

/// <summary>A theory that is skipped, with the reason shown, until a current app build holds the logic it tests.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class SettingsAppTheoryAttribute : TheoryAttribute
{
    public SettingsAppTheoryAttribute()
    {
        string? reason = SettingsAppAssembly.FindSkipReason();
        if (reason is not null)
        {
            Skip = reason;
        }
    }
}
