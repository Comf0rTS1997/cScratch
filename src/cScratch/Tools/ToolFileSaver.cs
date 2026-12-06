using cScratch.Services;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace cScratch.Tools;

public sealed class ToolFileSaver : IToolFileSaver
{
    private const string PngFileTypeName = "PNG image";
    private const string PngExtension = ".png";

    private readonly IWindowHost windowHost;

    public ToolFileSaver(IWindowHost windowHost)
    {
        this.windowHost = windowHost;
    }

    public async Task<bool> SavePngAsync(byte[] png, string suggestedFileName)
    {
        ArgumentNullException.ThrowIfNull(png);
        ArgumentNullException.ThrowIfNull(suggestedFileName);

        FileSavePicker picker = new()
        {
            SuggestedStartLocation = PickerLocationId.PicturesLibrary,
            SuggestedFileName = suggestedFileName,
            DefaultFileExtension = PngExtension
        };
        picker.FileTypeChoices.Add(PngFileTypeName, [PngExtension]);

        // Unpackaged apps must hand the picker an owner window explicitly.
        InitializeWithWindow.Initialize(picker, windowHost.Handle);

        StorageFile? file = await picker.PickSaveFileAsync();
        if (file is null)
        {
            return false;
        }

        await FileIO.WriteBytesAsync(file, png);
        return true;
    }
}
