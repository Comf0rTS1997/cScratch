using cScratch.Core.Editing;
using cScratch.Core.Syntax;

namespace cScratch.Tests.Editing;

public sealed class EditSyntaxWindowTests
{
    private static readonly SyntaxSpan[] spans =
    [
        new SyntaxSpan(0, 4, SyntaxTokenType.Keyword),
        new SyntaxSpan(6, 3, SyntaxTokenType.Number),
        new SyntaxSpan(12, 8, SyntaxTokenType.String),
        new SyntaxSpan(25, 2, SyntaxTokenType.Comment)
    ];

    [Fact]
    public void Clip_KeepsOnlyPartsInsideWindow()
    {
        IReadOnlyList<SyntaxSpan> clipped = EditSyntaxWindow.Clip(spans, 0, new EditTextWindow(7, 15));

        Assert.Equal([new SyntaxSpan(7, 2, SyntaxTokenType.Number), new SyntaxSpan(12, 3, SyntaxTokenType.String)], clipped);
    }

    [Fact]
    public void Clip_ShiftsWindowLexedSpansIntoDocumentCoordinates()
    {
        IReadOnlyList<SyntaxSpan> clipped = EditSyntaxWindow.Clip(spans, 1_000, new EditTextWindow(1_000, 1_010));

        Assert.Equal([new SyntaxSpan(1_000, 4, SyntaxTokenType.Keyword), new SyntaxSpan(1_006, 3, SyntaxTokenType.Number)], clipped);
    }

    [Fact]
    public void Clip_WindowBetweenSpans_IsEmpty()
    {
        IReadOnlyList<SyntaxSpan> clipped = EditSyntaxWindow.Clip(spans, 0, new EditTextWindow(20, 25));

        Assert.Empty(clipped);
    }

    [Fact]
    public void Clip_WindowAfterAllSpans_IsEmpty()
    {
        IReadOnlyList<SyntaxSpan> clipped = EditSyntaxWindow.Clip(spans, 0, new EditTextWindow(40, 60));

        Assert.Empty(clipped);
    }

    [Fact]
    public void Clip_ManySpans_FindsWindowWithoutScanningFromStart()
    {
        SyntaxSpan[] many = Enumerable.Range(0, 100_000).Select(index => new SyntaxSpan(index * 10, 5, SyntaxTokenType.Number)).ToArray();

        IReadOnlyList<SyntaxSpan> clipped = EditSyntaxWindow.Clip(many, 0, new EditTextWindow(500_003, 500_022));

        Assert.Equal(
            [new SyntaxSpan(500_003, 2, SyntaxTokenType.Number), new SyntaxSpan(500_010, 5, SyntaxTokenType.Number), new SyntaxSpan(500_020, 2, SyntaxTokenType.Number)],
            clipped);
    }
}
