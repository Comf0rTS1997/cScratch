using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditContextMenuStateTests
{
    private static readonly EditContextMenuInput Idle = new(0, false, false, false, false, false, false, false, false);

    [Fact]
    public void From_IdleEditor_ShowsAndEnablesNothing()
    {
        Assert.Equal(default(EditContextMenuState), EditContextMenuState.From(Idle));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void From_CanSplit_FollowsSplitAvailability(bool canSplit)
    {
        EditContextMenuState state = EditContextMenuState.From(Idle with { CanSplit = canSplit });

        Assert.Equal(canSplit, state.ShowSplit);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(6, true)]
    public void From_SelectionCount_ShowsCompareFromTwoSelections(int selectionCount, bool expected)
    {
        EditContextMenuState state = EditContextMenuState.From(Idle with { SelectionCount = selectionCount });

        Assert.Equal(expected, state.ShowCompare);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void From_HasImage_FollowsImageAvailability(bool hasImage)
    {
        EditContextMenuState state = EditContextMenuState.From(Idle with { HasImage = hasImage });

        Assert.Equal(hasImage, state.ShowReadImage);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    public void From_History_EnablesUndoAndRedoOnlyWhenNotSuspended(bool available, bool suspended, bool expected)
    {
        EditContextMenuState state = EditContextMenuState.From(Idle with { CanUndo = available, CanRedo = available, IsEditingSuspended = suspended });

        Assert.Equal(expected, state.CanUndo);
        Assert.Equal(expected, state.CanRedo);
    }

    [Fact]
    public void From_UndoOnlyAvailable_LeavesRedoOff()
    {
        EditContextMenuState state = EditContextMenuState.From(Idle with { CanUndo = true });

        Assert.True(state.CanUndo);
        Assert.False(state.CanRedo);
    }

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(true, false, true, true)]
    [InlineData(false, true, false, false)]
    [InlineData(true, true, false, true)]
    public void From_Selection_EnablesCutOnlyWhenNotSuspendedAndCopyWhenSelected(bool hasSelection, bool suspended, bool expectedCut, bool expectedCopy)
    {
        EditContextMenuState state = EditContextMenuState.From(Idle with { HasSelection = hasSelection, IsEditingSuspended = suspended });

        Assert.Equal(expectedCut, state.CanCut);
        Assert.Equal(expectedCopy, state.CanCopy);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    public void From_Clipboard_EnablesPasteOnlyWhenNotSuspended(bool clipboardUsable, bool suspended, bool expected)
    {
        EditContextMenuState state = EditContextMenuState.From(Idle with { CanPaste = clipboardUsable, IsEditingSuspended = suspended });

        Assert.Equal(expected, state.CanPaste);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void From_HasText_FollowsSelectAllAvailability(bool hasText)
    {
        EditContextMenuState state = EditContextMenuState.From(Idle with { HasText = hasText });

        Assert.Equal(hasText, state.CanSelectAll);
    }

    [Fact]
    public void From_SuspendedEditor_KeepsTheCommandsThatDoNotEdit()
    {
        EditContextMenuInput input = new(3, true, true, true, true, true, true, true, true);

        EditContextMenuState state = EditContextMenuState.From(input);

        Assert.True(state.ShowSplit);
        Assert.True(state.ShowCompare);
        Assert.True(state.ShowReadImage);
        Assert.True(state.CanCopy);
        Assert.True(state.CanSelectAll);
        Assert.False(state.CanUndo);
        Assert.False(state.CanRedo);
        Assert.False(state.CanCut);
        Assert.False(state.CanPaste);
    }

    [Fact]
    public void From_EditableEditorWithEverything_EnablesAllCommands()
    {
        EditContextMenuInput input = new(2, true, true, true, true, false, true, true, true);

        Assert.Equal(new EditContextMenuState(true, true, true, true, true, true, true, true, true), EditContextMenuState.From(input));
    }
}
