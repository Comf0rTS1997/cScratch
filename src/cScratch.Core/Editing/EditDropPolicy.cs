namespace cScratch.Core.Editing;

/// <summary>Picks the effect of a drop: a drag that started in the editor moves unless Ctrl asks for a copy, data from elsewhere is copied.</summary>
public static class EditDropPolicy
{
    public static EditDropEffect Choose(EditDropContext context)
    {
        if (context.IsEditingSuspended || context.IsOverOrigin)
        {
            return EditDropEffect.None;
        }

        return context.IsOwnDrag ? ChooseForOwnDrag(context) : ChooseForOutsideData(context.Allowed);
    }

    /// <summary>Files from File Explorer are only ever copied, because a move reply can make the source delete the user's file.</summary>
    public static EditDropEffect ChooseForFiles(EditDropEffect allowed, bool isEditingSuspended)
    {
        return !isEditingSuspended && allowed.HasFlag(EditDropEffect.Copy) ? EditDropEffect.Copy : EditDropEffect.None;
    }

    private static EditDropEffect ChooseForOwnDrag(EditDropContext context)
    {
        EditDropEffect wanted = context.IsCopyRequested ? EditDropEffect.Copy : EditDropEffect.Move;
        if (context.Allowed.HasFlag(wanted))
        {
            return wanted;
        }

        return wanted == EditDropEffect.Move && context.Allowed.HasFlag(EditDropEffect.Copy) ? EditDropEffect.Copy : EditDropEffect.None;
    }

    // A source that allows only a move gets one, since a copy would leave its data in place without the user asking for that.
    private static EditDropEffect ChooseForOutsideData(EditDropEffect allowed)
    {
        if (allowed.HasFlag(EditDropEffect.Copy))
        {
            return EditDropEffect.Copy;
        }

        return allowed.HasFlag(EditDropEffect.Move) ? EditDropEffect.Move : EditDropEffect.None;
    }
}
