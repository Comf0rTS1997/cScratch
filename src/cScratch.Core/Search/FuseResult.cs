namespace cScratch.Core.Search;

/// <summary>Position of a matched item, its averaged weighted score (lower is better) and whether its main property holds the words as a phrase.</summary>
internal readonly record struct FuseResult(int Index, double Score, bool IsPhraseMatch);
