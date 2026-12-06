namespace cScratch.Core.Scripting;

/// <summary>Editor state for one run; text uses '\n' line breaks; Selections holds only non-empty spans, empty list means no selection.</summary>
public sealed record ScriptInput(string FullText, IReadOnlyList<ScriptTextSpan> Selections, int CaretIndex);
