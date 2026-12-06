namespace cScratch.Core.Tools.Barcodes;

/// <summary>A barcode request the user can fix, such as text the chosen symbology cannot encode.</summary>
public sealed class BarcodeException : Exception
{
    public BarcodeException(string message)
        : base(message)
    {
    }

    public BarcodeException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
