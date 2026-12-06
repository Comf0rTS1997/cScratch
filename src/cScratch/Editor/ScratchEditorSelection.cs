using cScratch.Core.Scripting;

namespace cScratch.Editor;

/// <summary>One marked or current selection; ColorIndex picks ScratchMark{ColorIndex}Brush from the palette.</summary>
public sealed record ScratchEditorSelection(ScriptTextSpan Span, string Text, int ColorIndex)
{
    /// <summary>Number of ScratchMark colours; indices cycle through them.</summary>
    public const int ColorCount = 6;
}
