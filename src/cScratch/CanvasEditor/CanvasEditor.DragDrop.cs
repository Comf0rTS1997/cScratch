using cScratch.Core.Editing;
using cScratch.FileDrop;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Storage.Streams;
using Windows.System;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;
using DragDropModifiers = Windows.ApplicationModel.DataTransfer.DragDrop.DragDropModifiers;

namespace cScratch.Editor;

/// <summary>Drag and drop of text, images and files: a press inside the selection picks it up, and the surface accepts what is dropped on it.</summary>
public sealed partial class CanvasEditor
{
    private const double DragStartDistance = 4.0;

    private readonly CanvasEditorDragPress dragPress = new();
    private readonly CanvasEditorDropIndicator dropIndicator = new();
    private CanvasEditorDragSession? dragSession;

    // Created by InitializeDragDrop, which the constructor always calls.
    private DispatcherQueueTimer dropAutoScrollTimer = null!;
    private Point dropLastPoint;
    private bool dropIsActive;
    private FileDropKind? dropFileKind;
    private int dropSequence;

    partial void InitializeDragDrop()
    {
        dropAutoScrollTimer = CreateTimer(AutoScrollIntervalMilliseconds, true, OnDropAutoScrollTick);
        Surface.AllowDrop = true;
        Surface.DragEnter += OnDropEnter;
        Surface.DragOver += OnDropOver;
        Surface.DragLeave += OnDropLeave;
        Surface.Drop += OnDropReceived;
        Surface.DragStarting += OnDragStarting;
        Surface.PointerCaptureLost += OnDragPressLost;
        Surface.PointerCanceled += OnDragPressLost;
        Unloaded += OnDragDropUnloaded;
        RegisterPointerPressedHandler(DragOnPointerPressed);
        RegisterPointerMovedHandler(DragOnPointerMoved);
        RegisterPointerReleasedHandler(DragOnPointerReleased);
    }

    partial void DrawOverlayLayer(CanvasEditorFrame frame)
    {
        dropIndicator.Draw(frame, layoutMap, caretWidth);
    }

    private bool DragOnPointerPressed(PointerRoutedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(Surface);
        bool isPlainLeftPress = point.Properties.IsLeftButtonPressed && !IsKeyDown(VirtualKey.Shift) && !IsKeyDown(VirtualKey.Control);

        // A repeated click belongs to the word and line selection of the pointer code, which counts it.
        if (!isPlainLeftPress || !DragIsOverSelection(point.Position) || DragIsRepeatClick(point))
        {
            return false;
        }

        CountClicks(point);
        dragPress.Begin(e.Pointer.PointerId, point.Position);
        Surface.CapturePointer(e.Pointer);
        return true;
    }

    private bool DragOnPointerMoved(PointerRoutedEventArgs e)
    {
        if (!dragPress.Matches(e.Pointer.PointerId))
        {
            return false;
        }

        PointerPoint point = e.GetCurrentPoint(Surface);
        if (!point.Properties.IsLeftButtonPressed)
        {
            DragEndPress(e.Pointer);
            return false;
        }

        Point origin = dragPress.Origin;
        if (EditDropThreshold.IsExceeded(origin.X, origin.Y, point.Position.X, point.Position.Y, DragStartDistance))
        {
            DragStart(e.Pointer, point);
        }

        return true;
    }

    // A press that never moved is a plain click, which puts the caret where the pointer was pressed.
    private bool DragOnPointerReleased(PointerRoutedEventArgs e)
    {
        if (!dragPress.Matches(e.Pointer.PointerId))
        {
            return false;
        }

        Point origin = dragPress.Origin;
        DragEndPress(e.Pointer);
        EditHitResult hit = HitTestSurface(origin);
        ClearMarks();
        SetCaret(new EditCaret(hit.Position, hit.Position, hit.IsUpstream), false);
        return true;
    }

    private void OnDragPressLost(object sender, PointerRoutedEventArgs e)
    {
        Guard(() =>
        {
            if (dragPress.Matches(e.Pointer.PointerId))
            {
                dragPress.Clear();
            }
        });
    }

    private void OnDragDropUnloaded(object sender, RoutedEventArgs e)
    {
        Guard(() =>
        {
            dragPress.Clear();
            DropReset();
        });
    }

    private void DragEndPress(Pointer pointer)
    {
        dragPress.Clear();
        Surface.ReleasePointerCapture(pointer);
    }

    private bool DragIsRepeatClick(PointerPoint point)
    {
        double distance = Math.Max(Math.Abs(point.Position.X - lastClickPoint.X), Math.Abs(point.Position.Y - lastClickPoint.Y));
        return point.Timestamp - lastClickTimestamp <= MultiClickMicroseconds && distance <= MultiClickDistance;
    }

