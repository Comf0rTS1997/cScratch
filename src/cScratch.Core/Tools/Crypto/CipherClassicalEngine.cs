namespace cScratch.Core.Tools.Crypto;

/// <summary>Base for pen-and-paper ciphers that map text to text and ignore byte encodings.</summary>
internal abstract class CipherClassicalEngine : CipherEngine
{
    protected const int AlphabetLength = 26;

    public override string Encrypt(CipherDescriptor descriptor, CipherRequest request, string text)
    {
        return Transform(request, text, true);
    }

    public override string Decrypt(CipherDescriptor descriptor, CipherRequest request, string text)
    {
        return Transform(request, text, false);
    }

    public override void Validate(CipherDescriptor descriptor, CipherRequest request, CipherDirection? direction, ICollection<string> problems)
    {
        // Fixed-alphabet ciphers such as ROT13 have no settings to check.
    }

    protected abstract string Transform(CipherRequest request, string text, bool encrypt);

    /// <summary>Shifts an ASCII letter within its case and leaves every other character alone.</summary>
    protected static char ShiftLetter(char value, int shift)
    {
        if (!char.IsAsciiLetter(value))
        {
            return value;
        }

        char first = char.IsAsciiLetterUpper(value) ? 'A' : 'a';
        return (char)(first + WrapToAlphabet(value - first + shift));
    }

    protected static int WrapToAlphabet(int value)
    {
        return ((value % AlphabetLength) + AlphabetLength) % AlphabetLength;
    }
}
