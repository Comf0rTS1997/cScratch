namespace cScratch.Tools;

/// <summary>The options of a byte text page at the moment a conversion starts, so a result can tell whether it is still current.</summary>
public sealed record ByteTextConvertOptions(int EncodingIndex, int FormatIndex, bool GroupIntoBytes);
