namespace cScratch.Editor;

/// <summary>Where the caret is and how much text the document and the selection hold.</summary>
public sealed record ScratchEditorCaretInfo(int Line, int Column, int CharacterCount, int SelectionLength);
