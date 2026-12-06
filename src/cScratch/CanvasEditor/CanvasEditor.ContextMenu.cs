using cScratch.Core.Editing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace cScratch.Editor;

/// <summary>The menu of a right click, Shift+F10, the Menu key and a touch hold: the edit commands plus the split, compare and read-image commands.</summary>
public sealed partial class CanvasEditor
{
    // Created by InitializeContextMenu, which the constructor always calls.
    private CanvasEditorContextMenu contextMenu = null!;
    private Point? contextMenuPoint;

    partial void InitializeContextMenu()
    {
        contextMenu = new CanvasEditorContextMenu(ContextMenuCreateCommands(), Guard, GuardAsync);
        contextMenu.Flyout.Opening += OnContextMenuOpening;
        contextMenu.Flyout.Closed += OnContextMenuClosed;
        Surface.ContextFlyout = contextMenu.Flyout;

        // A pointer raises the request on the surface, the keyboard on the focused editor.
        Surface.ContextRequested += OnContextMenuRequested;
        ContextRequested += OnContextMenuRequested;
        RegisterKeyHandler(HandleContextMenuKey);
    }

    private CanvasEditorContextMenuCommands ContextMenuCreateCommands()
    {
        return new CanvasEditorContextMenuCommands(
            Split: position => TrySplitSelectionAt(position),
            SplitAndCompare: position => TrySplitAndCompareAt(position),
            Compare: RaiseCompareRequested,
            ReadImage: RaiseImageReadRequested,
            Undo: ApplyUndo,
            Redo: ApplyRedo,
            Cut: CutSelection,
            Copy: () => TryCopySelection(),
            Paste: PasteClipboardAsync,
            SelectAll: SelectEverything);
    }

    // Only a pointer request has a position, so any other one opens the menu at the caret.
    private void OnContextMenuRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        Guard(() =>
        {
            if (args.Handled)
            {
                return;
            }

            if (args.TryGetPosition(Surface, out Point position))
            {
                contextMenuPoint = position;
                return;
            }

            contextMenuPoint = null;
            ContextMenuShowAtCaret();
            args.Handled = true;
        });
    }

    // A menu opened with the keyboard has no pointer position, so any key press drops the one remembered from the last right click.
    private bool HandleContextMenuKey(KeyRoutedEventArgs e, bool control, bool shift)
    {
        contextMenuPoint = null;
        return false;
    }

    private void ContextMenuShowAtCaret()
    {
        EnsureCaretVisible();
        EditLayoutPoint point = layoutMap.GetPoint(caret.Position, caret.IsUpstream);

        // The menu opens under the caret row so it does not cover the line being edited.
        Point anchor = new(TextLeft - scrollX + point.X, point.Y - scrollY + point.Height);
        contextMenu.Flyout.ShowAt(Surface, new FlyoutShowOptions { Position = anchor });
    }

    private void OnContextMenuOpening(object? sender, object e)
    {
        Guard(() =>
        {
            Point? point = contextMenuPoint;

            // The point serves one opening only, so a menu opened later by the keyboard never reuses an old click.
            contextMenuPoint = null;
            int? splitPosition = ContextMenuFindSplitPosition(point);
            ScratchEditorImage? image = ContextMenuFindImage(point);
            EditContextMenuInput input = new(
                SelectionCount: SelectionCount,
                CanSplit: splitPosition is not null,
                HasImage: image is not null,
                HasSelection: !Selection.IsEmpty,
                HasText: document.Length > 0,
                IsEditingSuspended: IsEditingSuspended,
                CanUndo: document.CanUndo,
                CanRedo: document.CanRedo,
                CanPaste: CanvasEditorContextMenuClipboard.CanPaste());
            contextMenu.Apply(EditContextMenuState.From(input), splitPosition, image);
        });
    }

    // The split is offered only for a click strictly inside one selection.
    private int? ContextMenuFindSplitPosition(Point? point)
    {
        if (point is not { } clicked)
        {
            return null;
        }

        int position = HitTestSurface(clicked).Position;
        return CanSplitAt(position) ? position : null;
    }

    // The image under the click wins over the selected one, because the click is what the user pointed at.
    private ScratchEditorImage? ContextMenuFindImage(Point? point)
    {
        if (point is { } clicked && ImageTryGetAt(clicked, out ScratchEditorImage under))
        {
            return under;
        }

        return ImageTryGetSelected(out ScratchEditorImage selected) ? selected : null;
    }

    // The commands act on the caret, so the editor takes the focus back when the menu is gone.
    private void OnContextMenuClosed(object? sender, object e)
    {
        Guard(() => FocusInput(FocusState.Programmatic));
    }
}
