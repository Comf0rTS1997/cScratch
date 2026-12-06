using cScratch.Core.Editing;
using cScratch.Core.Settings;
using cScratch.FileDrop;
using cScratch.Services;
using Microsoft.Graphics.Canvas;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.System;
using Windows.UI.Core;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;

namespace cScratch.Editor;

/// <summary>Plain-text editor that lays out and draws its text itself with Win2D, so whitespace marks, tabs and highlights are part of the rendering and not overlays.</summary>
public sealed partial class CanvasEditor : UserControl, IScratchEditorSurface, IEditorEditActions
{
    /// <summary>Single switch for the line-number gutter, which is on until the settings turn it off.</summary>
    private const bool DefaultLineNumberGutterEnabled = true;

    private readonly EditDocument document;
    private readonly CanvasEditorTextMeasurer measurer;
    private readonly EditLayoutMap layoutMap;
    private readonly IFileDropReader fileDropReader;
    private EditCaret caret = EditCaret.At(0);
    private bool isFocused;

    public CanvasEditor(IFileDropReader fileDropReader)
    {
        ArgumentNullException.ThrowIfNull(fileDropReader);
        this.fileDropReader = fileDropReader;
        InitializeComponent();
        FocusVisualPrimaryThickness = new Thickness(0);
        FocusVisualSecondaryThickness = new Thickness(0);
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.IBeam);
        document = new EditDocument(new EditHistory(EditHistoryOptions.Default, TimeProvider.System));
        measurer = new CanvasEditorTextMeasurer(CanvasDevice.GetSharedDevice(), editorFont.FamilyChain, baseFontSize * zoomFactor);
        UpdateGutterWidth();
        layoutMap = new EditLayoutMap(document, measurer, CreateLayoutOptions());
        layoutMap.HeightChanged += OnParagraphHeightChanged;
        document.Changed += OnDocumentChanged;
        caretBlinkTimer = CreateTimer(ScratchEditorCaretMetrics.FallbackBlinkMilliseconds, true, OnCaretBlinkTick);
        autoScrollTimer = CreateTimer(AutoScrollIntervalMilliseconds, true, OnAutoScrollTick);
        InitializeMarks();
        InitializeFind();
        InitializeImages();
        InitializeSyntax();
        InitializeContextMenu();
        InitializeDragDrop();
        InitializeAutomation();
    }

    /// <summary>Selection of the caret: an empty one is the caret itself.</summary>
    private EditSelection Selection => caret.Selection;

    private static bool IsKeyDown(VirtualKey key)
    {
        return InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
    }

    private DispatcherQueueTimer CreateTimer(int intervalMilliseconds, bool isRepeating, Windows.Foundation.TypedEventHandler<DispatcherQueueTimer, object> tick)
    {
        DispatcherQueueTimer timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(intervalMilliseconds);
        timer.IsRepeating = isRepeating;
        timer.Tick += tick;
        return timer;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Guard(() =>
        {
            StartTextInput();
            Surface.Invalidate();
        });
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Guard(() =>
        {
            caretBlinkTimer.Stop();
            autoScrollTimer.Stop();
            StopTextInput();
        });
    }

    // Theme brushes may not be re-resolved yet when this fires, so the repaint waits for the dispatcher.
    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        Guard(() => DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => Guard(Surface.Invalidate)));
    }

    // Something focused the editor itself, so the focus moves on to the input text box that receives the typing.
    private void OnRootGotFocus(object sender, RoutedEventArgs e)
    {
        Guard(() =>
        {
            if (ReferenceEquals(e.OriginalSource, this))
            {
                FocusInput(FocusState.Programmatic);
            }
        });
    }

    // The keyboard focus is on the input text box, so its focus events are the editor's.
    private void OnGotFocus(object sender, RoutedEventArgs e)
    {
        Guard(() =>
        {
            isFocused = true;
            ResetCaretBlink();
            Surface.Invalidate();
            NotifyAutomationFocus();
        });
    }

    private void OnLostFocus(object sender, RoutedEventArgs e)
    {
        Guard(() =>
        {
            isFocused = false;
            textInput?.FocusLeave();
            caretBlinkTimer.Stop();
            Surface.Invalidate();
        });
    }
}
