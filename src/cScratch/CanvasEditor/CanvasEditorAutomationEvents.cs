using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;

namespace cScratch.Editor;

/// <summary>Tells screen readers that the text or the selection changed, once per dispatcher turn and only while one is listening.</summary>
internal sealed class CanvasEditorAutomationEvents
{
    private readonly UIElement owner;
    private readonly DispatcherQueue queue;
    private readonly Action<Action> guard;
    private bool isTextChangePending;
    private bool isSelectionChangePending;
    private bool isRaiseQueued;

    public CanvasEditorAutomationEvents(UIElement owner, DispatcherQueue queue, Action<Action> guard)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(guard);
        this.owner = owner;
        this.queue = queue;
        this.guard = guard;
    }

    public void NotifyTextChanged()
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.TextPatternOnTextChanged))
        {
            isTextChangePending = true;
            QueueRaise();
        }
    }

    public void NotifySelectionChanged()
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.TextPatternOnTextSelectionChanged))
        {
            isSelectionChangePending = true;
            QueueRaise();
        }
    }

    // A change reaches the editor in several steps, so the events wait until the text and the caret agree.
    private void QueueRaise()
    {
        if (isRaiseQueued)
        {
            return;
        }

        isRaiseQueued = true;
        if (!queue.TryEnqueue(() => guard(RaisePending)))
        {
            isRaiseQueued = false;
        }
    }

    private void RaisePending()
    {
        isRaiseQueued = false;
        bool raiseText = isTextChangePending;
        bool raiseSelection = isSelectionChangePending;
        isTextChangePending = false;
        isSelectionChangePending = false;
        if (!raiseText && !raiseSelection)
        {
            return;
        }

        AutomationPeer? peer = FrameworkElementAutomationPeer.CreatePeerForElement(owner);
        if (peer is null)
        {
            return;
        }

        if (raiseText)
        {
            peer.RaiseAutomationEvent(AutomationEvents.TextPatternOnTextChanged);
        }

        if (raiseSelection)
        {
            peer.RaiseAutomationEvent(AutomationEvents.TextPatternOnTextSelectionChanged);
        }
    }
}
