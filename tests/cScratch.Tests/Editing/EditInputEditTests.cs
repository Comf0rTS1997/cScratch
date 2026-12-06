using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditInputEditTests
{
    [Fact]
    public void CaretAfter_IsTheEndOfTheInsertedText()
    {
        EditInputEdit edit = new(4, 2, "abc");

        Assert.Equal(7, edit.CaretAfter);
    }

    [Theory]
    [InlineData(2, 3, 10, 2, 3)]
    [InlineData(8, 5, 10, 8, 2)]
    [InlineData(12, 1, 10, 10, 0)]
    [InlineData(-3, 5, 10, 0, 5)]
    [InlineData(0, -1, 10, 0, 0)]
    public void ClampTo_KeepsTheRangeInsideTheText(int start, int length, int textLength, int expectedStart, int expectedLength)
    {
        EditInputEdit clamped = new EditInputEdit(start, length, "x").ClampTo(textLength);

        Assert.Equal(new EditInputEdit(expectedStart, expectedLength, "x"), clamped);
    }
}
