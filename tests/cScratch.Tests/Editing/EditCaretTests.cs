using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditCaretTests
{
    [Fact]
    public void At_IsAnEmptySelection()
    {
        EditCaret caret = EditCaret.At(4);

        Assert.True(caret.IsEmpty);
        Assert.Equal(EditSelection.Caret(4), caret.Selection);
    }

    [Fact]
    public void MoveTo_WithoutExtend_CollapsesTheSelection()
    {
        EditCaret caret = new EditCaret(2, 6, false).MoveTo(9, false, false);

        Assert.Equal(EditCaret.At(9), caret);
    }

    [Fact]
    public void MoveTo_Extending_KeepsTheAnchor()
    {
        EditCaret caret = EditCaret.At(5).MoveTo(2, true, false);

        Assert.Equal(new EditSelection(2, 3), caret.Selection);
        Assert.Equal(5, caret.Anchor);
    }

    [Fact]
    public void FromSelection_PutsTheCaretAtTheEnd()
    {
        EditCaret caret = EditCaret.FromSelection(new EditSelection(3, 4));

        Assert.Equal(3, caret.Anchor);
        Assert.Equal(7, caret.Position);
    }

    [Fact]
    public void ClampTo_LimitsBothEnds()
    {
        EditCaret caret = new EditCaret(-3, 50, true).ClampTo(10);

        Assert.Equal(new EditCaret(0, 10, true), caret);
    }
}
