namespace cScratch.Core.Diff;

/// <summary>Unit used to highlight changes inside a modified line.</summary>
public enum TextDiffGranularity
{
    /// <summary>Highlights individual characters; surrogate pairs always stay whole.</summary>
    Character,

    /// <summary>Highlights whole words, whitespace runs and single punctuation characters.</summary>
    Word
}
