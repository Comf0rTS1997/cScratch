namespace cScratch.Core.Scripting;

public readonly record struct ScriptTextSpan(int Start, int Length)
{
    public int End => Start + Length;
}
