namespace cScratch.Core.Scripting;

/// <summary>Spans are in ScriptInput.FullText coordinates, ascending and non-overlapping.</summary>
public sealed record ScriptRunResult(IReadOnlyList<ScriptReplacement> Replacements);
