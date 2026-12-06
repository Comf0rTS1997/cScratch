namespace cScratch.Core.Tools.Crypto;

/// <summary>Caesar shift with the user's shift, or ROT13 when built with a fixed shift.</summary>
internal sealed class CipherCaesarEngine : CipherClassicalEngine
{
    private readonly int? fixedShift;

    public CipherCaesarEngine()
    {
        fixedShift = null;
    }

    public CipherCaesarEngine(int fixedShift)
    {
        this.fixedShift = fixedShift;
    }

    protected override string Transform(CipherRequest request, string text, bool encrypt)
    {
        int shift = WrapToAlphabet(fixedShift ?? request.Shift);
        int applied = encrypt ? shift : AlphabetLength - shift;
        return string.Create(text.Length, (text, applied), static (output, state) =>
        {
            for (int index = 0; index < output.Length; index++)
            {
                output[index] = ShiftLetter(state.text[index], state.applied);
            }
        });
    }
}
