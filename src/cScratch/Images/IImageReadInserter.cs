using cScratch.Editor;

namespace cScratch.Images;

/// <summary>Puts text into the editor right after an image.</summary>
public interface IImageReadInserter
{
    /// <summary>Returns false when the text changed since the image was captured and the image cannot be found again.</summary>
    bool TryInsertAfter(ScratchEditorImage image, long capturedTextVersion, string text);
}
