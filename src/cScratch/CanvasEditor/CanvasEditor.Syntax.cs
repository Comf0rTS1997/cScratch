using cScratch.Core.Syntax;
using Microsoft.UI.Xaml;

namespace cScratch.Editor;

/// <summary>Syntax colouring: token colours for the visible text, lexed from a cached window around it.</summary>
public sealed partial class CanvasEditor
{
    private readonly CanvasEditorSyntaxColorizer syntaxColorizer = new(new ScratchEditorPalette(Application.Current.Resources));
    private ISyntaxHighlighter? syntaxHighlighter;

    /// <summary>Colours the text by token type; null leaves it in the body colour. Set it on the UI thread.</summary>
    public ISyntaxHighlighter? Highlighter
    {
        get => syntaxHighlighter;
        set
        {
            syntaxHighlighter = value;
            syntaxColorizer.Invalidate();
            Surface.Invalidate();
        }
    }

    partial void CollectColorSpans(int start, int end, List<CanvasEditorColorSpan> spans)
    {
        if (syntaxHighlighter is not { } highlighter)
        {
            return;
        }

        syntaxColorizer.Collect(highlighter, document, ActualTheme, start, end, spans);
    }
}
