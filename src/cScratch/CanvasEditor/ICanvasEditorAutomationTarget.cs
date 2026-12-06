using cScratch.Core.Editing;
using Windows.Foundation;

namespace cScratch.Editor;

/// <summary>What the automation peer needs from the editor; every member must be used on the UI thread.</summary>
internal interface ICanvasEditorAutomationTarget
{
    EditDocument Document { get; }

    IEditAutomationRows Rows { get; }

    EditCaret Caret { get; }

    bool IsEditingSuspended { get; }

    bool HasFocus { get; }

    /// <summary>A position in the first and one in the last visible row, or null while the editor has no size.</summary>
    EditAutomationRange? GetVisiblePositions();

    /// <summary>Selects the range, with its end as the caret, and scrolls the caret into view.</summary>
    void SelectRange(EditAutomationRange range);

    /// <summary>Scrolls so the start of the range is at the top of the view, or its end at the bottom.</summary>
    void ScrollRangeIntoView(EditAutomationRange range, bool alignToTop);

    /// <summary>The screen rectangle of each piece, which lies on one row, in physical pixels and clipped to the text area; pieces outside it and all pieces while the window is not known are left out.</summary>
    Rect[] GetScreenRects(EditAutomationRange[] pieces);

    /// <summary>The position nearest to a point given in physical screen pixels.</summary>
    int GetPositionFromScreen(Point screenPoint);
}
