using cScratch.Editor;

namespace cScratch.Images;

/// <summary>What a result row can do with its text.</summary>
public interface IImageReadActions
{
    void Copy(string text);

    void InsertAfter(ScratchEditorImage image, string text);
}
