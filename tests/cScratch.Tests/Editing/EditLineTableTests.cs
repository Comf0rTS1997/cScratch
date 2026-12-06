using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditLineTableTests
{
    [Fact]
    public void Rebuild_FindsEveryLineStart()
    {
        EditLineTable table = new();

        table.Rebuild("a\nbc\n");

        Assert.Equal(3, table.LineCount);
        Assert.Equal(0, table.GetLineStart(0));
        Assert.Equal(2, table.GetLineStart(1));
        Assert.Equal(5, table.GetLineStart(2));
        Assert.Equal(1, table.GetLineLength(0));
        Assert.Equal(0, table.GetLineLength(2));
    }

    [Fact]
    public void Apply_TypingWithoutLineFeed_ShiftsLaterLines()
    {
        EditLineTable table = new();
        table.Rebuild("ab\ncd\nef");

        EditLineChange change = table.Apply(1, 0, "XY");

        Assert.Equal(new EditLineChange(0, 1, 1), change);
        Assert.Equal(5, table.GetLineStart(1));
        Assert.Equal(8, table.GetLineStart(2));
    }

    [Fact]
    public void Apply_InsertingLineFeed_AddsALine()
    {
        EditLineTable table = new();
        table.Rebuild("abcd");

        EditLineChange change = table.Apply(2, 0, "\n");

        Assert.Equal(new EditLineChange(0, 1, 2), change);
        Assert.Equal(2, table.LineCount);
        Assert.Equal(3, table.GetLineStart(1));
    }

    [Fact]
    public void Apply_RemovingLineFeed_MergesLines()
    {
        EditLineTable table = new();
        table.Rebuild("ab\ncd");

        EditLineChange change = table.Apply(2, 1, string.Empty);

        Assert.Equal(new EditLineChange(0, 2, 1), change);
        Assert.Equal(1, table.LineCount);
    }

    [Fact]
    public void Apply_RemovingTheLineFeedBeforeTheCaret_MergesWithTheLineBefore()
    {
        EditLineTable table = new();
        table.Rebuild("ab\ncd\nef");

        table.Apply(2, 1, string.Empty);

        Assert.Equal(2, table.LineCount);
        Assert.Equal(5, table.GetLineStart(1));
    }

    [Fact]
    public void Apply_RandomEdits_MatchARebuild()
    {
        Random random = new(3);
        string model = "one\ntwo\n\nthree four\nfive";
        EditLineTable table = new();
        table.Rebuild(model);

        for (int step = 0; step < 400; step++)
        {
            int start = random.Next(model.Length + 1);
            int length = random.Next(Math.Min(8, model.Length - start) + 1);
            string inserted = random.Next(3) == 0 ? "\n\nx" : random.Next(2) == 0 ? "y" : string.Empty;
            table.Apply(start, length, inserted);
            model = model[..start] + inserted + model[(start + length)..];
            EditLineTable expected = new();
            expected.Rebuild(model);

            Assert.Equal(expected.LineCount, table.LineCount);
            for (int line = 0; line < expected.LineCount; line++)
            {
                Assert.Equal(expected.GetLineStart(line), table.GetLineStart(line));
            }
        }
    }

    [Fact]
    public void GetLineOfPosition_ClampsOutsideTheText()
    {
        EditLineTable table = new();
        table.Rebuild("a\nb");

        Assert.Equal(0, table.GetLineOfPosition(-5));
        Assert.Equal(1, table.GetLineOfPosition(99));
        Assert.Equal(1, table.GetLineOfPosition(2));
    }
}
