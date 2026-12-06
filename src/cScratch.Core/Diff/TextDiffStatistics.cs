namespace cScratch.Core.Diff;

/// <summary>Summary counts of a diff; character counts are UTF-16 units and exclude line endings.</summary>
/// <param name="LinesAdded">Rows of kind Inserted.</param>
/// <param name="LinesDeleted">Rows of kind Deleted.</param>
/// <param name="LinesModified">Rows of kind Modified.</param>
/// <param name="LinesUnchanged">Rows of kind Unchanged.</param>
/// <param name="CharactersAdded">Inserted segments of modified rows plus the full text of inserted rows.</param>
/// <param name="CharactersDeleted">Deleted segments of modified rows plus the full text of deleted rows.</param>
public sealed record TextDiffStatistics(
    int LinesAdded,
    int LinesDeleted,
    int LinesModified,
    int LinesUnchanged,
    int CharactersAdded,
    int CharactersDeleted)
{
    public int CharactersChanged => CharactersAdded + CharactersDeleted;
}
