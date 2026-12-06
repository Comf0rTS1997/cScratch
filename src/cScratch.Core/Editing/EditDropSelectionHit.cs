namespace cScratch.Core.Editing;

/// <summary>Tells whether a press lies on the selected text, which a drag may pick up, instead of next to it.</summary>
public static class EditDropSelectionHit
{
    /// <summary>The hit position is the nearest boundary to the pointer, so at the two edges the pointer must also be on the selected side; both x values are row-local.</summary>
    public static bool IsInside(EditSelection selection, EditHitResult hit, double pointerX, double hitX)
    {
        if (selection.IsEmpty || hit.Position < selection.Start || hit.Position > selection.End)
        {
            return false;
        }

        if (hit.Position == selection.Start)
        {
            return !hit.IsUpstream && pointerX >= hitX;
        }

        return hit.Position < selection.End || pointerX <= hitX;
    }
}
