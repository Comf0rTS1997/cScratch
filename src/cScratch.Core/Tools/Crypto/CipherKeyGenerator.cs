using System.Security.Cryptography;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Core.Tools.Crypto;

public sealed class CipherKeyGenerator : ICipherKeyGenerator
{
    private const int Rsa2048 = 2048;
    private const int Rsa3072 = 3072;
    private const int Rsa4096 = 4096;
    private const int MinRandomBytes = 1;
    private const int MaxRandomBytes = 1024;

    public IReadOnlyList<int> RsaKeySizes { get; } = [Rsa2048, Rsa3072, Rsa4096];

    public string GenerateRandomBytes(int lengthBytes, ToolEncodingFormat format)
    {
        if (lengthBytes is < MinRandomBytes or > MaxRandomBytes)
        {
            throw new CipherException($"Random values must be {MinRandomBytes} to {MaxRandomBytes} bytes long.");
        }

        byte[] bytes = RandomNumberGenerator.GetBytes(lengthBytes);
        try
        {
            return ToolEncodingConverter.Format(bytes, format);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public CipherRsaKeyPair GenerateRsaKeyPair(int keySizeBits)
    {
        if (!RsaKeySizes.Contains(keySizeBits))
        {
            throw new CipherException($"RSA key size must be one of {string.Join(", ", RsaKeySizes)} bits.");
        }

        using RSA rsa = RSA.Create(keySizeBits);
        return new CipherRsaKeyPair(rsa.ExportSubjectPublicKeyInfoPem(), rsa.ExportPkcs8PrivateKeyPem());
    }
}
