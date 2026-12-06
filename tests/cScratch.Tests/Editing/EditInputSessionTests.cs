using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditInputSessionTests
{
    private static readonly EditSelection CaretAtFive = EditSelection.Caret(5);

    [Fact]
    public void OnTextChanged_Typing_InsertsTheGainedTextAtTheCaret()
    {
        EditInputSession session = new();

        EditInputEdit? edit = session.OnTextChanged("a", CaretAtFive);

        Assert.Equal(new EditInputEdit(5, 0, "a"), edit);
    }

    [Fact]
    public void OnTextChanged_Typing_ReplacesTheSelection()
    {
        EditInputSession session = new();

        EditInputEdit? edit = session.OnTextChanged("x", new EditSelection(2, 3));

        Assert.Equal(new EditInputEdit(2, 3, "x"), edit);
    }

    [Fact]
    public void OnTextChanged_SurrogatePair_ArrivesWhole()
    {
        EditInputSession session = new();

        EditInputEdit? edit = session.OnTextChanged("😀", CaretAtFive);

        Assert.Equal(new EditInputEdit(5, 0, "😀"), edit);
    }

    [Fact]
    public void OnTextChanged_BeforeTheSinkIsCleared_InsertsOnlyTheNewText()
    {
        EditInputSession session = new();
        session.OnTextChanged("a", CaretAtFive);

        EditInputEdit? edit = session.OnTextChanged("ab", EditSelection.Caret(6));

        Assert.Equal(new EditInputEdit(6, 0, "b"), edit);
    }

    [Fact]
    public void OnTextChanged_SameLetterTypedAgain_IsNotLost()
    {
        EditInputSession session = new();
        session.OnTextChanged("a", CaretAtFive);

        EditInputEdit? edit = session.OnTextChanged("aa", EditSelection.Caret(6));

        Assert.Equal(new EditInputEdit(6, 0, "a"), edit);
    }

    [Fact]
    public void OnTextChanged_ClearingTheSink_MakesNoEdit()
    {
        EditInputSession session = new();
        session.OnTextChanged("a", CaretAtFive);

        EditInputEdit? edit = session.OnTextChanged(string.Empty, EditSelection.Caret(6));

        Assert.Null(edit);
        Assert.False(session.IsSinkDirty);
    }

    [Fact]
    public void OnTextChanged_TypingAfterTheSinkWasCleared_InsertsTheText()
    {
        EditInputSession session = new();
        session.OnTextChanged("a", CaretAtFive);
        session.OnTextChanged(string.Empty, EditSelection.Caret(6));

        EditInputEdit? edit = session.OnTextChanged("a", EditSelection.Caret(6));

        Assert.Equal(new EditInputEdit(6, 0, "a"), edit);
    }

    [Fact]
    public void IsSinkDirty_FollowsTheTextTheSinkKeeps()
    {
        EditInputSession session = new();
        Assert.False(session.IsSinkDirty);

        session.OnTextChanged("a", CaretAtFive);
        Assert.True(session.IsSinkDirty);

        session.OnTextChanged(string.Empty, CaretAtFive);
        Assert.False(session.IsSinkDirty);
    }

    [Fact]
    public void BeginComposition_ShowsNothingUntilTextArrives()
    {
        EditInputSession session = new();

        session.BeginComposition(CaretAtFive);

        Assert.True(session.IsComposing);
        Assert.Null(session.CompositionRange);
    }

    [Fact]
    public void OnTextChanged_Composing_ReplacesTheCompositionInPlace()
    {
        EditInputSession session = new();
        session.BeginComposition(CaretAtFive);

        EditInputEdit? first = session.OnTextChanged("n", CaretAtFive);
        EditInputEdit? second = session.OnTextChanged("ni", EditSelection.Caret(6));

        Assert.Equal(new EditInputEdit(5, 0, "n"), first);
        Assert.Equal(new EditInputEdit(5, 1, "ni"), second);
        Assert.Equal(new EditSelection(5, 2), session.CompositionRange);
    }

    [Fact]
    public void OnTextChanged_Composing_NeverReportsTheSinkAsDirty()
    {
        EditInputSession session = new();
        session.BeginComposition(CaretAtFive);

        session.OnTextChanged("ni", CaretAtFive);

        Assert.False(session.IsSinkDirty);
    }

    [Fact]
    public void OnTextChanged_Composing_SameTextAgain_MakesNoEdit()
    {
        EditInputSession session = new();
        session.BeginComposition(CaretAtFive);
        session.OnTextChanged("ni", CaretAtFive);

        EditInputEdit? edit = session.OnTextChanged("ni", EditSelection.Caret(7));

        Assert.Null(edit);
    }

    [Fact]
    public void OnTextChanged_Composing_ReplacesTheSelectionWithTheFirstText()
    {
        EditInputSession session = new();
        session.BeginComposition(new EditSelection(2, 3));

        EditInputEdit? first = session.OnTextChanged("a", new EditSelection(2, 3));
        EditInputEdit? second = session.OnTextChanged("ab", EditSelection.Caret(3));

        Assert.Equal(new EditInputEdit(2, 3, "a"), first);
        Assert.Equal(new EditInputEdit(2, 1, "ab"), second);
    }

    [Fact]
    public void OnTextChanged_Composing_ExcludesTextThatWasInTheSinkBefore()
    {
        EditInputSession session = new();
        session.OnTextChanged("a", CaretAtFive);
        session.BeginComposition(EditSelection.Caret(6));

        EditInputEdit? edit = session.OnTextChanged("an", EditSelection.Caret(6));

        Assert.Equal(new EditInputEdit(6, 0, "n"), edit);
    }

    [Fact]
    public void EndComposition_WithTheShownText_MakesNoEditAndStops()
    {
        EditInputSession session = new();
        session.BeginComposition(CaretAtFive);
        session.OnTextChanged("你", CaretAtFive);

        EditInputEdit? edit = session.EndComposition("你");

        Assert.Null(edit);
        Assert.False(session.IsComposing);
        Assert.Null(session.CompositionRange);
        Assert.True(session.IsSinkDirty);
    }

    [Fact]
    public void EndComposition_WithOtherText_CommitsItInPlaceOfTheShownText()
    {
        EditInputSession session = new();
        session.BeginComposition(CaretAtFive);
        session.OnTextChanged("ni", CaretAtFive);

        EditInputEdit? edit = session.EndComposition("你");

        Assert.Equal(new EditInputEdit(5, 2, "你"), edit);
    }

    [Fact]
    public void EndComposition_Cancelled_RemovesTheShownText()
    {
        EditInputSession session = new();
        session.BeginComposition(CaretAtFive);
        session.OnTextChanged("ni", CaretAtFive);

        EditInputEdit? edit = session.EndComposition(string.Empty);

        Assert.Equal(new EditInputEdit(5, 2, string.Empty), edit);
        Assert.False(session.IsComposing);
        Assert.False(session.IsSinkDirty);
    }

    [Fact]
    public void EndComposition_CancelledBeforeAnyText_KeepsTheSelection()
    {
        EditInputSession session = new();
        session.BeginComposition(new EditSelection(2, 3));

        EditInputEdit? edit = session.EndComposition(string.Empty);

        Assert.Null(edit);
    }

    [Fact]
    public void EndComposition_WithoutComposition_MakesNoEdit()
    {
        EditInputSession session = new();

        EditInputEdit? edit = session.EndComposition("x");

        Assert.Null(edit);
        Assert.False(session.IsComposing);
    }

    [Fact]
    public void EndComposition_ThenClearingTheSink_MakesNoEdit()
    {
        EditInputSession session = new();
        session.BeginComposition(CaretAtFive);
        session.OnTextChanged("你", CaretAtFive);
        session.EndComposition("你");

        EditInputEdit? edit = session.OnTextChanged(string.Empty, EditSelection.Caret(6));

        Assert.Null(edit);
        Assert.False(session.IsSinkDirty);
    }

    [Fact]
    public void EndComposition_ThenTyping_InsertsAtTheNewSelection()
    {
        EditInputSession session = new();
        session.BeginComposition(CaretAtFive);
        session.OnTextChanged("你", CaretAtFive);
        session.EndComposition("你");

        EditInputEdit? edit = session.OnTextChanged("你x", EditSelection.Caret(6));

        Assert.Equal(new EditInputEdit(6, 0, "x"), edit);
    }

    [Fact]
    public void Reset_StopsTheCompositionWithoutAnEdit()
    {
        EditInputSession session = new();
        session.BeginComposition(CaretAtFive);
        session.OnTextChanged("ni", CaretAtFive);

        session.Reset(string.Empty);

        Assert.False(session.IsComposing);
        Assert.Null(session.CompositionRange);
        Assert.Null(session.EndComposition("ni"));
    }

    [Fact]
    public void Reset_RemembersTheSinkText()
    {
        EditInputSession session = new();

        session.Reset("abc");

        Assert.True(session.IsSinkDirty);
    }

    [Theory]
    [InlineData(5, 0, true)]
    [InlineData(7, 0, true)]
    [InlineData(5, 2, true)]
    [InlineData(6, 0, true)]
    [InlineData(4, 0, false)]
    [InlineData(8, 0, false)]
    [InlineData(5, 3, false)]
    public void KeepsComposition_IsTrueOnlyInsideTheComposition(int start, int length, bool expected)
    {
        EditInputSession session = new();
        session.BeginComposition(CaretAtFive);
        session.OnTextChanged("ni", CaretAtFive);

        bool keeps = session.KeepsComposition(new EditSelection(start, length));

        Assert.Equal(expected, keeps);
    }

    [Fact]
    public void KeepsComposition_WithoutComposition_IsAlwaysTrue()
    {
        EditInputSession session = new();

        Assert.True(session.KeepsComposition(new EditSelection(40, 2)));
    }

    [Fact]
    public void KeepsComposition_BeforeAnyText_AllowsTheSelectionItBeganWith()
    {
        EditInputSession session = new();
        session.BeginComposition(new EditSelection(2, 3));

        Assert.True(session.KeepsComposition(new EditSelection(2, 3)));
        Assert.False(session.KeepsComposition(EditSelection.Caret(9)));
    }
}
