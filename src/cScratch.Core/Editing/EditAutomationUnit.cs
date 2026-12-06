namespace cScratch.Core.Editing;

/// <summary>The text units a screen reader moves and expands ranges by; a line is a visual row and a paragraph is a document line.</summary>
public enum EditAutomationUnit
{
    Character,
    Word,
    Line,
    Paragraph,
    Document,
}
