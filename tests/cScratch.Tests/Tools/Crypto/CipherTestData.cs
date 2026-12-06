using cScratch.Core.Tools.Crypto;
using RandomNumberGenerator = System.Security.Cryptography.RandomNumberGenerator;

namespace cScratch.Tests.Tools.Crypto;

/// <summary>Shared catalog, sample text and fast key-derivation settings for cipher tests.</summary>
internal static class CipherTestData
{
    public const string Passphrase = "correct horse battery staple";

    // Longer than the largest block (Threefish-1024, 128 bytes) so CTS works everywhere, and not ending in a zero byte.
    public const string SampleText =
        "The quick brown fox jumps over the lazy dog. Pack my box with five dozen liquor jugs. "
        + "Sphinx of black quartz, judge my vow. Ünïcödé ✓ 🦊 and some trailing text.";

    public const string AssociatedData = "header v1";

    public static CipherCatalog Catalog { get; } = new();

    // One PBKDF2 round keeps hundreds of generated round trips fast; the default is covered separately.
    public static CipherKdfOptions FastKdf { get; } = new() { Pbkdf2Iterations = 1 };

    public static string RandomHex(int length)
    {
        return Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(length));
    }

    public static IEnumerable<CipherDescriptor> SymmetricCiphers()
    {
        return Catalog.Ciphers.Where(cipher => cipher.Kind is CipherKind.Block or CipherKind.Stream or CipherKind.Aead);
    }
}
