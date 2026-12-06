using cScratch.Core.Tools.Encodings;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Creates random keys, IVs and RSA key pairs for the dialog's "generate" buttons.</summary>
public interface ICipherKeyGenerator
{
    IReadOnlyList<int> RsaKeySizes { get; }

    /// <summary>Cryptographically secure random bytes in the given text form.</summary>
    string GenerateRandomBytes(int lengthBytes, ToolEncodingFormat format);

    CipherRsaKeyPair GenerateRsaKeyPair(int keySizeBits);
}