    private bool DragIsOverSelection(Point point)
    {
        EditSelection selection = Selection;
        bool isOnText = point.X >= gutterWidth && point.Y + scrollY < layoutMap.TotalHeight;
        if (selection.IsEmpty || !isOnText)
        {
            return false;
        }

        EditHitResult hit = HitTestSurface(point);
        EditLayoutPoint edge = layoutMap.GetPoint(hit.Position, hit.IsUpstream);
        return EditDropSelectionHit.IsInside(selection, hit, point.X - TextLeft + scrollX, edge.X);
    }

    private void DragStart(Pointer pointer, PointerPoint point)
    {
        DragEndPress(pointer);
        EditSelection selection = Selection;
        if (selection.IsEmpty)
        {
            return;
        }

        EditDropEffect allowed = IsEditingSuspended ? EditDropEffect.Copy : EditDropEffect.Copy | EditDropEffect.Move;
        CanvasEditorDragSession session = new(CanvasEditorDragSource.Capture(document, imageCatalog, selection), allowed);
        dragSession = session;

        // The task never faults because GuardAsync reports failures itself, so it is safe to leave unobserved.
        _ = GuardAsync(() => DragRunAsync(point, session));
    }

    private async Task DragRunAsync(PointerPoint point, CanvasEditorDragSession session)
    {
        DataPackageOperation result;
        try
        {
            result = await Surface.StartDragAsync(point);
        }
        finally
        {
            dragSession = null;
            DropReset();
        }

        DragCompleteMove(session, result);
    }

    // A move into another app leaves the text here, so it is removed once that app reports it took it.
    private void DragCompleteMove(CanvasEditorDragSession session, DataPackageOperation result)
    {
        if (result != DataPackageOperation.Move || session.IsMoveDropped || IsEditingSuspended || !session.Source.IsIntactIn(document))
        {
            return;
        }

        DropApplyPlan(EditDropPlan.CreateRemoval(session.Source));
    }

    private void OnDragStarting(UIElement sender, DragStartingEventArgs e)
    {
        Guard(() =>
        {
            CanvasEditorDragSession? session = dragSession;
            string text = session?.Source.PlainText ?? string.Empty;
            if (session is null || text.Length == 0)
            {
                e.Cancel = true;
                return;
            }

            DataPackageOperation operations = CanvasEditorDropEffects.ToOperations(session.Allowed);
            e.Data.SetText(text.Replace(EditorLineBreak, WindowsLineBreak, StringComparison.Ordinal));
            e.Data.RequestedOperation = operations;
            e.AllowedOperations = operations;
            e.DragUI.SetContentFromDataPackage();
        });
    }

    private async void OnDropEnter(object sender, DragEventArgs e)
    {
        Guard(DropReset);
        await DropAcceptWithDeferralAsync(e);
    }

    private async void OnDropOver(object sender, DragEventArgs e)
    {
        await DropAcceptWithDeferralAsync(e);
    }

    private void OnDropLeave(object sender, DragEventArgs e)
    {
        Guard(DropReset);
    }

    private async void OnDropReceived(object sender, DragEventArgs e)
    {
        DragOperationDeferral deferral = e.GetDeferral();
        try
        {
            await GuardAsync(() => DropCompleteAsync(e));
        }
        finally
        {
            deferral.Complete();
            Guard(DropReset);
        }
    }

    // What files hold is only known asynchronously, so the answer is given through a deferral.
    private async Task DropAcceptWithDeferralAsync(DragEventArgs e)
    {
        DragOperationDeferral deferral = e.GetDeferral();
        try
        {
            await GuardAsync(() => DropAcceptAsync(e));
        }
        finally
        {
            deferral.Complete();
        }
    }

    private async Task DropAcceptAsync(DragEventArgs e)
    {
        int sequence = dropSequence;
        e.Handled = true;
        DataPackageView view = e.DataView;
        Point point = e.GetPosition(Surface);
        EditHitResult hit = HitTestSurface(point);
        EditDropEffect effect = DropChooseEffect(e, hit.Position, dragSession);
        bool isAcceptable = view.Contains(StandardDataFormats.Text) || await DropClassifyAsync(view) != FileDropKind.None;

        // The drag may have left, or another one entered, while the data was inspected.
        if (sequence != dropSequence)
        {
            return;
        }

        EditDropEffect accepted = isAcceptable ? effect : EditDropEffect.None;
        e.AcceptedOperation = CanvasEditorDropEffects.ToOperations(accepted);
        DropShowFeedback(point, hit, accepted, isAcceptable && !IsEditingSuspended);
    }

    private async Task DropCompleteAsync(DragEventArgs e)
    {
        e.Handled = true;
        DataPackageView view = e.DataView;
        EditHitResult hit = HitTestSurface(e.GetPosition(Surface));
        CanvasEditorDragSession? session = DropFindIntactSession();
        bool carriesText = view.Contains(StandardDataFormats.Text);
        EditDropEffect chosen = DropChooseEffect(e, hit.Position, session);
        FileDropKind kind = carriesText ? FileDropKind.None : await DropClassifyAsync(view);
        EditDropEffect effect = carriesText || kind != FileDropKind.None ? chosen : EditDropEffect.None;
        e.AcceptedOperation = CanvasEditorDropEffects.ToOperations(effect);
        if (effect == EditDropEffect.None)
        {
            return;
        }

        if (session is not null)
        {
            DropApplyOwn(session, hit.Position, effect);
        }
        else if (carriesText)
        {
            DropApplyText(await view.GetTextAsync(), hit.Position, effect);
        }
        else if (kind == FileDropKind.Files)
        {
            DropApplyText(await fileDropReader.ReadTextAsync(view), hit.Position, effect);
        }
        else
        {
            await DropInsertImagesAsync(view, hit.Position);
        }
    }

