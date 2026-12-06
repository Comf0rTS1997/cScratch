using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditObjectMarkerTests
{
    private const string Marker = "\uFFFC";

    [Fact]
    public void Strip_RemovesEveryMarkerAndKeepsTheRest()
    {
        string stripped = EditObjectMarker.Strip("a" + Marker + "b" + Marker + Marker + "c\n");

        Assert.Equal("abc\n", stripped);
    }

    [Fact]
    public void Strip_TextWithoutMarkers_ReturnsTheSameInstance()
    {
        string text = "plain text";

        Assert.Same(text, EditObjectMarker.Strip(text));
    }

    [Fact]
    public void IndexesIn_ReturnsTheMarkerPositionsAscending()
    {
        IReadOnlyList<int> indexes = EditObjectMarker.IndexesIn(Marker + "ab" + Marker + Marker);

        Assert.Equal(new[] { 0, 3, 4 }, indexes);
    }

    [Fact]
    public void IndexesIn_TextWithoutMarkers_IsEmpty()
    {
        Assert.Empty(EditObjectMarker.IndexesIn("none"));
    }

    [Fact]
    public void Count_CountsMarkersInASpan()
    {
        Assert.Equal(2, EditObjectMarker.Count(("x" + Marker + "y" + Marker).AsSpan()));
        Assert.Equal(0, EditObjectMarker.Count(string.Empty.AsSpan()));
    }

    [Fact]
    public void Contains_FindsAMarkerAnywhere()
    {
        Assert.True(EditObjectMarker.Contains("end" + Marker));
        Assert.False(EditObjectMarker.Contains("end"));
    }
}
