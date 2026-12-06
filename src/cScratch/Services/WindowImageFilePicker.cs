using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;
using WinRT.Interop;

namespace cScratch.Services;

public sealed class WindowImageFilePicker : IImageFilePicker
{
    private static readonly string[] imageExtensions = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp"];

    private readonly IWindowHost windowHost;

    public WindowImageFilePicker(IWindowHost windowHost)
    {
        this.windowHost = windowHost;
    }

    public async Task<IRandomAccessStream?> PickImageAsync()
    {
        FileOpenPicker picker = new()
        {
            SuggestedStartLocation = PickerLocationId.PicturesLibrary
        };

        foreach (string extension in imageExtensions)
        {
            picker.FileTypeFilter.Add(extension);
        }

        // Unpackaged apps must hand the picker an owner window explicitly.
        InitializeWithWindow.Initialize(picker, windowHost.Handle);

        StorageFile? file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            return null;
        }

        return await file.OpenReadAsync();
    }
}
