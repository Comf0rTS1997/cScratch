using cScratch.Core.Syntax;

namespace cScratch.Core.Editing;

/// <summary>Lexes a line-aligned window around the visible text and reuses its spans until the text, the highlighter or the view leaves it.</summary>
public sealed class EditSyntaxSpanCache
{
    /// <summary>Lines lexed above and below the visible text, so scrolling a little costs nothing.</summary>
    public const int MarginLines = 40;

    public const int MaxMarginCharacters = 20_000;

    /// <summary>Lines lexed above the window whose spans are dropped, so a token that starts above the window still colours its visible part.</summary>
    public const int ContextLines = 200;

    public const int MaxContextCharacters = 20_000;

    /// <summary>Without wrapping a row is a whole line, so the far end of a huge line is left uncoloured instead of lexed.</summary>
    public const int MaxVisibleCharacters = 50_000;

    private CachedSpans? cached;

    public void Invalidate()
    {
        cached = null;
    }

    /// <summary>Spans inside the document range [start, end) in document coordinates, ascending and clipped to the range; lexes only when the cached window does not fit.</summary>
    public IReadOnlyList<SyntaxSpan> GetSpans(ISyntaxHighlighter highlighter, EditDocument document, int start, int end)
    {
        ArgumentNullException.ThrowIfNull(highlighter);
        ArgumentNullException.ThrowIfNull(document);
        int from = Math.Clamp(start, 0, document.Length);
        int to = Math.Clamp(end, from, document.Length);
        if (to == from)
        {
            return [];
        }

        EditTextWindow visible = new(from, Math.Min(to, from + MaxVisibleCharacters));
        CachedSpans spans = cached is { } current && current.Covers(highlighter, document.Version, visible)
            ? current
            : Lex(highlighter, document, visible);
        return EditSyntaxWindow.Clip(spans.Spans, 0, new EditTextWindow(from, to));
    }

    private CachedSpans Lex(ISyntaxHighlighter highlighter, EditDocument document, EditTextWindow visible)
    {
        EditLineTable lines = document.Lines;
        EditTextWindow window = EditSyntaxLexWindow.Around(lines, visible.Start, visible.End, MarginLines, MaxMarginCharacters);
        EditTextWindow lexed = EditSyntaxLexWindow.ExtendBefore(lines, window, ContextLines, MaxContextCharacters);
        IReadOnlyList<SyntaxSpan> found = highlighter.Highlight(document.GetText(lexed.Start, lexed.Length));
        CachedSpans result = new(highlighter, document.Version, window, EditSyntaxWindow.Clip(found, lexed.Start, window));
        cached = result;
        return result;
    }

    private sealed record CachedSpans(ISyntaxHighlighter Highlighter, long TextVersion, EditTextWindow Window, IReadOnlyList<SyntaxSpan> Spans)
    {
        public bool Covers(ISyntaxHighlighter highlighter, long textVersion, EditTextWindow visible)
        {
            return ReferenceEquals(Highlighter, highlighter) && TextVersion == textVersion && Window.Contains(visible);
        }
    }
}
