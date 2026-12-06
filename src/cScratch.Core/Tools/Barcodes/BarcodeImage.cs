namespace cScratch.Core.Tools.Barcodes;

/// <summary>A raster image as raw premultiplied BGRA32 bytes, four per pixel, row by row.</summary>
public sealed record BarcodeImage(int Width, int Height, byte[] Bgra32Pixels);
