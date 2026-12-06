using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditSyntaxLexWindowTests
{
    private const int NoCharacterCap = int.MaxValue / 2;

    // Ten lines "line0\n" .. "line9\n", each six characters long.
    private static readonly string tenLinesText = string.Concat(Enumerable.Range(0, 10).Select(line => $"line{line}\n"));

    [Fact]
    public void Around_AddsMarginLinesOnBothSides()
    {
        EditTextWindow window = EditSyntaxLexWindow.Around(CreateLines(tenLinesText), 26, 32, 2, NoCharacterCap);

        Assert.Equal(new EditTextWindow(12, 48), window);
    }

    [Fact]
    public void Around_ClampsMarginsToTheDocument()
    {
        EditTextWindow window = EditSyntaxLexWindow.Around(CreateLines(tenLinesText), 3, 57, 5, NoCharacterCap);

        Assert.Equal(new EditTextWindow(0, tenLinesText.Length), window);
    }

    [Fact]
    public void Around_CapsHugeLinesByCharacters()
    {
        EditLineTable oneHugeLine = CreateLines(new string('x', 1_000_000));

        EditTextWindow window = EditSyntaxLexWindow.Around(oneHugeLine, 500_000, 501_000, 3, 10_000);

        Assert.Equal(new EditTextWindow(490_000, 511_000), window);
    }

    [Fact]
    public void Around_PositionsBeyondText_AreClamped()
    {
        EditTextWindow window = EditSyntaxLexWindow.Around(CreateLines(tenLinesText), 200, 300, 0, NoCharacterCap);

        Assert.Equal(new EditTextWindow(60, 60), window);
    }

    [Fact]
    public void Around_EmptyDocument_IsEmpty()
    {
        EditTextWindow window = EditSyntaxLexWindow.Around(CreateLines(string.Empty), 0, 0, 40, 20_000);

        Assert.Equal(new EditTextWindow(0, 0), window);
    }

    [Fact]
    public void ExtendBefore_AddsWholeContextLines()
    {
        EditTextWindow extended = EditSyntaxLexWindow.ExtendBefore(CreateLines(tenLinesText), new EditTextWindow(30, 42), 2, NoCharacterCap);

        Assert.Equal(new EditTextWindow(18, 42), extended);
    }

    [Fact]
    public void ExtendBefore_CapsHugeLinesByCharacters()
    {
        EditLineTable oneHugeLine = CreateLines(new string('x', 1_000_000));

        EditTextWindow extended = EditSyntaxLexWindow.ExtendBefore(oneHugeLine, new EditTextWindow(500_000, 501_000), 200, 20_000);

        Assert.Equal(new EditTextWindow(480_000, 501_000), extended);
    }

    [Fact]
    public void ExtendBefore_ClampsToTheFirstLine()
    {
        EditTextWindow extended = EditSyntaxLexWindow.ExtendBefore(CreateLines(tenLinesText), new EditTextWindow(7, 20), 50, 20_000);

        Assert.Equal(new EditTextWindow(0, 20), extended);
    }

    [Fact]
    public void Around_FollowsEditsOfTheLineTable()
    {
        EditLineTable lines = CreateLines(tenLinesText);
        lines.Apply(0, 0, "extra\n");

        EditTextWindow window = EditSyntaxLexWindow.Around(lines, 32, 38, 1, NoCharacterCap);

        Assert.Equal(new EditTextWindow(24, 48), window);
    }

    private static EditLineTable CreateLines(string text)
    {
        EditLineTable lines = new();
        lines.Rebuild(text);
        return lines;
    }
}
