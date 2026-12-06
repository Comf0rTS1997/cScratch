namespace cScratch.Core.Editing;

/// <summary>The visual rows of the document, which only the layout knows.</summary>
public interface IEditAutomationRows
{
    /// <summary>The first and last position of the row that holds the position; a position that ends a wrapped row belongs to the next row.</summary>
    EditRowBounds GetRowBounds(int position);
}
