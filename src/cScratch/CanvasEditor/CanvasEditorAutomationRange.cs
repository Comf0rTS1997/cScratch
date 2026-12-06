using cScratch.Core.Editing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Automation.Text;
using Windows.Foundation;

namespace cScratch.Editor;

/// <summary>A span of the editor text that a screen reader can read, measure, move and select, clamped to the text on every use.</summary>
internal sealed class CanvasEditorAutomationRange : ITextRangeProvider
{
    /// <summary>The UI Automation id of the read-only text attribute.</summary>
    private const int IsReadOnlyAttributeId = 40015;

    private const int ValuesPerRectangle = 4;
    private const string ForeignRangeMessage = "The range does not belong to this editor.";

    private readonly CanvasEditorAutomationPeer peer;
    private EditAutomationRange range;

    public CanvasEditorAutomationRange(CanvasEditorAutomationPeer peer, EditAutomationRange range)
    {
        ArgumentNullException.ThrowIfNull(peer);
        this.peer = peer;
        this.range = range;
    }

    public ITextRangeProvider Clone()
    {
        return peer.UiThread.Run(() => new CanvasEditorAutomationRange(peer, GetCurrent()));
    }

    public bool Compare(ITextRangeProvider textRangeProvider)
    {
        return peer.UiThread.Run(() => GetCurrent() == GetSibling(textRangeProvider).GetCurrent());
    }

    public int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        return peer.UiThread.Run(() => GetCurrent().CompareEndpoint(MapEndpoint(endpoint), GetSibling(targetRange).GetCurrent(), MapEndpoint(targetEndpoint)));
    }

    public void ExpandToEnclosingUnit(TextUnit unit)
    {
        peer.UiThread.Run(() =>
        {
            range = peer.Navigator.Expand(GetCurrent(), MapUnit(unit));
        });
    }

    public ITextRangeProvider? FindAttribute(int attributeId, object value, bool backward)
    {
        return null;
    }

    public ITextRangeProvider? FindText(string text, bool backward, bool ignoreCase)
    {
        return peer.UiThread.Run(() =>
        {
            EditAutomationRange? found = EditAutomationText.Find(peer.Target.Document, GetCurrent(), text, backward, ignoreCase);
            return found is { } match ? new CanvasEditorAutomationRange(peer, match) : null;
        });
    }

    public object GetAttributeValue(int attributeId)
    {
        return peer.UiThread.Run(() => attributeId == IsReadOnlyAttributeId ? peer.Target.IsEditingSuspended : DependencyProperty.UnsetValue);
    }

    public void GetBoundingRectangles(out double[] returnValue)
    {
        returnValue = peer.UiThread.Run(GetVisibleRectangleValues);
    }

    public IRawElementProviderSimple GetEnclosingElement()
    {
        return peer.UiThread.Run(peer.GetProvider);
    }

    public string GetText(int maxLength)
    {
        return peer.UiThread.Run(() => EditAutomationText.Read(peer.Target.Document, GetCurrent(), maxLength));
    }

    public int Move(TextUnit unit, int count)
    {
        return peer.UiThread.Run(() =>
        {
            EditAutomationMoveResult result = peer.Navigator.Move(GetCurrent(), MapUnit(unit), count);
            range = result.Range;
            return result.UnitsMoved;
        });
    }

    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        peer.UiThread.Run(() =>
        {
            int position = GetSibling(targetRange).GetCurrent().GetEndpoint(MapEndpoint(targetEndpoint));
            range = GetCurrent().WithEndpoint(MapEndpoint(endpoint), position);
        });
    }

    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)
    {
        return peer.UiThread.Run(() =>
        {
            EditAutomationMoveResult result = peer.Navigator.MoveEndpoint(GetCurrent(), MapEndpoint(endpoint), MapUnit(unit), count);
            range = result.Range;
            return result.UnitsMoved;
        });
    }

    public void ScrollIntoView(bool alignToTop)
    {
        peer.UiThread.Run(() => peer.Target.ScrollRangeIntoView(GetCurrent(), alignToTop));
    }

    public void Select()
    {
        peer.UiThread.Run(() => peer.Target.SelectRange(GetCurrent()));
    }

    // The editor holds one selection, so a range can only be added while there is none, and a later one is ignored the way a single-selection control does.
    public void AddToSelection()
    {
        peer.UiThread.Run(() =>
        {
            if (peer.Target.Caret.IsEmpty)
            {
                peer.Target.SelectRange(GetCurrent());
            }
        });
    }

    public void RemoveFromSelection()
    {
        peer.UiThread.Run(() =>
        {
            EditCaret caret = peer.Target.Caret;
            if (!caret.IsEmpty && GetCurrent() == EditAutomationRange.FromSelection(caret.Selection))
            {
                peer.Target.SelectRange(EditAutomationRange.At(caret.Position));
            }
        });
    }

    public IRawElementProviderSimple[] GetChildren()
    {
        return Array.Empty<IRawElementProviderSimple>();
    }

    private static EditAutomationEndpoint MapEndpoint(TextPatternRangeEndpoint endpoint)
    {
        return endpoint == TextPatternRangeEndpoint.Start ? EditAutomationEndpoint.Start : EditAutomationEndpoint.End;
    }

    // Plain text has one format run and one page, so both are the whole document.
    private static EditAutomationUnit MapUnit(TextUnit unit)
    {
        return unit switch
        {
            TextUnit.Character => EditAutomationUnit.Character,
            TextUnit.Word => EditAutomationUnit.Word,
            TextUnit.Line => EditAutomationUnit.Line,
            TextUnit.Paragraph => EditAutomationUnit.Paragraph,
            TextUnit.Format or TextUnit.Page or TextUnit.Document => EditAutomationUnit.Document,
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null),
        };
    }

    private EditAutomationRange GetCurrent()
    {
        range = range.Clamp(peer.Target.Document.Length);
        return range;
    }

    private CanvasEditorAutomationRange GetSibling(ITextRangeProvider other)
    {
        if (other is CanvasEditorAutomationRange sibling && ReferenceEquals(sibling.peer.Target, peer.Target))
        {
            return sibling;
        }

        throw new ArgumentException(ForeignRangeMessage, nameof(other));
    }

    private double[] GetVisibleRectangleValues()
    {
        if (peer.GetVisibleRange() is not { } visible)
        {
            return Array.Empty<double>();
        }

        EditAutomationRange[] pieces = peer.Navigator.SplitIntoRows(GetCurrent(), visible);
        Rect[] rectangles = peer.Target.GetScreenRects(pieces);
        double[] values = new double[rectangles.Length * ValuesPerRectangle];
        for (int index = 0; index < rectangles.Length; index++)
        {
            values[index * ValuesPerRectangle] = rectangles[index].X;
            values[(index * ValuesPerRectangle) + 1] = rectangles[index].Y;
            values[(index * ValuesPerRectangle) + 2] = rectangles[index].Width;
            values[(index * ValuesPerRectangle) + 3] = rectangles[index].Height;
        }

        return values;
    }
}
