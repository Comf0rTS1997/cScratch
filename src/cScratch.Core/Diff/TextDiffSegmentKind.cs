namespace cScratch.Core.Diff;

/// <summary>Whether a span inside a modified line is shared with the other side.</summary>
public enum TextDiffSegmentKind
{
    /// <summary>Text present on both sides.</summary>
    Unchanged,

    /// <summary>Text only on the right side.</summary>
    Inserted,

    /// <summary>Text only on the left side.</summary>
    Deleted
}
