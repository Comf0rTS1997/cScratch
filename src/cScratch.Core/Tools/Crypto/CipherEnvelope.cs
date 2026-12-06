namespace cScratch.Core.Tools.Crypto;

/// <summary>The envelope layout salt || IV or nonce || ciphertext || tag, where only generated parts are present.</summary>
internal sealed record CipherEnvelope(byte[] Salt, byte[] Iv, byte[] Body)
{
    public static byte[] Pack(byte[] salt, byte[] iv, byte[] body)
    {
        if (salt.Length == 0 && iv.Length == 0)
        {
            return body;
        }

        byte[] packed = new byte[salt.Length + iv.Length + body.Length];
        salt.CopyTo(packed, 0);
        iv.CopyTo(packed, salt.Length);
        body.CopyTo(packed, salt.Length + iv.Length);
        return packed;
    }

    public static CipherEnvelope Unpack(byte[] data, int saltBytes, int ivBytes)
    {
        int headerBytes = saltBytes + ivBytes;
        if (headerBytes == 0)
        {
            return new CipherEnvelope([], [], data);
        }

        if (data.Length < headerBytes)
        {
            throw new CipherException($"The ciphertext is too short: it should start with {DescribeHeader(saltBytes, ivBytes)}. Check that the settings match the ones used to encrypt.");
        }

        return new CipherEnvelope(data[..saltBytes], data[saltBytes..headerBytes], data[headerBytes..]);
    }

    private static string DescribeHeader(int saltBytes, int ivBytes)
    {
        string salt = $"a {saltBytes}-byte salt";
        string iv = $"a {ivBytes}-byte IV or nonce";
        if (saltBytes == 0)
        {
            return iv;
        }

        return ivBytes == 0 ? salt : $"{salt} and {iv}";
    }
}
