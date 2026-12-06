using cScratch.Core.Scripting;

namespace cScratch.Core.Editing;

/// <summary>Matches in ascending order; IsTruncated says more existed than the cap allows, and Error is the reason a query could not run.</summary>
public sealed record TextFindResult(IReadOnlyList<ScriptTextSpan> Matches, bool IsTruncated, string? Error);
