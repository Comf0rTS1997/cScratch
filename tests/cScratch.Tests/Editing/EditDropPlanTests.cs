using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditDropPlanTests
{
    private const string Digits = "0123456789";
    private static readonly string marker = EditObjectMarker.Character.ToString();

    [Fact]
    public void Create_MoveForward_RemovesAndInsertsInAscendingOrder()
    {
        EditDropSource source = InsideSource(Digits, 2, 3);

        EditDropPlan plan = EditDropPlan.Create(Digits.Length, source, 7, EditDropEffect.Move);

        Assert.Equal(2, plan.Changes.Count);
        Assert.Equal(new EditChange(2, "234", string.Empty), plan.Changes[0]);
        Assert.Equal(new EditChange(7, string.Empty, "234"), plan.Changes[1]);
        Assert.Equal("0156234789", EditChangeSet.Apply(Digits, plan.Changes));
        Assert.Equal(new EditSelection(4, 3), plan.SelectionAfter);
    }

    [Fact]
    public void Create_MoveBackward_InsertsBeforeTheRemoval()
    {
        EditDropSource source = InsideSource(Digits, 5, 2);

        EditDropPlan plan = EditDropPlan.Create(Digits.Length, source, 1, EditDropEffect.Move);

        Assert.Equal(new EditChange(1, string.Empty, "56"), plan.Changes[0]);
        Assert.Equal(new EditChange(5, "56", string.Empty), plan.Changes[1]);
        Assert.Equal("0561234789", EditChangeSet.Apply(Digits, plan.Changes));
        Assert.Equal(new EditSelection(1, 2), plan.SelectionAfter);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Create_DropInsideTheDraggedRangeOrOnItsEdges_ChangesNothing(int position)
    {
        EditDropSource source = InsideSource(Digits, 2, 3);

        Assert.True(EditDropPlan.Create(Digits.Length, source, position, EditDropEffect.Move).IsEmpty);
        Assert.True(EditDropPlan.Create(Digits.Length, source, position, EditDropEffect.Copy).IsEmpty);
    }

    [Fact]
    public void Create_CopyInsideTheEditor_OnlyInserts()
    {
        EditDropSource source = InsideSource(Digits, 2, 3);

        EditDropPlan plan = EditDropPlan.Create(Digits.Length, source, 8, EditDropEffect.Copy);

        Assert.Equal(new[] { new EditChange(8, string.Empty, "234") }, plan.Changes);
        Assert.Equal("0123456723489", EditChangeSet.Apply(Digits, plan.Changes));
        Assert.Equal(new EditSelection(8, 3), plan.SelectionAfter);
    }

    [Fact]
    public void Create_CopyBeforeTheOrigin_SelectsTheCopyAtTheDropPosition()
    {
        EditDropSource source = InsideSource(Digits, 5, 2);

        EditDropPlan plan = EditDropPlan.Create(Digits.Length, source, 0, EditDropEffect.Copy);

        Assert.Equal("560123456789", EditChangeSet.Apply(Digits, plan.Changes));
        Assert.Equal(new EditSelection(0, 2), plan.SelectionAfter);
    }

    [Fact]
    public void Create_TextFromElsewhere_InsertsAndSelectsIt()
    {
        EditDropPlan plan = EditDropPlan.Create(Digits.Length, EditDropSource.FromOutside("xy"), 4, EditDropEffect.Copy);

        Assert.Equal("0123xy456789", EditChangeSet.Apply(Digits, plan.Changes));
        Assert.Equal(new EditSelection(4, 2), plan.SelectionAfter);
    }

    [Fact]
    public void Create_TextFromElsewhereWithMoveEffect_OnlyInserts()
    {
        EditDropPlan plan = EditDropPlan.Create(Digits.Length, EditDropSource.FromOutside("xy"), 0, EditDropEffect.Move);

        Assert.Single(plan.Changes);
        Assert.Equal("xy0123456789", EditChangeSet.Apply(Digits, plan.Changes));
    }

    [Fact]
    public void Create_DropAtTheEndOfTheText_Appends()
    {
        EditDropPlan plan = EditDropPlan.Create(Digits.Length, EditDropSource.FromOutside("xy"), Digits.Length, EditDropEffect.Copy);

        Assert.Equal("0123456789xy", EditChangeSet.Apply(Digits, plan.Changes));
        Assert.Equal(new EditSelection(Digits.Length, 2), plan.SelectionAfter);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(99, 10)]
    public void Create_PositionOutsideTheText_IsClamped(int position, int expectedOffset)
    {
        EditDropPlan plan = EditDropPlan.Create(Digits.Length, EditDropSource.FromOutside("x"), position, EditDropEffect.Copy);

        Assert.Equal(expectedOffset, plan.Changes[0].Offset);
    }

    [Fact]
    public void Create_TextFromElsewhere_NormalizesLineBreaks()
    {
        EditDropPlan plan = EditDropPlan.Create(Digits.Length, EditDropSource.FromOutside("a\r\nb\rc"), 0, EditDropEffect.Copy);

        Assert.Equal("a\nb\nc", plan.Changes[0].InsertedText);
        Assert.Equal(new EditSelection(0, 5), plan.SelectionAfter);
    }

    [Fact]
    public void Create_TextFromElsewhere_DropsObjectMarkers()
    {
        EditDropPlan plan = EditDropPlan.Create(Digits.Length, EditDropSource.FromOutside("a" + marker + "b"), 0, EditDropEffect.Copy);

        Assert.Equal("ab", plan.Changes[0].InsertedText);
    }

    [Fact]
    public void Create_OnlyMarkersFromElsewhere_ChangesNothing()
    {
        EditDropPlan plan = EditDropPlan.Create(Digits.Length, EditDropSource.FromOutside(marker + marker), 0, EditDropEffect.Copy);

        Assert.True(plan.IsEmpty);
    }

    [Fact]
    public void Create_CopyInsideTheEditor_DoesNotCarryObjectMarkers()
    {
        string text = "a" + marker + "bcd";
        EditDropSource source = InsideSource(text, 0, 3);

        EditDropPlan plan = EditDropPlan.Create(text.Length, source, 5, EditDropEffect.Copy);

        Assert.Equal("ab", plan.Changes[0].InsertedText);
        Assert.Empty(plan.Changes[0].InsertedAttachments);
    }

    [Fact]
    public void Create_NoEffect_ChangesNothing()
    {
        EditDropPlan plan = EditDropPlan.Create(Digits.Length, EditDropSource.FromOutside("xy"), 4, EditDropEffect.None);

        Assert.True(plan.IsEmpty);
    }

    [Fact]
    public void Create_MoveOfASurrogatePair_KeepsThePairWhole()
    {
        const string text = "ab\U0001F600cd";
        EditDropSource source = InsideSource(text, 2, 2);

        EditDropPlan plan = EditDropPlan.Create(text.Length, source, 6, EditDropEffect.Move);

        Assert.Equal("abcd\U0001F600", EditChangeSet.Apply(text, plan.Changes));
        Assert.Equal(new EditSelection(4, 2), plan.SelectionAfter);
    }

    [Fact]
    public void Create_MoveOfAnObject_CarriesItsPayloadToTheNewPlace()
    {
        EditTestPayload payload = EditTestPayload.Light("image");
        EditImageIndex index = new();
        EditDocument document = CreateDocument("abcd", index);
        document.ApplyProgrammatic([new EditChange(1, string.Empty, marker, [], [new EditAttachment(0, payload)])], EditSelection.Caret(2));
        EditDropSource source = new(marker, [new EditAttachment(0, payload)], new EditSelection(1, 1));

        EditDropPlan plan = EditDropPlan.Create(document.Length, source, 5, EditDropEffect.Move);
        document.ApplyProgrammatic(plan.Changes, plan.SelectionAfter);

        Assert.Equal("abcd" + marker, document.GetText());
        Assert.Equal(1, index.Count);
        Assert.Equal(4, index.GetPosition(0));
        Assert.Same(payload, index.GetPayload(0));
    }

    [Fact]
    public void Create_MoveBackwardOfAnObject_CarriesItsPayloadToTheNewPlace()
    {
        EditTestPayload payload = EditTestPayload.Light("image");
        EditImageIndex index = new();
        EditDocument document = CreateDocument("abcd", index);
        document.ApplyProgrammatic([new EditChange(3, string.Empty, marker, [], [new EditAttachment(0, payload)])], EditSelection.Caret(4));
        EditDropSource source = new(marker, [new EditAttachment(0, payload)], new EditSelection(3, 1));

        EditDropPlan plan = EditDropPlan.Create(document.Length, source, 0, EditDropEffect.Move);
        document.ApplyProgrammatic(plan.Changes, plan.SelectionAfter);

        Assert.Equal(marker + "abcd", document.GetText());
        Assert.Equal(0, index.GetPosition(0));
        Assert.Same(payload, index.GetPayload(0));
    }

    [Fact]
    public void Create_MoveApplied_UndoesAsOneStep()
    {
        EditDocument document = CreateDocument(Digits, new EditImageIndex());
        EditDropSource source = InsideSource(Digits, 2, 3);
        EditDropPlan plan = EditDropPlan.Create(document.Length, source, 7, EditDropEffect.Move);

        document.ApplyProgrammatic(plan.Changes, plan.SelectionAfter);
        document.Undo();

        Assert.Equal(Digits, document.GetText());
    }

    [Fact]
    public void CreateRemoval_RemovesTheOriginAndPlacesTheCaretThere()
    {
        EditDropSource source = InsideSource(Digits, 2, 3);

        EditDropPlan plan = EditDropPlan.CreateRemoval(source);

        Assert.Equal(new[] { new EditChange(2, "234", string.Empty) }, plan.Changes);
        Assert.Equal("0156789", EditChangeSet.Apply(Digits, plan.Changes));
        Assert.Equal(EditSelection.Caret(2), plan.SelectionAfter);
    }

    [Fact]
    public void CreateRemoval_TextFromElsewhere_ChangesNothing()
    {
        Assert.True(EditDropPlan.CreateRemoval(EditDropSource.FromOutside("xy")).IsEmpty);
    }

    private static EditDropSource InsideSource(string text, int start, int length)
    {
        return new EditDropSource(text.Substring(start, length), [], new EditSelection(start, length));
    }

    private static EditDocument CreateDocument(string text, EditImageIndex index)
    {
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, TimeProvider.System))
        {
            Binder = new EditImageBinder(index),
        };
        document.Reset(text);
        return document;
    }
}
