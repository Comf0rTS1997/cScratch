namespace cScratch.Core.Tools.Colors;

/// <summary>The color as a screen shows it: 8-bit straight sRGB after any gamut mapping.</summary>
public readonly record struct ColorConvertSwatch(byte Red, byte Green, byte Blue, byte Alpha);
