using cScratch.Core.Scripting;

namespace cScratch.Editor;

public interface IScratchEditorSurface
{
    /// <summary>Raised when marks are added or cleared or the current selection becomes empty or non-empty.</summary>
    event EventHandler? SelectionsChanged;

    /// <summary>Raised on the UI thread when an editor event handler fails, instead of letting the exception end the process.</summary>
    event EventHandler<Exception>? OperationFailed;

    /// <summary>Raised when ZoomFactor changes.</summary>
    event EventHandler? ZoomChanged;

    /// <summary>Raised when the caret or the selection moves.</summary>
    event EventHandler? CaretMoved;

    /// <summary>Raised when the user asks to read the text or barcodes in an image.</summary>
    event EventHandler<ScratchEditorImage>? ImageReadRequested;

    /// <summary>Raised when the user picks "Compare selections" in the editor's context menu, which only offers it for two or more selections.</summary>
    event EventHandler? CompareRequested;

    /// <summary>Text size multiplier; 1.0 is 100 percent.</summary>
    double ZoomFactor { get; set; }

    /// <summary>Wraps long lines at the editor width when true, the default; otherwise lines scroll horizontally.</summary>
    bool IsWordWrapEnabled { get; set; }

    /// <summary>Number of marks plus one when the current selection is non-empty.</summary>
    int SelectionCount { get; }

    /// <summary>Changes on every text change, typed or applied by code; never changes for formatting.</summary>
    long TextVersion { get; }

    /// <summary>Returns all marks and the current selection, sorted ascending with overlaps merged.</summary>
    ScriptInput CaptureInput();

    /// <summary>Returns marks plus the current non-empty selection in creation order, each with its colour index.</summary>
    IReadOnlyList<ScratchEditorSelection> CaptureSelections();

    ScratchEditorCaretInfo GetCaretInfo();

    /// <summary>Returns the images inside the selections, or all images when nothing is selected.</summary>
    IReadOnlyList<ScratchEditorImage> CaptureImages();

    /// <summary>Returns every image in document order, whatever is selected.</summary>
    IReadOnlyList<ScratchEditorImage> CaptureAllImages();

    /// <summary>Highlights the matches in view, selects the current one and scrolls it to the centre above the bottom padding; an index outside the list only highlights.</summary>
    void ShowFindMatches(IReadOnlyList<ScriptTextSpan> matches, int currentIndex);

    void ClearFindMatches();

    /// <summary>Extra room below the text so the last lines can scroll above a floating bar; the gutter stays aligned to the top.</summary>
    double ExtraBottomPadding { get; set; }

    /// <summary>Inserts the image at the caret as a single undo step.</summary>
    Task InsertImageAsync(Windows.Storage.Streams.IRandomAccessStream stream);

    /// <summary>Applies all replacements as a single undo step and clears the marks.</summary>
    void ApplyReplacements(IReadOnlyList<ScriptReplacement> replacements);

    /// <summary>Applies nothing and returns false when TextVersion differs from expectedTextVersion; otherwise same as ApplyReplacements.</summary>
    bool TryApplyReplacements(IReadOnlyList<ScriptReplacement> replacements, long expectedTextVersion);

    /// <summary>Replaces the whole document as a single undo step and clears the marks.</summary>
    void ReplaceAll(string text);

    /// <summary>Makes the editor read-only until every returned handle is disposed; handles nest and may be disposed on any thread.</summary>
    IDisposable SuspendEditing();

    void FocusEditor();
}
