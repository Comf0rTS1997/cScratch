using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

/// <summary>Fixed-width measurer for layout tests: every character is one cell wide, ideographs two, and spaces are the only break opportunities.</summary>
internal sealed class EditFakeMeasurer : IEditTextMeasurer
{
    public const double CellWidth = 10;
    public const double RowHeight = 20;

    private const char FirstWideCharacter = '　';
    private const char ObjectMarker = '￼';

    public int MeasureCalls { get; private set; }

    public double ObjectHeight { get; set; }

    public double SpaceWidth => CellWidth;

    public double LineHeight => RowHeight;

    public void MeasureClusters(string text, int start, int length, int documentOffset, List<EditTextCluster> clusters)
    {
        MeasureCalls++;
        int index = start;
        while (index < start + length)
        {
            int units = char.IsHighSurrogate(text[index]) && index + 1 < start + length ? 2 : 1;
            char character = text[index];
            double width = character >= FirstWideCharacter ? 2 * CellWidth : CellWidth;
            double height = character == ObjectMarker ? ObjectHeight : 0;
            clusters.Add(new EditTextCluster(units, width, character == ' ', character == ' ', height));
            index += units;
        }
    }
}
