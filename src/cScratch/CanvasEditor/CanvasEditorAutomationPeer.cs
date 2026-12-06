using cScratch.Core.Editing;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Windows.Foundation;

namespace cScratch.Editor;

/// <summary>Lets screen readers read the text, the caret and the selection of the editor and move the selection through the text pattern.</summary>
internal sealed class CanvasEditorAutomationPeer : FrameworkElementAutomationPeer, ITextProvider2
{
    private const string ClassName = "CanvasEditor";
    private const string FallbackName = "Editor";
    private const string NoChildRangesMessage = "The editor has no embedded elements that a text range could enclose.";

    private readonly ICanvasEditorAutomationTarget target;

    public CanvasEditorAutomationPeer(CanvasEditor owner)
        : base(owner)
    {
        target = owner;
        UiThread = new CanvasEditorAutomationThread(owner.DispatcherQueue);
        Navigator = new EditAutomationNavigator(target.Document, target.Rows);
    }

    public ITextRangeProvider DocumentRange => UiThread.Run(() => CreateRange(new EditAutomationRange(0, target.Document.Length)));

    public SupportedTextSelection SupportedTextSelection => SupportedTextSelection.Single;

    internal ICanvasEditorAutomationTarget Target => target;

    internal CanvasEditorAutomationThread UiThread { get; }

    internal EditAutomationNavigator Navigator { get; }

    public ITextRangeProvider[] GetSelection()
    {
        return UiThread.Run(() => new[] { CreateRange(EditAutomationRange.FromSelection(target.Caret.Selection)) });
    }

    public ITextRangeProvider[] GetVisibleRanges()
    {
        return UiThread.Run(() => GetVisibleRange() is { } visible ? new[] { CreateRange(visible) } : Array.Empty<ITextRangeProvider>());
    }

    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement)
    {
        throw new ArgumentException(NoChildRangesMessage, nameof(childElement));
    }

    public ITextRangeProvider RangeFromPoint(Point screenLocation)
    {
        return UiThread.Run(() => CreateRange(EditAutomationRange.At(target.GetPositionFromScreen(screenLocation))));
    }

    public ITextRangeProvider RangeFromAnnotation(IRawElementProviderSimple annotationElement)
    {
        throw new ArgumentException(NoChildRangesMessage, nameof(annotationElement));
    }

    public ITextRangeProvider GetCaretRange(out bool isActive)
    {
        (bool hasFocus, ITextRangeProvider range) = UiThread.Run(() => (target.HasFocus, CreateRange(EditAutomationRange.At(target.Caret.Position))));
        isActive = hasFocus;
        return range;
    }

    /// <summary>The rows in view, whole; null while the editor has no size.</summary>
    internal EditAutomationRange? GetVisibleRange()
    {
        if (target.GetVisiblePositions() is not { } positions)
        {
            return null;
        }

        int start = Navigator.Expand(EditAutomationRange.At(positions.Start), EditAutomationUnit.Line).Start;
        int end = Navigator.Expand(EditAutomationRange.At(positions.End), EditAutomationUnit.Line).End;
        return new EditAutomationRange(start, end);
    }

    internal IRawElementProviderSimple GetProvider()
    {
        return ProviderFromPeer(this);
    }

    protected override string GetClassNameCore()
    {
        return ClassName;
    }

    protected override string GetNameCore()
    {
        string name = AutomationProperties.GetName(Owner);
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        string inherited = base.GetNameCore();
        return string.IsNullOrEmpty(inherited) ? FallbackName : inherited;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Edit;
    }

    protected override bool IsKeyboardFocusableCore()
    {
        return true;
    }

    protected override bool HasKeyboardFocusCore()
    {
        return target.HasFocus;
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        return patternInterface is PatternInterface.Text or PatternInterface.Text2 ? this : base.GetPatternCore(patternInterface);
    }

    private ITextRangeProvider CreateRange(EditAutomationRange range)
    {
        return new CanvasEditorAutomationRange(this, range);
    }
}
