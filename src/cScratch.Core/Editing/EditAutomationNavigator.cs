namespace cScratch.Core.Editing;

/// <summary>Expands and moves text ranges by units the way a screen reader expects, and splits a range into the rows it covers.</summary>
public sealed class EditAutomationNavigator
{
    private readonly EditDocument document;
    private readonly IEditAutomationRows rows;
    private readonly EditAutomationBoundaries boundaries;

    public EditAutomationNavigator(EditDocument document, IEditAutomationRows rows)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(rows);
        this.document = document;
        this.rows = rows;
        boundaries = new EditAutomationBoundaries(document, rows);
    }

    /// <summary>The unit at the start of the range, which a longer range shrinks to and a shorter one grows to.</summary>
    public EditAutomationRange Expand(EditAutomationRange range, EditAutomationUnit unit)
    {
        return boundaries.Enclosing(unit, range.Clamp(document.Length).Start);
    }

    /// <summary>Moves a whole range by units, keeping an empty range empty and turning any other into the unit it lands on.</summary>
    public EditAutomationMoveResult Move(EditAutomationRange range, EditAutomationUnit unit, int count)
    {
        EditAutomationRange current = range.Clamp(document.Length);
        if (count == 0)
        {
            return new EditAutomationMoveResult(current, 0);
        }

        bool isEmpty = current.IsEmpty;
        int origin = isEmpty ? current.Start : boundaries.Enclosing(unit, current.Start).Start;
        (int position, int moved) = Step(unit, origin, count, isEmpty);
        EditAutomationRange landed = isEmpty ? EditAutomationRange.At(position) : boundaries.Enclosing(unit, position);
        return new EditAutomationMoveResult(landed, moved);
    }

    /// <summary>Moves one end by units, dragging the other end along when it would be passed.</summary>
    public EditAutomationMoveResult MoveEndpoint(EditAutomationRange range, EditAutomationEndpoint endpoint, EditAutomationUnit unit, int count)
    {
        EditAutomationRange current = range.Clamp(document.Length);
        (int position, int moved) = Step(unit, current.GetEndpoint(endpoint), count, true);
        return new EditAutomationMoveResult(current.WithEndpoint(endpoint, position), moved);
    }

    /// <summary>Splits the part of the range that is visible into one piece per row.</summary>
    public EditAutomationRange[] SplitIntoRows(EditAutomationRange range, EditAutomationRange visible)
    {
        if (!range.Clamp(document.Length).TryIntersect(visible, out EditAutomationRange part))
        {
            return [];
        }

        List<EditAutomationRange> pieces = [];
        int position = part.Start;
        while (true)
        {
            EditRowBounds row = rows.GetRowBounds(position);
            pieces.Add(new EditAutomationRange(position, Math.Clamp(row.End, position, part.End)));
            int next = row.IsLastRow ? row.End + 1 : row.End;
            if (next >= part.End || next <= position)
            {
                return pieces.ToArray();
            }

            position = next;
        }
    }

    // Counts only the boundaries actually passed, so asking for more units than the text holds reports how far it got.
    private (int Position, int Moved) Step(EditAutomationUnit unit, int origin, int count, bool canReachEnd)
    {
        bool isForward = count > 0;
        int step = isForward ? 1 : -1;
        int position = origin;
        int moved = 0;
        for (int remaining = count; remaining != 0; remaining -= step)
        {
            int next = isForward ? boundaries.Next(unit, position) : boundaries.Previous(unit, position);
            if (next == position || (isForward && !canReachEnd && next >= document.Length))
            {
                break;
            }

            position = next;
            moved += step;
        }

        return (position, moved);
    }
}
