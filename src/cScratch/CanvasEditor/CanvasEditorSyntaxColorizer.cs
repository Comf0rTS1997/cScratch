using cScratch.Core.Editing;
using cScratch.Core.Syntax;
using Microsoft.UI.Xaml;
using Windows.UI;

namespace cScratch.Editor;

/// <summary>Turns the cached syntax spans of the visible text into the token colours of the current theme.</summary>
internal sealed class CanvasEditorSyntaxColorizer
{
    private readonly ScratchEditorPalette palette;
    private readonly EditSyntaxSpanCache cache = new();

    public CanvasEditorSyntaxColorizer(ScratchEditorPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        this.palette = palette;
    }

    public void Invalidate()
    {
        cache.Invalidate();
    }

    /// <summary>Adds the coloured tokens inside the document range [start, end) to the spans.</summary>
    public void Collect(ISyntaxHighlighter highlighter, EditDocument document, ElementTheme theme, int start, int end, List<CanvasEditorColorSpan> spans)
    {
        IReadOnlyList<SyntaxSpan> tokens = cache.GetSpans(highlighter, document, start, end);
        if (tokens.Count == 0)
        {
            return;
        }

        IReadOnlyDictionary<SyntaxTokenType, Color> colors = palette.GetColors(theme);
        foreach (SyntaxSpan token in tokens)
        {
            spans.Add(new CanvasEditorColorSpan(token.Start, token.Start + token.Length, colors[token.Type]));
        }
    }
}
