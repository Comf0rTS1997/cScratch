namespace cScratch.Core.Editing;

/// <summary>One shaped cluster of text as the measurer reports it; Height is zero for text and the object's height for an embedded object.</summary>
public readonly record struct EditTextCluster(int Length, double Width, bool CanBreakAfter, bool IsWhitespace, double Height);
