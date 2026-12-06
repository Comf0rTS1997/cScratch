using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditAutomationTextTests
{
    private const int SeamNearTheFirstChunk = 65_535;
    private const int LargeLength = 70_000;
    private const string Needle = "xyz";
    private const string Smiley = "\U0001F600";

    [Fact]
    public void Read_NoLimit_GivesTheWholeRange()
    {
        EditDocument document = CreateDocument("hello world");

        Assert.Equal("lo wo", EditAutomationText.Read(document, new EditAutomationRange(3, 8), EditAutomationText.NoLimit));
    }

    [Theory]
    [InlineData(3, "hel")]
    [InlineData(0, "")]
    [InlineData(5, "hello")]
    [InlineData(50, "hello")]
    public void Read_MaxLength_CutsTheText(int maxLength, string expected)
    {
        EditDocument document = CreateDocument("hello");

        Assert.Equal(expected, EditAutomationText.Read(document, new EditAutomationRange(0, 5), maxLength));
    }

    [Fact]
    public void Read_CutInsideASurrogatePair_DropsTheHalf()
    {
        EditDocument document = CreateDocument("a" + Smiley + "b");

        Assert.Equal("a", EditAutomationText.Read(document, new EditAutomationRange(0, 4), 2));
        Assert.Equal("a" + Smiley, EditAutomationText.Read(document, new EditAutomationRange(0, 4), 3));
    }

    [Fact]
    public void Read_RangePastTheEnd_IsClamped()
    {
        EditDocument document = CreateDocument("hello");

        Assert.Equal("lo", EditAutomationText.Read(document, new EditAutomationRange(3, 99), EditAutomationText.NoLimit));
        Assert.Equal(string.Empty, EditAutomationText.Read(document, new EditAutomationRange(9, 99), EditAutomationText.NoLimit));
    }

    [Fact]
    public void Read_EmptyDocument_IsEmpty()
    {
        EditDocument document = CreateDocument(string.Empty);

        Assert.Equal(string.Empty, EditAutomationText.Read(document, new EditAutomationRange(0, 0), EditAutomationText.NoLimit));
    }

    [Fact]
    public void Read_LimitBelowNoLimit_Throws()
    {
        EditDocument document = CreateDocument("hello");

        Assert.Throws<ArgumentOutOfRangeException>(() => EditAutomationText.Read(document, new EditAutomationRange(0, 5), -2));
    }

    [Fact]
    public void Find_Forward_GivesTheFirstMatchInsideTheRange()
    {
        EditDocument document = CreateDocument("one two one two");

        Assert.Equal(new EditAutomationRange(8, 11), EditAutomationText.Find(document, new EditAutomationRange(1, 15), "one", false, false));
        Assert.Equal(new EditAutomationRange(0, 3), EditAutomationText.Find(document, new EditAutomationRange(0, 15), "one", false, false));
    }

    [Fact]
    public void Find_Backward_GivesTheLastMatchInsideTheRange()
    {
        EditDocument document = CreateDocument("one two one two");

        Assert.Equal(new EditAutomationRange(8, 11), EditAutomationText.Find(document, new EditAutomationRange(0, 15), "one", true, false));
        Assert.Equal(new EditAutomationRange(0, 3), EditAutomationText.Find(document, new EditAutomationRange(0, 10), "one", true, false));
    }

    [Fact]
    public void Find_MatchReachingOutsideTheRange_IsNotFound()
    {
        EditDocument document = CreateDocument("one two");

        Assert.Null(EditAutomationText.Find(document, new EditAutomationRange(0, 2), "one", false, false));
        Assert.Null(EditAutomationText.Find(document, new EditAutomationRange(1, 7), "one", false, false));
        Assert.Equal(new EditAutomationRange(0, 3), EditAutomationText.Find(document, new EditAutomationRange(0, 7), "one", false, false));
    }

    [Fact]
    public void Find_IgnoreCase_MatchesOtherCases()
    {
        EditDocument document = CreateDocument("Hello HELLO");

        Assert.Null(EditAutomationText.Find(document, new EditAutomationRange(0, 11), "hello", false, false));
        Assert.Equal(new EditAutomationRange(0, 5), EditAutomationText.Find(document, new EditAutomationRange(0, 11), "hello", false, true));
        Assert.Equal(new EditAutomationRange(6, 11), EditAutomationText.Find(document, new EditAutomationRange(0, 11), "hello", true, true));
    }

    [Fact]
    public void Find_EmptyText_Throws()
    {
        EditDocument document = CreateDocument("abc");

        Assert.Throws<ArgumentException>(() => EditAutomationText.Find(document, new EditAutomationRange(0, 3), string.Empty, false, false));
    }

    [Fact]
    public void Find_TextLongerThanTheRange_IsNotFound()
    {
        EditDocument document = CreateDocument("abc");

        Assert.Null(EditAutomationText.Find(document, new EditAutomationRange(0, 3), "abcd", false, false));
    }

    [Theory]
    [InlineData(SeamNearTheFirstChunk - 1)]
    [InlineData(SeamNearTheFirstChunk)]
    [InlineData(SeamNearTheFirstChunk + 1)]
    [InlineData(SeamNearTheFirstChunk + 2)]
    public void Find_Forward_SeesAMatchAcrossTheSeamBetweenChunks(int matchStart)
    {
        EditDocument document = CreateDocument(CreateLargeText(matchStart));

        Assert.Equal(new EditAutomationRange(matchStart, matchStart + Needle.Length), EditAutomationText.Find(document, new EditAutomationRange(0, LargeLength), Needle, false, false));
    }

    [Theory]
    [InlineData(4_460)]
    [InlineData(4_461)]
    [InlineData(4_462)]
    [InlineData(4_463)]
    public void Find_Backward_SeesAMatchAcrossTheSeamBetweenChunks(int matchStart)
    {
        EditDocument document = CreateDocument(CreateLargeText(matchStart));

        Assert.Equal(new EditAutomationRange(matchStart, matchStart + Needle.Length), EditAutomationText.Find(document, new EditAutomationRange(0, LargeLength), Needle, true, false));
    }

    [Fact]
    public void Find_LargeRangeWithoutAMatch_IsNotFound()
    {
        EditDocument document = CreateDocument(new string('a', LargeLength));

        Assert.Null(EditAutomationText.Find(document, new EditAutomationRange(0, LargeLength), Needle, false, true));
        Assert.Null(EditAutomationText.Find(document, new EditAutomationRange(0, LargeLength), Needle, true, true));
    }

    private static string CreateLargeText(int matchStart)
    {
        return new string('a', matchStart) + Needle + new string('a', LargeLength - matchStart - Needle.Length);
    }

    private static EditDocument CreateDocument(string text)
    {
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, TimeProvider.System));
        document.Reset(text);
        return document;
    }
}
