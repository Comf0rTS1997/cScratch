namespace cScratch.Core.Diff;

/// <summary>Shape of one intra-line token.</summary>
internal enum TextDiffTokenKind
{
    /// <summary>A single code point, identified by its (case-folded) scalar value.</summary>
    Single,

    /// <summary>A run of whitespace code points.</summary>
    Whitespace,

    /// <summary>A run of letters, digits and underscores.</summary>
    Word
}
