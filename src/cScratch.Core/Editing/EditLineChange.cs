namespace cScratch.Core.Editing;

/// <summary>OldCount lines from FirstLine became NewCount lines; the index refers to the lines after the changes listed before this one.</summary>
public readonly record struct EditLineChange(int FirstLine, int OldCount, int NewCount)
{
    public bool IsStructural => OldCount != NewCount;
}
