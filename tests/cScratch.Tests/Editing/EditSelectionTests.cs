using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditSelectionTests
{
    [Fact]
    public void Caret_IsEmptyAtPosition()
    {
        EditSelection caret = EditSelection.Caret(4);

        Assert.True(caret.IsEmpty);
        Assert.Equal(4, caret.Start);
        Assert.Equal(4, caret.End);
    }

    [Theory]
    [InlineData(2, 3, 10, 2, 3)]
    [InlineData(8, 5, 10, 8, 2)]
    [InlineData(12, 1, 10, 10, 0)]
    [InlineData(-3, 5, 10, 0, 2)]
    [InlineData(0, 0, 0, 0, 0)]
    public void ClampTo_KeepsSelectionInsideText(int start, int length, int textLength, int expectedStart, int expectedLength)
    {
        EditSelection clamped = new EditSelection(start, length).ClampTo(textLength);

        Assert.Equal(new EditSelection(expectedStart, expectedLength), clamped);
    }
}
