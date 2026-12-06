using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

/// <summary>A document with a fixed-width layout and the automation range math on top of it, for the range tests.</summary>
internal sealed class EditAutomationDriver
{
    /// <summary>Five cells wide, so "aaa bbb ccc" wraps into the rows "aaa ", "bbb " and "ccc".</summary>
    public const double WrapFiveCells = 50;

    public const double NoWrap = 0;

    private const int TabWidth = 4;

    public EditAutomationDriver(string text, double wrapWidth)
    {
        Document = new EditDocument(new EditHistory(EditHistoryOptions.Default, TimeProvider.System));
        Document.Reset(text);
        EditLayoutMap map = new(Document, new EditFakeMeasurer(), new EditLayoutOptions(wrapWidth, TabWidth, false));
        Rows = new EditAutomationLayoutRows(map);
        Boundaries = new EditAutomationBoundaries(Document, Rows);
        Navigator = new EditAutomationNavigator(Document, Rows);
    }

    public EditDocument Document { get; }

    public IEditAutomationRows Rows { get; }

    public EditAutomationBoundaries Boundaries { get; }

    public EditAutomationNavigator Navigator { get; }
}
