using cScratch.Core.Editing;
using Microsoft.UI.Xaml.Input;

namespace cScratch.Editor;

/// <summary>Returns true when it handled a command key, which stops the editor from handling it any further.</summary>
internal delegate bool CanvasEditorKeyHandler(KeyRoutedEventArgs e, bool control, bool shift);

/// <summary>Returns true when it handled a pointer event, which stops the editor from handling it any further.</summary>
internal delegate bool CanvasEditorPointerHandler(PointerRoutedEventArgs e);

/// <summary>The extension points of the editor: each feature implements the hooks it needs in a partial file of its own, without editing the files of the core.</summary>
public sealed partial class CanvasEditor
{
    private readonly List<CanvasEditorKeyHandler> keyHandlers = [];
    private readonly List<CanvasEditorPointerHandler> pointerPressedHandlers = [];
    private readonly List<CanvasEditorPointerHandler> pointerMovedHandlers = [];
    private readonly List<CanvasEditorPointerHandler> pointerReleasedHandlers = [];

    /// <summary>Raised after every text change; the layout is up to date and the caret still refers to the old text.</summary>
    internal event EventHandler<EditDocumentChangedEventArgs>? DocumentChanged;

    /// <summary>Raised right after the caret or the selection moved.</summary>
    internal event EventHandler? CaretChanged;

    // Initialization: called once from the constructor, in this order, after the document, the layout and the timers exist.

    /// <summary>Sets up the coloured selection marks.</summary>
    partial void InitializeMarks();

    /// <summary>Sets up the find highlights.</summary>
    partial void InitializeFind();

    /// <summary>Sets up the inline images.</summary>
    partial void InitializeImages();

    /// <summary>Sets up the syntax colouring.</summary>
    partial void InitializeSyntax();

    /// <summary>Sets up the context menu.</summary>
    partial void InitializeContextMenu();

    /// <summary>Sets up drag and drop.</summary>
    partial void InitializeDragDrop();

    /// <summary>Sets up the accessibility support.</summary>
    partial void InitializeAutomation();

    // Drawing layers, in the order they are drawn: marks, find matches, selection, text, whitespace marks, objects, composition, caret, overlay.

    /// <summary>Draws the coloured marks behind the selection and the text.</summary>
    partial void DrawMarkLayer(CanvasEditorFrame frame);

    /// <summary>Draws the find highlights behind the selection and the text.</summary>
    partial void DrawFindLayer(CanvasEditorFrame frame);

    /// <summary>Draws embedded objects, such as images, over the text.</summary>
    partial void DrawObjectLayer(CanvasEditorFrame frame);

    /// <summary>Draws transient feedback over everything else in the text region, such as the drop position of a drag.</summary>
    partial void DrawOverlayLayer(CanvasEditorFrame frame);

    /// <summary>Adds the text colours for the document range, ascending and not overlapping; text without a span has the body colour.</summary>
    partial void CollectColorSpans(int start, int end, List<CanvasEditorColorSpan> spans);

    // Input handlers run in registration order until one returns true; register them from the Initialize method of the feature.

    /// <summary>Registers a handler for command keys; it is not called while an IME composes.</summary>
    private void RegisterKeyHandler(CanvasEditorKeyHandler handler)
    {
        keyHandlers.Add(handler);
    }

    /// <summary>Registers a handler for pointer presses on the text surface.</summary>
    private void RegisterPointerPressedHandler(CanvasEditorPointerHandler handler)
    {
        pointerPressedHandlers.Add(handler);
    }

    /// <summary>Registers a handler for pointer moves while no drag started through BeginDrag is under way.</summary>
    private void RegisterPointerMovedHandler(CanvasEditorPointerHandler handler)
    {
        pointerMovedHandlers.Add(handler);
    }

    /// <summary>Registers a handler for pointer releases on the text surface, which runs before a drag started through BeginDrag ends.</summary>
    private void RegisterPointerReleasedHandler(CanvasEditorPointerHandler handler)
    {
        pointerReleasedHandlers.Add(handler);
    }

    private static bool RunHandlers(List<CanvasEditorPointerHandler> handlers, PointerRoutedEventArgs e)
    {
        foreach (CanvasEditorPointerHandler handler in handlers)
        {
            if (handler(e))
            {
                return true;
            }
        }

        return false;
    }

    private bool RunKeyHandlers(KeyRoutedEventArgs e, bool control, bool shift)
    {
        foreach (CanvasEditorKeyHandler handler in keyHandlers)
        {
            if (handler(e, control, shift))
            {
                return true;
            }
        }

        return false;
    }

    private void RaiseDocumentChanged(EditDocumentChangedEventArgs e)
    {
        DocumentChanged?.Invoke(this, e);
    }

    private void RaiseCaretChanged()
    {
        CaretChanged?.Invoke(this, EventArgs.Empty);
    }
}
