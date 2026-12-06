using Windows.UI;

namespace cScratch.Editor;

/// <summary>Text colour for the document range [Start, End), such as a syntax token.</summary>
internal readonly record struct CanvasEditorColorSpan(int Start, int End, Color Color);
