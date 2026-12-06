using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditHistoryTests
{
    private static readonly TimeSpan idleGap = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan shortPause = TimeSpan.FromMilliseconds(200);

    private readonly EditTestTimeProvider clock = new();

    [Fact]
    public void NewHistory_HasNothingToUndoOrRedo()
    {
        EditHistory history = CreateDriver(string.Empty).History;

        Assert.False(history.CanUndo);
        Assert.False(history.CanRedo);
        Assert.Null(history.Undo());
        Assert.Null(history.Redo());
        Assert.Equal(0, history.StoredCharacters);
    }

    [Fact]
    public void RecordTyping_QuickBurstAtCaret_CoalescesIntoOneStep()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);

        TypeQuickly(driver, "a", "ab", "abc");

        Assert.Equal(1, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal(string.Empty, driver.Text);
        Assert.False(driver.History.CanUndo);
    }

    [Fact]
    public void RecordTyping_AfterIdleGap_StartsNewStep()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.TypeAtEnd("a");

        clock.Advance(idleGap);
        driver.TypeAtEnd("ab");

        Assert.Equal(2, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal("a", driver.Text);
        driver.Undo();
        Assert.Equal(string.Empty, driver.Text);
    }

    [Fact]
    public void RecordTyping_JustBelowIdleGap_StillCoalesces()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.TypeAtEnd("a");

        clock.Advance(idleGap - TimeSpan.FromTicks(1));
        driver.TypeAtEnd("ab");

        Assert.Equal(1, driver.History.UndoCount);
    }

    [Fact]
    public void RecordTyping_SlowSteadyTyping_CoalescesBecauseGapIsMeasuredFromLastKeystroke()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);

        TypeQuickly(driver, "a", "ab", "abc", "abcd", "abcde", "abcdef");

        Assert.Equal(1, driver.History.UndoCount);
    }

    [Fact]
    public void RecordTyping_CaretJump_StartsNewStep()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        TypeQuickly(driver, "a", "ab", "abc");

        driver.Type("Xabc", 1);

        Assert.Equal(2, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal("abc", driver.Text);
    }

    [Fact]
    public void RecordTyping_BackspaceAfterTyping_ContinuesBurst()
    {
        EditHistoryDriver driver = CreateDriver("start ");
        TypeQuickly(driver, "start a", "start ab", "start abc");

        driver.Type("start ab", 8);

        Assert.Equal(1, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal("start ", driver.Text);
    }

    [Fact]
    public void RecordTyping_BackspacePastBurstStart_ContinuesBurstAndUndoesBoth()
    {
        EditHistoryDriver driver = CreateDriver("xy");
        driver.Type("xya", 3);
        driver.Type("xy", 2);

        driver.Type("x", 1);

        Assert.Equal(1, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal("xy", driver.Text);
    }

    [Fact]
    public void RecordTyping_TypingThenErasingIt_LeavesNothingToUndo()
    {
        EditHistoryDriver driver = CreateDriver("keep");
        driver.Type("keepX", 5);

        driver.Type("keep", 4);

        Assert.False(driver.History.CanUndo);
        Assert.Equal(0, driver.History.StoredCharacters);
    }

    [Fact]
    public void RecordTyping_RepeatedCharacters_ContinuesBurst()
    {
        EditHistoryDriver driver = CreateDriver("a");
        driver.History.UpdateSelection(EditSelection.Caret(0));
        driver.Type("aa", 1);

        driver.Type("aaa", 2);

        Assert.Equal(1, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal("a", driver.Text);
    }

    [Fact]
    public void RecordTyping_SameText_OnlyUpdatesSelection()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.TypeAtEnd("abc");

        driver.Type("abc", 1);

        Assert.Equal(1, driver.History.UndoCount);
        Assert.Equal(EditSelection.Caret(1), driver.History.Selection);
    }

    [Fact]
    public void RecordProgrammatic_IsDiscreteAndClosesBurst()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.TypeAtEnd("a");

        driver.Replace("A", EditSelection.Caret(1));
        driver.TypeAtEnd("Ab");

        Assert.Equal(3, driver.History.UndoCount);
        Assert.Equal(["A", "a", string.Empty], UndoAll(driver));
    }

    [Fact]
    public void RecordProgrammatic_NoChanges_AddsNoStepButClosesBurst()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.TypeAtEnd("ab");

        driver.Replace("ab", new EditSelection(0, 2));
        driver.TypeAtEnd("abc");

        Assert.Equal(2, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal("ab", driver.Text);
    }

    [Fact]
    public void RecordProgrammatic_SeveralChanges_UndoAndRedoRestoreExactly()
    {
        EditHistoryDriver driver = CreateDriver("one two three");
        EditChange[] changes = [new EditChange(0, "one", "1"), new EditChange(8, "three", "3!")];

        driver.Replace(changes, EditSelection.Caret(7));
        string edited = driver.Text;
        driver.Undo();
        string undone = driver.Text;
        driver.Redo();

        Assert.Equal("1 two 3!", edited);
        Assert.Equal("one two three", undone);
        Assert.Equal(edited, driver.Text);
    }

    [Fact]
    public void Undo_RestoresSelectionFromJustBeforeTheEdit()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.TypeAtEnd("abc");
        driver.History.UpdateSelection(new EditSelection(1, 1));

        driver.Replace("aXc", new EditSelection(1, 1));
        EditSelection? restored = driver.Undo();

        Assert.Equal("abc", driver.Text);
        Assert.Equal(new EditSelection(1, 1), restored);
    }

    [Fact]
    public void Redo_RestoresUndoneTextWithItsSelection()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.Replace("edited", new EditSelection(0, 6));
        driver.Undo();

        EditSelection? redone = driver.Redo();

        Assert.Equal("edited", driver.Text);
        Assert.Equal(new EditSelection(0, 6), redone);
        Assert.True(driver.History.CanUndo);
        Assert.False(driver.History.CanRedo);
    }

    [Fact]
    public void Undo_ThenNewEdit_ClearsRedo()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.Replace("one", EditSelection.Caret(3));
        driver.Replace("two", EditSelection.Caret(3));
        driver.Undo();

        driver.TypeAtEnd("one!");

        Assert.False(driver.History.CanRedo);
        Assert.Null(driver.History.Redo());
    }

    [Fact]
    public void Undo_ClosesBurst()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.TypeAtEnd("a");
        driver.Undo();

        driver.TypeAtEnd("b");

        Assert.Equal(1, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal(string.Empty, driver.Text);
    }

    [Fact]
    public void Redo_ClosesBurst()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.TypeAtEnd("a");
        driver.Undo();
        driver.Redo();

        driver.TypeAtEnd("ab");

        Assert.Equal(2, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal("a", driver.Text);
    }

    [Fact]
    public void UndoRedo_WalkTheWholeHistoryInOrder()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.Replace("1", EditSelection.Caret(1));
        driver.Replace("12", EditSelection.Caret(2));
        driver.Replace("123", EditSelection.Caret(3));

        string[] undone = UndoAll(driver);
        string[] redone = [Redo(driver), Redo(driver), Redo(driver)];

        Assert.Equal(["12", "1", string.Empty], undone);
        Assert.Equal(["1", "12", "123"], redone);
        Assert.Null(driver.Redo());
    }

    [Fact]
    public void RecordTyping_ReturnsTheChangeItFound()
    {
        EditHistoryDriver driver = CreateDriver("hello world");

        EditTextChange change = driver.History.RecordTyping(driver.Text, "hello, world", EditSelection.Caret(6));

        Assert.Equal(new EditTextChange(5, 0, 1), change);
    }

    [Fact]
    public void Clear_DropsAllStepsAndStoredText()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty);
        driver.Replace("one", EditSelection.Caret(3));
        driver.Replace("two", EditSelection.Caret(3));
        driver.Undo();

        driver.History.Clear();

        Assert.False(driver.History.CanUndo);
        Assert.False(driver.History.CanRedo);
        Assert.Equal(0, driver.History.StoredCharacters);
    }

    [Fact]
    public void StoredCharacters_CountsOnlyChangedText()
    {
        EditHistoryDriver driver = CreateDriver(new string('x', 10_000));

        driver.Replace("y" + driver.Text[1..], EditSelection.Caret(1));

        Assert.Equal(2, driver.History.StoredCharacters);
    }

    [Fact]
    public void MaxEntries_DropsOldestSteps()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty, new EditHistoryOptions(3, EditHistoryOptions.DefaultMaxTotalCharacters, idleGap));

        foreach (string text in new[] { "1", "12", "123", "1234", "12345" })
        {
            driver.Replace(text, EditSelection.Caret(text.Length));
        }

        Assert.Equal(3, driver.History.UndoCount);
        Assert.Equal(["1234", "123", "12"], UndoAll(driver));
    }

    [Fact]
    public void MaxTotalCharacters_DropsOldestSteps()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty, new EditHistoryOptions(EditHistoryOptions.DefaultMaxEntries, 10, idleGap));

        foreach (string text in new[] { "aaaa", "aaaabbbb", "aaaabbbbcccc", "aaaabbbbccccdddd" })
        {
            driver.Replace(text, EditSelection.Caret(text.Length));
        }

        Assert.Equal(2, driver.History.UndoCount);
        Assert.Equal(8, driver.History.StoredCharacters);
        Assert.Equal(["aaaabbbbcccc", "aaaabbbb"], UndoAll(driver));
    }

    [Fact]
    public void MaxTotalCharacters_StepLargerThanLimit_IsNotKept()
    {
        EditHistoryDriver driver = CreateDriver(string.Empty, new EditHistoryOptions(EditHistoryOptions.DefaultMaxEntries, 3, idleGap));
        driver.Replace("x", EditSelection.Caret(1));

        driver.Replace("x large text", EditSelection.Caret(0));

        Assert.Equal(0, driver.History.UndoCount);
        Assert.Equal(0, driver.History.StoredCharacters);
    }

    [Fact]
    public void Constructor_NonPositiveMaxEntries_Throws()
    {
        EditHistoryOptions options = new(0, EditHistoryOptions.DefaultMaxTotalCharacters, idleGap);

        Assert.Throws<ArgumentOutOfRangeException>(() => new EditHistory(options, clock));
    }

    [Fact]
    public void Constructor_NegativeIdleGap_Throws()
    {
        EditHistoryOptions options = new(EditHistoryOptions.DefaultMaxEntries, EditHistoryOptions.DefaultMaxTotalCharacters, TimeSpan.FromSeconds(-1));

        Assert.Throws<ArgumentOutOfRangeException>(() => new EditHistory(options, clock));
    }

    private static string[] UndoAll(EditHistoryDriver driver)
    {
        List<string> texts = [];
        while (driver.Undo() is not null)
        {
            texts.Add(driver.Text);
        }

        return [.. texts];
    }

    private static string Redo(EditHistoryDriver driver)
    {
        driver.Redo();
        return driver.Text;
    }

    private EditHistoryDriver CreateDriver(string text)
    {
        return CreateDriver(text, new EditHistoryOptions(EditHistoryOptions.DefaultMaxEntries, EditHistoryOptions.DefaultMaxTotalCharacters, idleGap));
    }

    private EditHistoryDriver CreateDriver(string text, EditHistoryOptions options)
    {
        EditHistory history = new(options, clock);
        history.UpdateSelection(EditSelection.Caret(text.Length));
        return new EditHistoryDriver(history, text);
    }

    private void TypeQuickly(EditHistoryDriver driver, params string[] texts)
    {
        foreach (string text in texts)
        {
            clock.Advance(shortPause);
            driver.TypeAtEnd(text);
        }
    }
}
