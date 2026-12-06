namespace cScratch.Core.Editing;

/// <summary>How a find query is matched: letter case, whole words only, or the query as a regular expression.</summary>
public sealed record TextFindOptions(bool MatchCase, bool WholeWord, bool UseRegex);
