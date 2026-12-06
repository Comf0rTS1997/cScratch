using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditPositionMapTests
{
    [Fact]
    public void Map_PositionBeforeTheChange_IsUnchanged()
    {
        Assert.Equal(2, EditPositionMap.Map(2, [new EditChange(5, string.Empty, "xx")], EditPositionBias.After));
    }

    [Fact]
    public void Map_PositionAfterTheChange_ShiftsByItsDelta()
    {
        Assert.Equal(9, EditPositionMap.Map(8, [new EditChange(2, "abc", "abcd")], EditPositionBias.Before));
    }

    [Fact]
    public void Map_InsertionAtThePosition_FollowsTheBias()
    {
        IReadOnlyList<EditChange> changes = [new EditChange(4, string.Empty, "xyz")];

        Assert.Equal(4, EditPositionMap.Map(4, changes, EditPositionBias.Before));
        Assert.Equal(7, EditPositionMap.Map(4, changes, EditPositionBias.After));
    }

    [Fact]
    public void Map_PositionInsideRemovedText_CollapsesToTheChange()
    {
        IReadOnlyList<EditChange> changes = [new EditChange(2, "abcd", "Z")];

        Assert.Equal(2, EditPositionMap.Map(4, changes, EditPositionBias.Before));
        Assert.Equal(3, EditPositionMap.Map(4, changes, EditPositionBias.After));
    }

    [Fact]
    public void Map_PositionAtTheEndOfRemovedText_MovesAfterTheReplacement()
    {
        Assert.Equal(3, EditPositionMap.Map(6, [new EditChange(2, "abcd", "Z")], EditPositionBias.Before));
    }

    [Fact]
    public void Map_SeveralChanges_AccumulatesTheShift()
    {
        IReadOnlyList<EditChange> changes = [new EditChange(0, string.Empty, "ab"), new EditChange(5, "xy", string.Empty)];

        Assert.Equal(8, EditPositionMap.Map(8, changes, EditPositionBias.Before));
        Assert.Equal(7, EditPositionMap.Map(6, changes, EditPositionBias.Before));
    }

    [Fact]
    public void MapSpan_InsertionAtEitherEnd_DoesNotGrowTheSpan()
    {
        EditSelection span = new(3, 4);

        EditSelection atStart = EditPositionMap.MapSpan(span, [new EditChange(3, string.Empty, "ab")]);
        EditSelection atEnd = EditPositionMap.MapSpan(span, [new EditChange(7, string.Empty, "ab")]);

        Assert.Equal(new EditSelection(5, 4), atStart);
        Assert.Equal(new EditSelection(3, 4), atEnd);
    }

    [Fact]
    public void MapSpan_InsertionInside_GrowsTheSpan()
    {
        Assert.Equal(new EditSelection(3, 6), EditPositionMap.MapSpan(new EditSelection(3, 4), [new EditChange(5, string.Empty, "ab")]));
    }

    [Fact]
    public void MapSpan_DeletedSpan_BecomesEmpty()
    {
        EditSelection mapped = EditPositionMap.MapSpan(new EditSelection(3, 4), [new EditChange(2, "xxxxxxx", string.Empty)]);

        Assert.True(mapped.IsEmpty);
        Assert.Equal(2, mapped.Start);
    }
}
