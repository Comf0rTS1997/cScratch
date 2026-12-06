using cScratch.Core.Scripting;

namespace cScratch.Tools;

/// <summary>The text a tool works on and the span its result replaces.</summary>
public sealed record ToolTarget(ScriptTextSpan Span, string Text, bool IsSelection)
{
    /// <summary>Uses the single selection, or the whole text when nothing is selected; fails for several selections.</summary>
    public static bool TryCreate(ScriptInput input, out ToolTarget target)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Selections.Count > 1)
        {
            target = new ToolTarget(default, string.Empty, false);
            return false;
        }

        if (input.Selections.Count == 0)
        {
            target = new ToolTarget(new ScriptTextSpan(0, input.FullText.Length), input.FullText, false);
            return true;
        }

        ScriptTextSpan span = input.Selections[0];
        target = new ToolTarget(span, input.FullText.Substring(span.Start, span.Length), true);
        return true;
    }
}
