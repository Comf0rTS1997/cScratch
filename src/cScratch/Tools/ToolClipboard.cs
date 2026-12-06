using System.Runtime.InteropServices;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Streams;

namespace cScratch.Tools;

public sealed class ToolClipboard : IToolClipboard
{
    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        DataPackage package = new() { RequestedOperation = DataPackageOperation.Copy };
        package.SetText(text);
        Publish(package);
    }

    public async Task SetPngAsync(byte[] png)
    {
        // The package keeps the stream alive until the data is rendered, so it is not disposed here.
        InMemoryRandomAccessStream stream = await ToolPng.ToStreamAsync(png);
        DataPackage package = new() { RequestedOperation = DataPackageOperation.Copy };
        package.SetBitmap(RandomAccessStreamReference.CreateFromStream(stream));
        Publish(package);
    }

    private static void Publish(DataPackage package)
    {
        try
        {
            Clipboard.SetContent(package);
        }
        catch (COMException exception)
        {
            throw new ToolClipboardException($"Windows couldn't copy to the clipboard: {exception.Message}", exception);
        }

        // Flushing renders the data now, so the copy survives cScratch closing.
        try
        {
            Clipboard.Flush();
        }
        catch (COMException exception)
        {
            throw new ToolClipboardException($"The copy may be lost when cScratch closes, because Windows couldn't keep it on the clipboard: {exception.Message}", exception);
        }
    }
}
