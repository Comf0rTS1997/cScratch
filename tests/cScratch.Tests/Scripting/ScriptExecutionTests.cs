using cScratch.Core.Scripting;

namespace cScratch.Tests.Scripting;

public sealed class ScriptExecutionTests
{
    private const string FullText = "ab";
    private const string Emoji = "\U0001F600";

    private readonly List<ScriptMessage> messages = [];

    [Fact]
    public void Text_WithoutSelection_ReadsAndWritesFullText()
    {
        ScriptExecution execution = Create(null, 0);

        execution.Text = "changed";

        Assert.False(execution.IsSelection);
        Assert.Equal("changed", execution.FullText);
        Assert.Null(execution.Selection);
    }

    [Fact]
    public void Text_WithSelection_ReadsAndWritesSelectionOnly()
    {
        ScriptExecution execution = Create("b", null);

        string? before = execution.Text;
        execution.Text = "B";

        Assert.True(execution.IsSelection);
        Assert.Equal("b", before);
        Assert.Equal("B", execution.Selection);
        Assert.Equal(FullText, execution.FullText);
    }

    [Fact]
    public void IsSelection_StaysTrueWhenSelectionIsCleared()
    {
        ScriptExecution execution = Create("b", null);

        execution.Selection = null;

        Assert.True(execution.IsSelection);
        Assert.Null(execution.Text);
    }

    [Fact]
    public void Insert_MultipleCallsAtCaret_InsertSequentially()
    {
        ScriptExecution execution = Create(null, 1);

        execution.Insert("1");
        execution.Insert("2");
        execution.Insert("3");

        Assert.Equal("a123b", execution.FullText);
    }

    [Fact]
    public void Insert_IntoEmptyText_ProducesDocumentedExample()
    {
        ScriptExecution execution = new(null, string.Empty, 0, messages.Add);

        execution.Insert("1");
        execution.Insert("2");
        execution.Insert("3");

        Assert.Equal("123", execution.FullText);
    }

    [Fact]
    public void Insert_OffsetCountsUtf16Units()
    {
        ScriptExecution execution = Create(null, 1);

        execution.Insert(Emoji);
        execution.Insert("x");

        Assert.Equal("a" + Emoji + "xb", execution.FullText);
    }

    [Fact]
    public void Insert_WithSelection_ReplacesSelection()
    {
        ScriptExecution execution = Create("b", null);

        execution.Insert("1");
        execution.Insert("2");

        Assert.Equal("2", execution.Selection);
        Assert.Equal(FullText, execution.FullText);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void Insert_IndexOutOfRange_ReplacesFullText(int caretIndex)
    {
        ScriptExecution execution = Create(null, caretIndex);

        execution.Insert("new");

        Assert.Equal("new", execution.FullText);
    }

    [Fact]
    public void Insert_WithoutIndex_ReplacesFullText()
    {
        ScriptExecution execution = Create(null, null);

        execution.Insert("new");

        Assert.Equal("new", execution.FullText);
    }

    [Fact]
    public void Insert_AfterFullTextWasShortened_AppendsAtEnd()
    {
        ScriptExecution execution = Create(null, 1);
        execution.Insert("123");

        execution.FullText = "zz";
        execution.Insert("x");

        Assert.Equal("zzx", execution.FullText);
    }

    [Fact]
    public void PostInfoAndPostError_ForwardTextAsGiven()
    {
        ScriptExecution execution = Create(null, 0);

        execution.PostInfo("3 lines");
        execution.PostError("Invalid JSON");

        Assert.Equal(
            [new ScriptMessage(ScriptMessageKind.Info, "3 lines"), new ScriptMessage(ScriptMessageKind.Error, "Invalid JSON")],
            messages);
    }

    private ScriptExecution Create(string? selection, int? insertIndex)
    {
        return new ScriptExecution(selection, FullText, insertIndex, messages.Add);
    }
}
