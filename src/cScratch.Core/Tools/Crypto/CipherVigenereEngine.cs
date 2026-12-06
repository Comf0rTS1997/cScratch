namespace cScratch.Core.Tools.Crypto;

/// <summary>Vigenère cipher; the keyword advances only on letters so punctuation and spaces pass through.</summary>
internal sealed class CipherVigenereEngine : CipherClassicalEngine
{
    public override void Validate(CipherDescriptor descriptor, CipherRequest request, CipherDirection? direction, ICollection<string> problems)
    {
        if (string.IsNullOrEmpty(request.Keyword))
        {
            problems.Add("Enter a keyword.");
            return;
        }

        if (!request.Keyword.All(char.IsAsciiLetter))
        {
            problems.Add("The keyword may contain only the letters A to Z.");
        }
    }

    protected override string Transform(CipherRequest request, string text, bool encrypt)
    {
        int[] shifts = [.. request.Keyword.Select(letter => char.ToUpperInvariant(letter) - 'A')];
        char[] output = new char[text.Length];
        int keyIndex = 0;
        for (int index = 0; index < text.Length; index++)
        {
            char value = text[index];
            if (!char.IsAsciiLetter(value))
            {
                output[index] = value;
                continue;
            }

            int shift = shifts[keyIndex];
            output[index] = ShiftLetter(value, encrypt ? shift : -shift);
            keyIndex = (keyIndex + 1) % shifts.Length;
        }

        return new string(output);
    }
}
