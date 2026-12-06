using cScratch.Editor;

namespace cScratch.Images;

/// <summary>Shows the text and barcodes read from images.</summary>
public interface IImageReadService
{
    /// <summary>Opens the page, which reads the images in the selections, or every image when nothing is selected, and follows the selections while it is visible.</summary>
    void ShowFollowingSelection();

    /// <summary>Opens the page with only this image, until the selection next changes.</summary>
    void ShowImage(ScratchEditorImage image);
}
