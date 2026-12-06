using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditLineBreaksTests
{
    [Theory]
    [InlineData("a\r\nb", "a\nb")]
    [InlineData("a\rb", "a\nb")]
    [InlineData("a\r\r\nb", "a\n\nb")]
    [InlineData("a\n\rb", "a\n\nb")]
    [InlineData("\r\n\r\n", "\n\n")]
    [InlineData("", "")]
    public void Normalize_ConvertsAllBreaksToLineFeed(string input, string expected)
    {
        string normalized = EditLineBreaks.Normalize(input);

        Assert.Equal(expected, normalized);
    }

    [Fact]
    public void Normalize_WithoutCarriageReturn_ReturnsSameInstance()
    {
        string text = "a\nb\tc";

        string normalized = EditLineBreaks.Normalize(text);

        Assert.Same(text, normalized);
    }
}
