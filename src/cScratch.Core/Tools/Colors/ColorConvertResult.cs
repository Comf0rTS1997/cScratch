namespace cScratch.Core.Tools.Colors;

/// <summary>A color in every format, and whether the sRGB-only formats had to gamut-map it to fit.</summary>
public sealed record ColorConvertResult(IReadOnlyList<ColorConvertEntry> Entries, bool WasGamutMapped, ColorConvertSwatch Swatch);
