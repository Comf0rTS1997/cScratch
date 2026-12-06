namespace cScratch.Core.Editing;

/// <summary>Why the document text changed.</summary>
public enum EditDocumentChangeKind
{
    Typed,
    Programmatic,
    Undo,
    Redo,
    Reset,
}
