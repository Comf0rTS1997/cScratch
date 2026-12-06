namespace cScratch.Core.Editing;

/// <summary>Lets the document keep the payloads of embedded images in step with the markers that stand for them, so undo and redo bring the images back.</summary>
public sealed class EditImageBinder : IEditChangeBinder
{
    private readonly EditImageIndex index;

    public EditImageBinder(EditImageIndex index)
    {
        ArgumentNullException.ThrowIfNull(index);
        this.index = index;
    }

    public IReadOnlyList<EditChange> Bind(EditBuffer text, IReadOnlyList<EditChange> changes)
    {
        return index.Bind(changes);
    }

    public void Commit(EditBuffer text, IReadOnlyList<EditChange> changes)
    {
        index.Commit(changes);
    }
}
