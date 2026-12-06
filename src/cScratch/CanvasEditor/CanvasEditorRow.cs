using cScratch.Core.Editing;

namespace cScratch.Editor;

/// <summary>One visual row on screen: Y is its top edge in the coordinates of the drawing surface.</summary>
internal sealed class CanvasEditorRow
{
    public CanvasEditorRow(int paragraph, int rowIndex, int paragraphStart, EditParagraphLayout layout, double y, bool hasLineBreak)
    {
        Paragraph = paragraph;
        RowIndex = rowIndex;
        ParagraphStart = paragraphStart;
        Layout = layout;
        Y = y;
        HasLineBreak = hasLineBreak;
        Metrics = layout.GetRow(rowIndex);
    }

    public int Paragraph { get; }

    public int RowIndex { get; }

    /// <summary>Document position of the first character of the paragraph.</summary>
    public int ParagraphStart { get; }

    public EditParagraphLayout Layout { get; }

    public double Y { get; }

    /// <summary>True when a line feed follows the paragraph.</summary>
    public bool HasLineBreak { get; }

    public EditLayoutRow Metrics { get; }

    /// <summary>Document position of the first character of the row.</summary>
    public int Start => ParagraphStart + Metrics.Start;

    /// <summary>Document position after the last character of the row, not counting the line feed.</summary>
    public int End => ParagraphStart + Metrics.End;

    public double Height => Metrics.Height;

    public bool IsFirstRowOfParagraph => RowIndex == 0;

    public bool IsLastRowOfParagraph => RowIndex == Layout.RowCount - 1;

    /// <summary>Document position after the row including its line feed, when it is the last row of a paragraph that ends with one.</summary>
    public int EndWithLineBreak => End + (IsLastRowOfParagraph && HasLineBreak ? 1 : 0);

    public ReadOnlySpan<EditLayoutCluster> GetClusters()
    {
        return Layout.GetClusters(RowIndex);
    }
}
