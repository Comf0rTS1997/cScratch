namespace cScratch.Core.Editing;

/// <summary>The text of one line around a position, so a huge line is never copied whole; Start is where the text begins in the document.</summary>
public readonly record struct EditAutomationWindow(string Text, int Start)
{
    /// <summary>Characters read on each side of the position; a unit longer than that is split at the edge of the window.</summary>
    public const int MaxSideLength = 1024;

    public static EditAutomationWindow Around(EditDocument document, int position)
    {
        ArgumentNullException.ThrowIfNull(document);
        EditLineTable lines = document.Lines;
        int line = lines.GetLineOfPosition(position);
        int lineStart = lines.GetLineStart(line);
        int lineEnd = lineStart + lines.GetLineLength(line);
        int from = Math.Max(lineStart, position - MaxSideLength);
        int to = Math.Min(lineEnd, position + MaxSideLength);
        if (from > lineStart && char.IsLowSurrogate(document.CharAt(from)))
        {
            from--;
        }

        if (to < lineEnd && char.IsHighSurrogate(document.CharAt(to - 1)))
        {
            to++;
        }

        return new EditAutomationWindow(document.GetText(from, to - from), from);
    }
}
