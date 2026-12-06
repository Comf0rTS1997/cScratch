namespace cScratch.Core.Editing;

/// <summary>A cluster in its row: Start counts from the start of the paragraph and X from the left edge of the row.</summary>
public readonly record struct EditLayoutCluster(int Start, int Length, double X, double Width, EditLayoutClusterKind Kind, double Height)
{
    public double Right => X + Width;

    public int End => Start + Length;
}
