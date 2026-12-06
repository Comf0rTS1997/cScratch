using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditBufferTests
{
    [Fact]
    public void Constructor_HoldsTheText()
    {
        EditBuffer buffer = new("hello");

        Assert.Equal(5, buffer.Length);
        Assert.Equal("hello", buffer.ToString());
        Assert.Equal('e', buffer.CharAt(1));
    }

    [Fact]
    public void Replace_InsertInMiddle_SplitsTheText()
    {
        EditBuffer buffer = new("helo");

        buffer.Replace(2, 0, "l");

        Assert.Equal("hello", buffer.ToString());
    }

    [Fact]
    public void Replace_RemoveAndInsert_ReplacesTheRange()
    {
        EditBuffer buffer = new("hello world");

        buffer.Replace(6, 5, "there");

        Assert.Equal("hello there", buffer.ToString());
        Assert.Equal(11, buffer.Length);
    }

    [Fact]
    public void Replace_TypingAtTheEnd_KeepsASinglePiecePerBurst()
    {
        EditBuffer buffer = new("ab");
        buffer.Replace(2, 0, "c");
        int piecesAfterFirst = buffer.PieceCount;

        for (int index = 0; index < 100; index++)
        {
            buffer.Replace(buffer.Length, 0, "x");
        }

        Assert.Equal(piecesAfterFirst, buffer.PieceCount);
        Assert.Equal("abc" + new string('x', 100), buffer.ToString());
    }

    [Fact]
    public void Replace_ManyScatteredEdits_FlattensAndStaysCorrect()
    {
        string text = new('a', 5000);
        EditBuffer buffer = new(text);
        System.Text.StringBuilder expected = new(text);
        Random random = new(7);

        for (int step = 0; step < 2000; step++)
        {
            int position = random.Next(expected.Length + 1);
            buffer.Replace(position, 0, "b");
            expected.Insert(position, 'b');
        }

        Assert.True(buffer.PieceCount <= EditBuffer.MaxPieces);
        Assert.Equal(expected.ToString(), buffer.ToString());
    }

    [Fact]
    public void Replace_RandomEdits_MatchAStringModel()
    {
        Random random = new(11);
        string model = "start of the text\nwith lines\n";
        EditBuffer buffer = new(model);

        for (int step = 0; step < 500; step++)
        {
            int start = random.Next(model.Length + 1);
            int length = random.Next(Math.Min(6, model.Length - start) + 1);
            string inserted = new string('x', random.Next(4)) + (random.Next(5) == 0 ? "\n" : string.Empty);
            buffer.Replace(start, length, inserted);
            model = model[..start] + inserted + model[(start + length)..];
        }

        Assert.Equal(model, buffer.ToString());
        Assert.Equal(model.Length, buffer.Length);
    }

    [Fact]
    public void GetText_AcrossPieces_ReturnsTheRange()
    {
        EditBuffer buffer = new("0123456789");
        buffer.Replace(5, 0, "ab");
        buffer.Replace(2, 1, "X");

        Assert.Equal("01X34ab56789", buffer.ToString());
        Assert.Equal("X34ab5", buffer.GetText(2, 6));
    }

    [Fact]
    public void Apply_SeveralChanges_AppliesThemAgainstTheOldCoordinates()
    {
        EditBuffer buffer = new("one two three");

        buffer.Apply([new EditChange(0, "one", "1"), new EditChange(8, "three", "3")]);

        Assert.Equal("1 two 3", buffer.ToString());
    }

    [Fact]
    public void Apply_MoreChangesThanThePiecewiseLimit_RebuildsTheText()
    {
        string text = string.Concat(Enumerable.Repeat("ab ", 50));
        EditBuffer buffer = new(text);
        List<EditChange> changes = [];
        for (int index = 0; index < 50; index++)
        {
            changes.Add(new EditChange(index * 3, "ab", "xyz"));
        }

        buffer.Apply(changes);

        Assert.Equal(string.Concat(Enumerable.Repeat("xyz ", 50)), buffer.ToString());
        Assert.Equal(1, buffer.PieceCount);
    }

    [Fact]
    public void Apply_ChangeThatDoesNotMatch_ThrowsAndLeavesTheText()
    {
        EditBuffer buffer = new("abc");

        Assert.Throws<InvalidOperationException>(() => buffer.Apply([new EditChange(0, "x", "y")]));

        Assert.Equal("abc", buffer.ToString());
    }

    [Fact]
    public void Replace_RangePastTheEnd_Throws()
    {
        EditBuffer buffer = new("abc");

        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Replace(2, 5, string.Empty));
    }

    [Fact]
    public void CopyTo_EmptyDestination_WritesNothing()
    {
        EditBuffer buffer = new("abc");

        buffer.CopyTo(1, Span<char>.Empty);

        Assert.Equal("abc", buffer.ToString());
    }
}
