namespace cScratch.Core.Search;

/// <summary>One searchable field of an item and its weight; a null value is skipped entirely.</summary>
internal readonly record struct FuseProperty(string? Value, double Weight);
