namespace cScratch.Core.Editing;

/// <summary>One visual row of a paragraph; Top counts from the top of the paragraph and the characters are [Start, End) of the paragraph.</summary>
public readonly record struct EditLayoutRow(int Start, int End, int FirstCluster, int ClusterCount, double Width, double Top, double Height);
