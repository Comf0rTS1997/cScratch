using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditSelectionSetTests
{
    [Fact]
    public void Merge_SortsAndDropsEmptySelections()
    {
        IReadOnlyList<EditSelection> merged = EditSelectionSet.Merge([new EditSelection(10, 2), EditSelection.Caret(4), new EditSelection(0, 3)]);

        Assert.Equal([new EditSelection(0, 3), new EditSelection(10, 2)], merged);
    }

    [Fact]
    public void Merge_CombinesOverlappingSelections()
    {
        IReadOnlyList<EditSelection> merged = EditSelectionSet.Merge([new EditSelection(5, 10), new EditSelection(0, 6), new EditSelection(12, 1)]);

        Assert.Equal([new EditSelection(0, 15)], merged);
    }

    [Fact]
    public void Merge_KeepsTouchingSelectionsSeparate()
    {
        IReadOnlyList<EditSelection> merged = EditSelectionSet.Merge([new EditSelection(3, 2), new EditSelection(0, 3)]);

        Assert.Equal([new EditSelection(0, 3), new EditSelection(3, 2)], merged);
    }

    [Fact]
    public void Merge_DuplicateSelections_CollapseToOne()
    {
        IReadOnlyList<EditSelection> merged = EditSelectionSet.Merge([new EditSelection(2, 4), new EditSelection(2, 4)]);

        Assert.Equal([new EditSelection(2, 4)], merged);
    }
}
