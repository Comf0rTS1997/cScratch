namespace cScratch.Core.Editing;

/// <summary>Bounds of the undo history and the idle gap that ends a typing burst.</summary>
public sealed record EditHistoryOptions(int MaxEntries, long MaxTotalCharacters, TimeSpan TypingIdleGap)
{
    public const int DefaultMaxEntries = 500;

    /// <summary>Room for undoing a whole-document transform of a 20 MB text, which stores both old and new text.</summary>
    public const long DefaultMaxTotalCharacters = 50_000_000;

    public const int DefaultTypingIdleGapMilliseconds = 1_000;

    public static EditHistoryOptions Default { get; } = new(
        DefaultMaxEntries,
        DefaultMaxTotalCharacters,
        TimeSpan.FromMilliseconds(DefaultTypingIdleGapMilliseconds));
}
