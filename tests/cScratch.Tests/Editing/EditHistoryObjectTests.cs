using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditHistoryObjectTests
{
    private const string Marker = "\uFFFC";

    private static readonly TimeSpan idleGap = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan shortPause = TimeSpan.FromMilliseconds(200);

    private readonly EditTestTimeProvider clock = new();
    private readonly EditTestPayload picture = EditTestPayload.Light("picture");

    [Fact]
    public void Undo_InsertedObject_RemovesItAndRedoBringsBackTheSamePayload()
    {
        EditObjectDriver driver = CreateDriver("ab");
        driver.InsertObject(1, 0, picture);

        driver.Undo();
        string undone = driver.Text;
        int undoneCount = driver.Payloads.Length;
        driver.Redo();

        Assert.Equal("ab", undone);
        Assert.Equal(0, undoneCount);
        Assert.Equal("a" + Marker + "b", driver.Text);
        Assert.Same(picture, driver.Payloads.Single());
    }

    [Fact]
    public void Undo_DeletedObject_BringsBackThePayloadAtItsPlace()
    {
        EditObjectDriver driver = CreateDriver("ab");
        driver.InsertObject(1, 0, picture);
        clock.Advance(idleGap);
        driver.Type("ab", 1);

        driver.Undo();

        Assert.Equal("a" + Marker + "b", driver.Text);
        Assert.Same(picture, driver.Payloads.Single());
        Assert.Equal(1, driver.Objects.Single().Position);
    }

    [Fact]
    public void Redo_DeletedObject_RemovesItAgain()
    {
        EditObjectDriver driver = CreateDriver("ab");
        driver.InsertObject(1, 0, picture);
        clock.Advance(idleGap);
        driver.Type("ab", 1);
        driver.Undo();

        driver.Redo();

        Assert.Equal("ab", driver.Text);
        Assert.Empty(driver.Payloads);
    }

    [Fact]
    public void Undo_SelectionReplacedByObject_RestoresTheSelectedText()
    {
        EditObjectDriver driver = CreateDriver("hello world");

        driver.InsertObject(6, 5, picture);
        driver.Undo();

        Assert.Equal("hello world", driver.Text);
        Assert.Empty(driver.Payloads);
    }

    [Fact]
    public void Undo_SeveralObjectsDeletedByOneEdit_BringsEveryPayloadBackInOrder()
    {
        EditTestPayload other = EditTestPayload.Light("other");
        EditObjectDriver driver = CreateDriver("xyz");
        driver.InsertObject(1, 0, picture);
        clock.Advance(idleGap);
        driver.InsertObject(3, 0, other);
        clock.Advance(idleGap);
        driver.Type("xz", 1);

        driver.Undo();

        Assert.Equal("x" + Marker + "y" + Marker + "z", driver.Text);
        Assert.Same(picture, driver.Payloads[0]);
        Assert.Same(other, driver.Payloads[1]);
    }

    [Fact]
    public void RecordTyping_AfterAnObjectWasDeleted_DoesNotMergeIntoThatStep()
    {
        EditObjectDriver driver = CreateDriver("ab");
        driver.InsertObject(1, 0, picture);
        clock.Advance(idleGap);
        driver.Type("ab", 1);
        int stepsBefore = driver.History.UndoCount;

        clock.Advance(shortPause);
        driver.Type("aXb", 2);

        Assert.Equal(stepsBefore + 1, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal("ab", driver.Text);
        driver.Undo();
        Assert.Equal("a" + Marker + "b", driver.Text);
        Assert.Same(picture, driver.Payloads.Single());
    }

    [Fact]
    public void StoredCharacters_CountsThePayloadWeightOfEachStep()
    {
        EditObjectDriver driver = CreateDriver("ab");

        driver.InsertObject(1, 0, new EditTestPayload("heavy", 100));

        Assert.Equal(1 + 100, driver.History.StoredCharacters);
    }

    [Fact]
    public void MaxTotalCharacters_StepWithAPayloadHeavierThanTheLimit_IsNotKept()
    {
        EditHistory history = new(new EditHistoryOptions(EditHistoryOptions.DefaultMaxEntries, 50, idleGap), clock);
        EditObjectDriver driver = new(history, "ab");

        driver.InsertObject(1, 0, new EditTestPayload("huge", 1_000));

        Assert.False(history.CanUndo);
        Assert.Equal(0, history.StoredCharacters);
    }

    private EditObjectDriver CreateDriver(string text)
    {
        EditHistory history = new(new EditHistoryOptions(EditHistoryOptions.DefaultMaxEntries, EditHistoryOptions.DefaultMaxTotalCharacters, idleGap), clock);
        history.UpdateSelection(EditSelection.Caret(text.Length));
        return new EditObjectDriver(history, text);
    }
}
