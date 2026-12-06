namespace cScratch.Settings;

/// <summary>The third-party notices split into the introduction before the first dependency and one entry per dependency.</summary>
public sealed record AboutNoticeDocument(string IntroMarkdown, IReadOnlyList<AboutNoticeEntry> Entries);
