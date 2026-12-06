namespace cScratch.Core.Editing;

/// <summary>Follows the embedded objects of a document, such as images, across the changes that remove or insert them.</summary>
public interface IEditChangeBinder
{
    /// <summary>Attaches the payloads of removed objects to the changes; the text is the document before the changes.</summary>
    IReadOnlyList<EditChange> Bind(EditBuffer text, IReadOnlyList<EditChange> changes);

    /// <summary>Updates the tracked objects for changes about to be applied to the text; the changes carry the attachments of what they insert.</summary>
    void Commit(EditBuffer text, IReadOnlyList<EditChange> changes);
}
