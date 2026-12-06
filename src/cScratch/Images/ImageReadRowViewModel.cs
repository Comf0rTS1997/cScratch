using CommunityToolkit.Mvvm.Input;

namespace cScratch.Images;

/// <summary>One finding in an image, with commands to copy it or insert it after the image.</summary>
public sealed partial class ImageReadRowViewModel
{
    private readonly Action<string> copy;
    private readonly Action<string> insert;

    public ImageReadRowViewModel(string label, string text, Action<string> copy, Action<string> insert)
    {
        Label = label;
        Text = text;
        this.copy = copy;
        this.insert = insert;
    }

    /// <summary>What the row shows, such as "QR Code: Hello" for a barcode or the line itself for text.</summary>
    public string Label { get; }

    /// <summary>What Copy and Insert use: the decoded text without the symbology name.</summary>
    public string Text { get; }

    [RelayCommand]
    private void Copy()
    {
        copy(Text);
    }

    [RelayCommand]
    private void Insert()
    {
        insert(Text);
    }
}
