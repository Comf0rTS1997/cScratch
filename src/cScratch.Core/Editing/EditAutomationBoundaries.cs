namespace cScratch.Core.Editing;

/// <summary>Where the units of a document begin and end, with a line feed counted as a unit of its own for characters and words.</summary>
public sealed class EditAutomationBoundaries
{
    private readonly EditDocument document;
    private readonly IEditAutomationRows rows;

    public EditAutomationBoundaries(EditDocument document, IEditAutomationRows rows)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(rows);
        this.document = document;
        this.rows = rows;
    }

    /// <summary>The unit that holds the position, which is empty at the end of the text for characters and words.</summary>
    public EditAutomationRange Enclosing(EditAutomationUnit unit, int position)
    {
        int clamped = Math.Clamp(position, 0, document.Length);
        return unit switch
        {
            EditAutomationUnit.Character or EditAutomationUnit.Word => EnclosingText(unit, clamped),
            EditAutomationUnit.Line => EnclosingRow(clamped),
            EditAutomationUnit.Paragraph => EnclosingParagraph(clamped),
            EditAutomationUnit.Document => new EditAutomationRange(0, document.Length),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null),
        };
    }

    /// <summary>The first boundary after the position, or the end of the text; the same position when there is none.</summary>
    public int Next(EditAutomationUnit unit, int position)
    {
        int clamped = Math.Clamp(position, 0, document.Length);
        return unit switch
        {
            EditAutomationUnit.Character or EditAutomationUnit.Word => NextText(unit, clamped),
            EditAutomationUnit.Line => EnclosingRow(clamped).End,
            EditAutomationUnit.Paragraph => EnclosingParagraph(clamped).End,
            EditAutomationUnit.Document => document.Length,
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null),
        };
    }

    /// <summary>The last boundary before the position, or the start of the text; the same position when there is none.</summary>
    public int Previous(EditAutomationUnit unit, int position)
    {
        int clamped = Math.Clamp(position, 0, document.Length);
        if (clamped == 0 || unit == EditAutomationUnit.Document)
        {
            return 0;
        }

        return unit switch
        {
            EditAutomationUnit.Character or EditAutomationUnit.Word => PreviousText(unit, clamped),
            EditAutomationUnit.Line => PreviousRow(clamped),
            EditAutomationUnit.Paragraph => PreviousParagraph(clamped),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null),
        };
    }

    private static (int Start, int End) FindTextUnit(EditAutomationUnit unit, string text, int column)
    {
        return unit == EditAutomationUnit.Word ? EditAutomationTextUnits.WordAt(text, column) : EditAutomationTextUnits.ClusterAt(text, column);
    }

    private EditAutomationRange EnclosingText(EditAutomationUnit unit, int position)
    {
        if (position >= document.Length)
        {
            return EditAutomationRange.At(document.Length);
        }

        EditAutomationWindow window = EditAutomationWindow.Around(document, position);
        int column = position - window.Start;
        if (column >= window.Text.Length)
        {
            return new EditAutomationRange(position, position + 1);
        }

        (int start, int end) = FindTextUnit(unit, window.Text, column);
        return new EditAutomationRange(window.Start + start, window.Start + end);
    }

    private int NextText(EditAutomationUnit unit, int position)
    {
        EditAutomationRange unitRange = EnclosingText(unit, position);
        return unitRange.IsEmpty ? document.Length : unitRange.End;
    }

    private int PreviousText(EditAutomationUnit unit, int position)
    {
        EditAutomationWindow window = EditAutomationWindow.Around(document, position);
        int column = position - window.Start;
        if (column == 0)
        {
            return position - 1;
        }

        return window.Start + FindTextUnit(unit, window.Text, column - 1).Start;
    }

    private EditAutomationRange EnclosingRow(int position)
    {
        EditRowBounds row = rows.GetRowBounds(position);
        bool endsWithLineFeed = row.IsLastRow && row.End < document.Length;
        return new EditAutomationRange(row.Start, endsWithLineFeed ? row.End + 1 : row.End);
    }

    private int PreviousRow(int position)
    {
        int start = EnclosingRow(position).Start;
        return start < position ? start : EnclosingRow(position - 1).Start;
    }

    private EditAutomationRange EnclosingParagraph(int position)
    {
        EditLineTable lines = document.Lines;
        int line = lines.GetLineOfPosition(position);
        return new EditAutomationRange(lines.GetLineStart(line), lines.GetLineEnd(line));
    }

    private int PreviousParagraph(int position)
    {
        EditLineTable lines = document.Lines;
        int line = lines.GetLineOfPosition(position);
        return lines.GetLineStart(lines.GetLineStart(line) < position ? line : line - 1);
    }
}
