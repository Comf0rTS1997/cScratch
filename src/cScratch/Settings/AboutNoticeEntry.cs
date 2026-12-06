namespace cScratch.Settings;

/// <summary>One dependency in the third-party notices: its name, a short licence name for the badge, and the full text of its section.</summary>
public sealed record AboutNoticeEntry(string Name, string Licence, string Text)
{
    public bool HasLicence => Licence.Length > 0;
}
