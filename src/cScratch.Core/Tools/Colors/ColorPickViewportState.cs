namespace cScratch.Core.Tools.Colors;

/// <summary>How far an image is zoomed and scrolled; Zoom is device-independent pixels per image pixel and the scroll offsets are in device-independent pixels.</summary>
public readonly record struct ColorPickViewportState(double Zoom, double ScrollX, double ScrollY);
