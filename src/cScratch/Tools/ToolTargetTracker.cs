using System.Diagnostics.CodeAnalysis;
using cScratch.Core.Scripting;
using cScratch.Editor;
using cScratch.Services;

namespace cScratch.Tools;

/// <summary>Follows what a tool page would work on, the single selection or the whole text, and captures and replaces it on request.</summary>
public sealed class ToolTargetTracker
{
    private const string SeveralSelectionsText = "Several selections. This tool works on one selection or the whole text.";
    private const string SelectionLabel = "Selection";
    private const string WholeTextLabel = "Whole text";

    private readonly IEditorHost editorHost;
    private IScratchEditorSurface? surface;
    private TargetKey? lastKey;

    public ToolTargetTracker(IEditorHost editorHost)
    {
        this.editorHost = editorHost;
        Description = string.Empty;
    }

    /// <summary>Raised on the UI thread when the target, meaning the selection, the marks or the text, changed, once Start has been called.</summary>
    public event EventHandler? Changed;

    public string Description { get; private set; }

    /// <summary>False while several selections exist, because no tool can work on those.</summary>
    public bool HasSingleTarget { get; private set; }

    /// <summary>Characters in the single target, known without reading the text; zero when there is no single target.</summary>
    public int TargetLength { get; private set; }

    public void Start()
    {
        if (surface is not null)
        {
            return;
        }

        surface = editorHost.Surface;
        surface.SelectionsChanged += OnSelectionsChanged;
        surface.CaretMoved += OnCaretMoved;
        Refresh(surface, true);
    }

    public void Stop()
    {
        if (surface is null)
        {
            return;
        }

        surface.SelectionsChanged -= OnSelectionsChanged;
        surface.CaretMoved -= OnCaretMoved;
        surface = null;
        lastKey = null;
    }

    /// <summary>Reads the target and the text version now, so a result can be applied to exactly this text later.</summary>
    public ToolTargetSnapshot Capture()
    {
        if (!TryCapture(out ToolTargetSnapshot? snapshot))
        {
            throw new ToolTargetException(ToolMessages.SingleTarget);
        }

        return snapshot;
    }

    public bool TryCapture([NotNullWhen(true)] out ToolTargetSnapshot? snapshot)
    {
        IScratchEditorSurface editor = editorHost.Surface;

        // The version is read before the text, so an edit in between makes the result fail rather than land on the wrong text.
        long textVersion = editor.TextVersion;
        if (!ToolTarget.TryCreate(editor.CaptureInput(), out ToolTarget target))
        {
            snapshot = null;
            return false;
        }

        snapshot = new ToolTargetSnapshot(target, textVersion);
        return true;
    }

    /// <summary>Puts the text in place of the snapshot's target, and fails when the editor text changed since the snapshot.</summary>
    public void Replace(ToolTargetSnapshot snapshot, string text)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(text);
        IScratchEditorSurface editor = editorHost.Surface;
        if (!editor.TryApplyReplacements([new ScriptReplacement(snapshot.Target.Span, text)], snapshot.TextVersion))
        {
            throw new ToolTargetException(ToolMessages.TextChanged);
        }
    }

    private static string Describe(string label, int length)
    {
        return $"{label}, {length:N0} {(length == 1 ? "character" : "characters")}";
    }

    /// <summary>Identifies the target from cheap editor properties, so a caret move that leaves the target alone costs nothing more.</summary>
    private static TargetKey CreateKey(int selectionCount, ScratchEditorCaretInfo caret, long textVersion)
    {
        // The whole text and a mark do not depend on where the caret is; only an edit or SelectionsChanged alters them.
        bool isCurrentSelection = selectionCount == 1 && caret.SelectionLength > 0;
        return isCurrentSelection
            ? new TargetKey(selectionCount, textVersion, caret.Line, caret.Column, caret.SelectionLength)
            : new TargetKey(selectionCount, textVersion, 0, 0, 0);
    }

    private void OnSelectionsChanged(object? sender, EventArgs e)
    {
        if (surface is null)
        {
            return;
        }

        // Marks were added or cleared, which the cheap key cannot see, so the target is read again.
        Refresh(surface, true);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnCaretMoved(object? sender, EventArgs e)
    {
        if (surface is null)
        {
            return;
        }

        if (Refresh(surface, false))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Returns whether the target changed; a forced refresh always reads it again and reports a change.</summary>
    private bool Refresh(IScratchEditorSurface editor, bool force)
    {
        int selectionCount = editor.SelectionCount;
        ScratchEditorCaretInfo caret = editor.GetCaretInfo();
        TargetKey key = CreateKey(selectionCount, caret, editor.TextVersion);
        if (!force && key == lastKey)
        {
            return false;
        }

        lastKey = key;
        Apply(editor, selectionCount, caret);
        return true;
    }

    private void Apply(IScratchEditorSurface editor, int selectionCount, ScratchEditorCaretInfo caret)
    {
        if (selectionCount > 1)
        {
            HasSingleTarget = false;
            TargetLength = 0;
            Description = SeveralSelectionsText;
            return;
        }

        HasSingleTarget = true;
        if (selectionCount == 0)
        {
            TargetLength = caret.CharacterCount;
            Description = Describe(WholeTextLabel, TargetLength);
            return;
        }

        // One selection and a non-empty current selection means it is the current one; otherwise it is a mark.
        TargetLength = caret.SelectionLength > 0 ? caret.SelectionLength : editor.CaptureSelections()[0].Text.Length;
        Description = Describe(SelectionLabel, TargetLength);
    }

    private readonly record struct TargetKey(int SelectionCount, long TextVersion, int Line, int Column, int SelectionLength);
}