    // A drag whose text changed in the meantime is no longer trusted and is dropped like text from elsewhere.
    private CanvasEditorDragSession? DropFindIntactSession()
    {
        CanvasEditorDragSession? session = dragSession;
        return session is not null && session.Source.IsIntactIn(document) ? session : null;
    }

    private EditDropEffect DropChooseEffect(DragEventArgs e, int position, CanvasEditorDragSession? session)
    {
        EditDropEffect allowed = session?.Allowed ?? CanvasEditorDropEffects.FromOperations(e.AllowedOperations);
        if (FileDropFormats.IsFileDrag(e.DataView))
        {
            return EditDropPolicy.ChooseForFiles(allowed, IsEditingSuspended);
        }

        EditDropContext context = new(
            allowed,
            session is not null,
            e.Modifiers.HasFlag(DragDropModifiers.Control),
            IsEditingSuspended,
            session?.Source.IsOverOrigin(position) == true);
        return EditDropPolicy.Choose(context);
    }

    private async Task<FileDropKind> DropClassifyAsync(DataPackageView view)
    {
        if (dropFileKind is { } known)
        {
            return known;
        }

        int sequence = dropSequence;
        FileDropKind kind = await fileDropReader.ClassifyAsync(view);
        if (sequence == dropSequence)
        {
            dropFileKind = kind;
        }

        return kind;
    }

    private void DropApplyOwn(CanvasEditorDragSession session, int position, EditDropEffect effect)
    {
        DropApplyPlan(EditDropPlan.Create(document.Length, session.Source, position, effect));
        if (effect == EditDropEffect.Move)
        {
            session.MarkMoveDropped();
        }
    }

    private void DropApplyText(string text, int position, EditDropEffect effect)
    {
        DropApplyPlan(EditDropPlan.Create(document.Length, EditDropSource.FromOutside(text), position, effect));
    }

    private void DropApplyPlan(EditDropPlan plan)
    {
        if (plan.IsEmpty || IsEditingSuspended)
        {
            return;
        }

        ClearMarks();
        ApplyProgrammatic(plan.Changes, plan.SelectionAfter);
    }

    private async Task DropInsertImagesAsync(DataPackageView view, int position)
    {
        IReadOnlyList<IRandomAccessStream> streams = await ScratchEditorImageSource.OpenImagesAsync(view);
        await ImageInsertAllAtAsync(streams, position);
    }

    private void DropShowFeedback(Point point, EditHitResult hit, EditDropEffect effect, bool isActive)
    {
        dropLastPoint = point;
        dropIsActive = isActive;
        bool isChanged = dropIndicator.Set(effect == EditDropEffect.None ? null : hit);
        if (!isActive)
        {
            dropAutoScrollTimer.Stop();
        }
        else if (!dropAutoScrollTimer.IsRunning)
        {
            dropAutoScrollTimer.Start();
        }

        if (isChanged)
        {
            Surface.Invalidate();
        }
    }

    private void OnDropAutoScrollTick(DispatcherQueueTimer sender, object args)
    {
        Guard(() =>
        {
            if (!dropIsActive)
            {
                dropAutoScrollTimer.Stop();
                return;
            }

            double verticalStep = EditAutoScroll.GetStep(dropLastPoint.Y, surfaceHeight, AutoScrollEdgeBand, AutoScrollMaxStep);
            double horizontalStep = isWordWrapEnabled ? 0 : EditAutoScroll.GetStep(dropLastPoint.X, surfaceWidth, AutoScrollEdgeBand, AutoScrollMaxStep);
            if (verticalStep != 0 || horizontalStep != 0)
            {
                ScrollBy(horizontalStep, verticalStep);
                DropFollowScroll();
            }
        });
    }

    // The text under a stationary pointer changes while the view scrolls, so a visible indicator moves with it.
    private void DropFollowScroll()
    {
        if (!dropIndicator.IsVisible)
        {
            return;
        }

        EditHitResult hit = HitTestSurface(dropLastPoint);
        bool isOverOrigin = dragSession?.Source.IsOverOrigin(hit.Position) == true;
        dropIndicator.Set(isOverOrigin ? null : hit);
        Surface.Invalidate();
    }

    private void DropReset()
    {
        dropSequence++;
        dropIsActive = false;
        dropFileKind = null;
        dropAutoScrollTimer.Stop();
        if (dropIndicator.Set(null))
        {
            Surface.Invalidate();
        }
    }
}
