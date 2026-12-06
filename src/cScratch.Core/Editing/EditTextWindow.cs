namespace cScratch.Core.Editing;

/// <summary>Half-open character range [Start, End) of the document that gets lexed or painted.</summary>
public readonly record struct EditTextWindow(int Start, int End)
{
    public int Length => End - Start;

    public bool Contains(EditTextWindow other)
    {
        return other.Start >= Start && other.End <= End;
    }
}
