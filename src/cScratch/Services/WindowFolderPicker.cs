using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace cScratch.Services;

public sealed class WindowFolderPicker : IFolderPicker
{
    // The picker refuses to open without at least one file type filter.
    private const string AnyFileType = "*";

    private readonly IWindowHost windowHost;

    public WindowFolderPicker(IWindowHost windowHost)
    {
        this.windowHost = windowHost;
    }

    public async Task<string?> PickFolderAsync()
    {
        FolderPicker picker = new()
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary
        };
        picker.FileTypeFilter.Add(AnyFileType);

        // Unpackaged apps must hand the picker an owner window explicitly.
        InitializeWithWindow.Initialize(picker, windowHost.Handle);

        StorageFolder? folder = await picker.PickSingleFolderAsync();
        return folder?.Path;
    }
}
