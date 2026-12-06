namespace cScratch.Core.Editing;

/// <summary>Picks the document ranges that are lexed for syntax colours from the live line table.</summary>
public static class EditSyntaxLexWindow
{
    /// <summary>Line-aligned window around the visible characters, capped in characters so one huge line cannot make it huge.</summary>
    public static EditTextWindow Around(EditLineTable lines, int visibleStart, int visibleEnd, int marginLines, int maxMarginCharacters)
    {
        ArgumentNullException.ThrowIfNull(lines);
        int start = Math.Clamp(visibleStart, 0, lines.TextLength);
        int end = Math.Clamp(visibleEnd, start, lines.TextLength);
        int firstLine = Math.Max(0, lines.GetLineOfPosition(start) - marginLines);
        int lastLine = Math.Min(lines.LineCount - 1, lines.GetLineOfPosition(end) + marginLines);
        return new EditTextWindow(
            Math.Max(lines.GetLineStart(firstLine), start - maxMarginCharacters),
            Math.Min(lines.GetLineEnd(lastLine), end + maxMarginCharacters));
    }

    /// <summary>Extends the start back by whole lines so tokens that begin above the window still lex correctly.</summary>
    public static EditTextWindow ExtendBefore(EditLineTable lines, EditTextWindow window, int contextLines, int maxContextCharacters)
    {
        ArgumentNullException.ThrowIfNull(lines);
        int firstLine = Math.Max(0, lines.GetLineOfPosition(window.Start) - contextLines);
        return window with { Start = Math.Max(lines.GetLineStart(firstLine), window.Start - maxContextCharacters) };
    }
}
