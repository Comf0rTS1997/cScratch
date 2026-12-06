using System.Runtime.InteropServices;
using cScratch.Core.Editing;
using Windows.ApplicationModel.DataTransfer;

namespace cScratch.Editor;

/// <summary>Cut, copy and paste of plain text.</summary>
public sealed partial class CanvasEditor
{
    private const string ClipboardBusyMessage = "The clipboard is in use by another app, so nothing was pasted. Try again.";
    private const string ClipboardWriteFailedMessage = "The clipboard is in use by another app, so nothing was copied. Try again.";
    private const string WindowsLineBreak = "\r\n";
    private const string EditorLineBreak = "\n";

    private static DataPackageView ReadClipboardContent()
    {
        try
        {
            return Clipboard.GetContent();
        }
        catch (COMException exception)
        {
            throw new InvalidOperationException(ClipboardBusyMessage, exception);
        }
    }

    private static async Task<string?> ReadClipboardTextAsync(DataPackageView content)
    {
        try
        {
            return content.Contains(StandardDataFormats.Text) ? await content.GetTextAsync() : null;
        }
        catch (COMException exception)
        {
            throw new InvalidOperationException(ClipboardBusyMessage, exception);
        }
    }

    private static void WriteClipboardText(string text)
    {
        DataPackage package = new();
        package.SetText(text.Replace(EditorLineBreak, WindowsLineBreak, StringComparison.Ordinal));
        try
        {
            Clipboard.SetContent(package);
        }
        catch (COMException exception)
        {
            throw new InvalidOperationException(ClipboardWriteFailedMessage, exception);
        }
    }

    /// <summary>Pastes text when the clipboard has any, otherwise whatever embedded objects it holds, so a copied table never becomes a picture.</summary>
    private async Task PasteClipboardAsync()
    {
        if (IsEditingSuspended)
        {
            return;
        }

        DataPackageView content = ReadClipboardContent();
        string? text = await ReadClipboardTextAsync(content);
        if (text is null)
        {
            await PasteObjectsAsync(content);
            return;
        }

        if (!IsEditingSuspended)
        {
            InsertAtSelection(text);
        }
    }

    /// <summary>Copies the selected text as plain text without object characters; false when nothing is selected.</summary>
    private bool TryCopySelection()
    {
        EditSelection selection = Selection;
        if (selection.IsEmpty)
        {
            return false;
        }

        WriteClipboardText(EditObjectMarker.Strip(document.GetText(selection.Start, selection.Length)));
        return true;
    }

    private void CutSelection()
    {
        if (!IsEditingSuspended && TryCopySelection())
        {
            DeleteSelection();
        }
    }
}
