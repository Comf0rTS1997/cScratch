namespace cScratch.Core.Diff;

/// <summary>Terminator that follows a line; only the last line of a text has none.</summary>
public enum TextDiffLineEnding
{
    None,
    LineFeed,
    CarriageReturnLineFeed,
    CarriageReturn
}
