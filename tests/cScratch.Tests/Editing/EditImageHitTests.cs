using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditImageHitTests
{
    private const string Marker = "￼";
    private const int TabWidth = 4;

    [Fact]
    public void Find_PointInsideTheObject_ReturnsItsIndex()
    {
        EditParagraphLayout layout = Build("ab" + Marker + "cd", 50, 0);

        int found = EditImageHit.Find(layout, 25, 10);

        Assert.Equal(2, found);
    }

    [Fact]
    public void Find_PointOnText_ReturnsNoObject()
    {
        EditParagraphLayout layout = Build("ab" + Marker + "cd", 50, 0);

        Assert.Equal(EditImageHit.NoObject, EditImageHit.Find(layout, 5, 40));
        Assert.Equal(EditImageHit.NoObject, EditImageHit.Find(layout, 35, 40));
    }

    [Fact]
    public void Find_PointRightOfTheRow_ReturnsNoObject()
    {
        EditParagraphLayout layout = Build(Marker, 50, 0);

        Assert.Equal(EditImageHit.NoObject, EditImageHit.Find(layout, 500, 10));
    }

    [Fact]
    public void Find_PointLeftOfTheRow_ReturnsNoObject()
    {
        EditParagraphLayout layout = Build(Marker, 50, 0);

        Assert.Equal(EditImageHit.NoObject, EditImageHit.Find(layout, -1, 10));
    }

    [Fact]
    public void Find_ObjectSmallerThanTheRow_IsHitOnlyAtTheBottomEdge()
    {
        EditParagraphLayout layout = Build(Marker + "a" + Marker, 80, 30);

        Assert.Equal(EditImageHit.NoObject, EditImageHit.Find(layout, 25, 10));
        Assert.Equal(0, EditImageHit.Find(layout, 5, 10));
        Assert.Equal(2, EditImageHit.Find(layout, 25, 60));
    }

    [Fact]
    public void Find_PointBelowTheParagraph_ReturnsNoObject()
    {
        EditParagraphLayout layout = Build(Marker, 50, 0);

        Assert.Equal(EditImageHit.NoObject, EditImageHit.Find(layout, 5, 50));
    }

    [Fact]
    public void Find_ObjectOnASecondRow_UsesThatRow()
    {
        EditParagraphLayout layout = BuildWrapped("aaaa " + Marker + " bbbb", 50, 30);

        Assert.Equal(EditImageHit.NoObject, EditImageHit.Find(layout, 5, 10));
        Assert.Equal(5, EditImageHit.Find(layout, 5, 40));
    }

    [Fact]
    public void Find_EmptyParagraph_ReturnsNoObject()
    {
        EditParagraphLayout layout = Build(string.Empty, 50, 0);

        Assert.Equal(EditImageHit.NoObject, EditImageHit.Find(layout, 5, 5));
    }

    private static EditParagraphLayout Build(string text, double firstObjectHeight, double otherObjectHeight)
    {
        return EditLayoutBuilder.Build(new ObjectMeasurer(firstObjectHeight, otherObjectHeight), text, 0, new EditLayoutOptions(0, TabWidth, false));
    }

    private static EditParagraphLayout BuildWrapped(string text, double firstObjectHeight, double otherObjectHeight)
    {
        return EditLayoutBuilder.Build(new ObjectMeasurer(firstObjectHeight, otherObjectHeight), text, 0, new EditLayoutOptions(50, TabWidth, false));
    }

    private sealed class ObjectMeasurer : IEditTextMeasurer
    {
        private const double CellWidth = 10;
        private const double RowHeight = 20;

        private readonly double firstObjectHeight;
        private readonly double otherObjectHeight;

        public ObjectMeasurer(double firstObjectHeight, double otherObjectHeight)
        {
            this.firstObjectHeight = firstObjectHeight;
            this.otherObjectHeight = otherObjectHeight;
        }

        public double SpaceWidth => CellWidth;

        public double LineHeight => RowHeight;

        public void MeasureClusters(string text, int start, int length, int documentOffset, List<EditTextCluster> clusters)
        {
            bool isFirstObject = true;
            for (int index = start; index < start + length; index++)
            {
                bool isObject = text[index] == Marker[0];
                double height = 0;
                if (isObject)
                {
                    height = isFirstObject ? firstObjectHeight : otherObjectHeight;
                    isFirstObject = false;
                }

                clusters.Add(new EditTextCluster(1, CellWidth, text[index] == ' ', text[index] == ' ', height));
            }
        }
    }
}
