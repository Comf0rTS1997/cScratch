namespace cScratch.Core.Tools.Crypto;

/// <summary>ROT47 over the 94 printable ASCII characters; it is its own inverse.</summary>
internal sealed class CipherRot47Engine : CipherClassicalEngine
{
    private const char FirstPrintable = '!';
    private const char LastPrintable = '~';
    private const int PrintableCount = LastPrintable - FirstPrintable + 1;
    private const int Rotation = PrintableCount / 2;

    protected override string Transform(CipherRequest request, string text, bool encrypt)
    {
        return string.Create(text.Length, text, static (output, source) =>
        {
            for (int index = 0; index < output.Length; index++)
            {
                char value = source[index];
                output[index] = value is >= FirstPrintable and <= LastPrintable
                    ? (char)(FirstPrintable + ((value - FirstPrintable + Rotation) % PrintableCount))
                    : value;
            }
        });
    }
}
