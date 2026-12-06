using cScratch.Editor;

namespace cScratch.Images;

/// <summary>A page that shows the images the editor's selections hold, fed by the selection follower.</summary>
public interface IImageReadSelectionTarget
{
    /// <summary>Shows these images, which the editor captured at this text version.</summary>
    void SetImages(IReadOnlyList<ScratchEditorImage> images, long textVersion);
}
