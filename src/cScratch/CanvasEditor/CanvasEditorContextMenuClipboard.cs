using System.Runtime.InteropServices;
using Windows.ApplicationModel.DataTransfer;

namespace cScratch.Editor;

/// <summary>Tells the context menu whether the clipboard holds something the editor can paste.</summary>
internal static class CanvasEditorContextMenuClipboard
{
    public static bool CanPaste()
    {
        try
        {
            DataPackageView content = Clipboard.GetContent();
            return content.Contains(StandardDataFormats.Text) || ScratchEditorImageSource.MayCarryImages(content);
        }
        catch (COMException)
        {
            // Another app holding the clipboard open is no error while a menu opens, the paste item just stays off.
            return false;
        }
    }
}
