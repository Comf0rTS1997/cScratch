using cScratch.Core.Editing;
using cScratch.Core.Scripting;

namespace cScratch.Tests.Editing;

public sealed class EditReplacementPlanTests
{
    private const string Document = "hello world";

    [Fact]
    public void Create_SelectionReplacement_SelectsNewText()
    {
        EditReplacementPlan plan = Create(6, [new EditSelection(6, 5)], Replace(6, 5, "there!"));

        Assert.Equal(new EditSelection(6, 6), plan.SelectionAfter);
    }

    [Fact]
    public void Create_ReplacementOfOneOfSeveralSelections_SelectsNewText()
    {
        EditReplacementPlan plan = Create(0, [new EditSelection(0, 5), new EditSelection(6, 5)], Replace(0, 5, "HELLO"));

        Assert.Equal(new EditSelection(0, 5), plan.SelectionAfter);
    }

    [Theory]
    [InlineData(9, 3, 3)]
    [InlineData(2, 3, 2)]
    [InlineData(0, 20, 0)]
    public void Create_WholeDocumentReplacement_KeepsCaretWithinNewText(int caret, int newLength, int expectedCaret)
    {
        EditReplacementPlan plan = Create(caret, [], Replace(0, Document.Length, new string('x', newLength)));

        Assert.Equal(EditSelection.Caret(expectedCaret), plan.SelectionAfter);
    }

    [Fact]
    public void Create_SelectionCoveringWholeDocument_SelectsNewText()
    {
        EditReplacementPlan plan = Create(0, [new EditSelection(0, Document.Length)], Replace(0, Document.Length, "HELLO"));

        Assert.Equal(new EditSelection(0, 5), plan.SelectionAfter);
    }

    [Fact]
    public void Create_InsertionAtCaret_PutsCaretAfterInsertedText()
    {
        EditReplacementPlan plan = Create(5, [], Replace(5, 0, ", dear"));

        Assert.Equal(EditSelection.Caret(11), plan.SelectionAfter);
    }

    [Fact]
    public void Create_SeveralReplacements_PutsCaretAfterLastInNewCoordinates()
    {
        EditReplacementPlan plan = Create(0, [new EditSelection(0, 5), new EditSelection(6, 5)], Replace(0, 5, "hi"), Replace(6, 5, "earth"));

        Assert.Equal(EditSelection.Caret(8), plan.SelectionAfter);
    }

    [Fact]
    public void Create_CarriageReturnsInNewText_AreNormalizedBeforeMeasuring()
    {
        EditReplacementPlan plan = Create(6, [new EditSelection(6, 5)], Replace(6, 5, "a\r\nb\rc"));

        Assert.Equal("a\nb\nc", plan.Replacements[0].NewText);
        Assert.Equal(new EditSelection(6, 5), plan.SelectionAfter);
    }

    [Fact]
    public void Create_AdjacentReplacements_AreAccepted()
    {
        EditReplacementPlan plan = Create(0, [], Replace(0, 5, "A"), Replace(5, 1, "B"));

        Assert.Equal(2, plan.Replacements.Count);
    }

    [Fact]
    public void Create_EmptyList_KeepsClampedCaret()
    {
        EditReplacementPlan plan = EditReplacementPlan.Create(Document.Length, 30, [], []);

        Assert.Empty(plan.Replacements);
        Assert.Equal(EditSelection.Caret(Document.Length), plan.SelectionAfter);
    }

    [Fact]
    public void Create_DescendingSpans_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(0, [], Replace(6, 1, "w"), Replace(0, 1, "h")));
    }

    [Fact]
    public void Create_OverlappingSpans_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(0, [], Replace(0, 4, "x"), Replace(3, 2, "y")));
    }

    [Fact]
    public void Create_SpanBeyondText_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(0, [], Replace(8, 4, "x")));
    }

    [Fact]
    public void Create_NegativeStart_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(0, [], Replace(-1, 1, "x")));
    }

    private static EditReplacementPlan Create(int caretIndex, EditSelection[] selections, params ScriptReplacement[] replacements)
    {
        return EditReplacementPlan.Create(Document.Length, caretIndex, selections, replacements);
    }

    private static ScriptReplacement Replace(int start, int length, string newText)
    {
        return new ScriptReplacement(new ScriptTextSpan(start, length), newText);
    }
}
