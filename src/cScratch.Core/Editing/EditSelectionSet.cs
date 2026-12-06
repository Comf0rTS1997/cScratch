namespace cScratch.Core.Editing;

public static class EditSelectionSet
{
    /// <summary>Drops empty selections, sorts the rest and merges overlapping ones; touching selections stay separate.</summary>
    public static IReadOnlyList<EditSelection> Merge(IEnumerable<EditSelection> selections)
    {
        ArgumentNullException.ThrowIfNull(selections);
        List<EditSelection> merged = [];
        foreach (EditSelection selection in selections.Where(selection => !selection.IsEmpty).OrderBy(selection => selection.Start))
        {
            if (merged.Count > 0 && selection.Start < merged[^1].End)
            {
                EditSelection last = merged[^1];
                merged[^1] = new EditSelection(last.Start, Math.Max(last.End, selection.End) - last.Start);
                continue;
            }

            merged.Add(selection);
        }

        return merged;
    }
}
