namespace cScratch.Core.Tools.Crypto;

/// <summary>Atbash mirrors the alphabet (A to Z, B to Y); it is its own inverse.</summary>
internal sealed class CipherAtbashEngine : CipherClassicalEngine
{
    protected override string Transform(CipherRequest request, string text, bool encrypt)
    {
        return string.Create(text.Length, text, static (output, source) =>
        {
            for (int index = 0; index < output.Length; index++)
            {
                output[index] = Mirror(source[index]);
            }
        });
    }

    private static char Mirror(char value)
    {
        if (!char.IsAsciiLetter(value))
        {
            return value;
        }

        char first = char.IsAsciiLetterUpper(value) ? 'A' : 'a';
        return (char)(first + (AlphabetLength - 1 - (value - first)));
    }
}
