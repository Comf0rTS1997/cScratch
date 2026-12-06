using Windows.UI;

namespace cScratch.Editor;

/// <summary>The colours the canvas editor draws with, read from its theme swatches so they follow the current theme.</summary>
internal sealed record CanvasEditorColors(
    Color Body,
    Color SelectionBackground,
    Color SelectionText,
    Color GutterBackground,
    Color GutterText,
    Color GutterSeparator,
    Color Accent,
    Color FindMatch,
    Color FindCurrent,
    Color InvisibleSpace,
    Color InvisibleUnusual,
    Color InvisibleChar,
    Color InvisibleCharBox,
    IReadOnlyList<Color> Marks);
