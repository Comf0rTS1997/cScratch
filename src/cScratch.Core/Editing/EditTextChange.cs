namespace cScratch.Core.Editing;

/// <summary>Single contiguous change: OldLength characters at Start were replaced by NewLength characters.</summary>
public readonly record struct EditTextChange(int Start, int OldLength, int NewLength)
{
    public bool IsEmpty => OldLength == 0 && NewLength == 0;
}
