using cScratch.Core.Tools.Encodings;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Repeating-key XOR; the same operation encrypts and decrypts.</summary>
internal sealed class CipherXorEngine : CipherEngine
{
    public override string Encrypt(CipherDescriptor descriptor, CipherRequest request, string text)
    {
        byte[] data = CipherFieldCodec.Parse(text, request.PlaintextEncoding, CipherFieldCodec.InputLabel);
        byte[] result = Xor(data, ParseKey(request));
        return ToolEncodingConverter.Format(result, request.CiphertextFormat);
    }

    public override string Decrypt(CipherDescriptor descriptor, CipherRequest request, string text)
    {
        byte[] data = CipherFieldCodec.ParseCiphertext(text, request.CiphertextFormat);
        byte[] result = Xor(data, ParseKey(request));
        return CipherFieldCodec.FormatPlaintext(result, request.PlaintextEncoding);
    }

    public override void Validate(CipherDescriptor descriptor, CipherRequest request, CipherDirection? direction, ICollection<string> problems)
    {
        if (string.IsNullOrEmpty(request.Key))
        {
            problems.Add("Enter a key.");
            return;
        }

        if (CipherFieldCodec.TryParse(request.Key, request.KeyEncoding, CipherFieldCodec.KeyLabel, problems, out byte[] key) && key.Length == 0)
        {
            problems.Add("The key must contain at least one byte.");
        }
    }

    private static byte[] ParseKey(CipherRequest request)
    {
        return CipherFieldCodec.Parse(request.Key, request.KeyEncoding, CipherFieldCodec.KeyLabel);
    }

    private static byte[] Xor(byte[] data, byte[] key)
    {
        byte[] result = new byte[data.Length];
        for (int index = 0; index < data.Length; index++)
        {
            result[index] = (byte)(data[index] ^ key[index % key.Length]);
        }

        return result;
    }
}
