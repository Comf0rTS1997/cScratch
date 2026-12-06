using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditDropSourceTests
{
    private static readonly string marker = EditObjectMarker.Character.ToString();

    [Fact]
    public void Constructor_OriginLongerThanTheText_Throws()
    {
        Assert.Throws<ArgumentException>(() => new EditDropSource("abc", [], new EditSelection(0, 2)));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void IsOverOrigin_IncludesBothEdges(int position, bool expected)
    {
        EditDropSource source = new("bcd", [], new EditSelection(2, 3));

        Assert.Equal(expected, source.IsOverOrigin(position));
    }

    [Fact]
    public void IsOverOrigin_TextFromElsewhere_IsFalse()
    {
        Assert.False(EditDropSource.FromOutside("abc").IsOverOrigin(0));
    }

    [Fact]
    public void IsIntactIn_SameTextAtTheOrigin_IsTrue()
    {
        EditDocument document = CreateDocument("0123456789");
        EditDropSource source = new("234", [], new EditSelection(2, 3));

        Assert.True(source.IsIntactIn(document));
    }

    [Fact]
    public void IsIntactIn_DifferentTextAtTheOrigin_IsFalse()
    {
        EditDocument document = CreateDocument("0123456789");
        EditDropSource source = new("xyz", [], new EditSelection(2, 3));

        Assert.False(source.IsIntactIn(document));
    }

    [Fact]
    public void IsIntactIn_OriginBeyondTheText_IsFalse()
    {
        EditDocument document = CreateDocument("012");
        EditDropSource source = new("234", [], new EditSelection(2, 3));

        Assert.False(source.IsIntactIn(document));
    }

    [Fact]
    public void IsIntactIn_TextFromElsewhere_IsFalse()
    {
        Assert.False(EditDropSource.FromOutside("012").IsIntactIn(CreateDocument("012")));
    }

    [Fact]
    public void PlainText_NormalizesLineBreaksAndStripsMarkers()
    {
        EditDropSource source = EditDropSource.FromOutside("a\r\nb" + marker + "c");

        Assert.Equal("a\nbc", source.PlainText);
    }

    private static EditDocument CreateDocument(string text)
    {
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, TimeProvider.System));
        document.Reset(text);
        return document;
    }
}
