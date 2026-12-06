using System.Text;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Everything the user chose in the encrypt/decrypt dialog; fields the chosen cipher does not use are ignored.</summary>
public sealed record CipherRequest
{
    public const int DefaultShift = 3;

    public required string CipherId { get; init; }

    public CipherMode Mode { get; init; } = CipherMode.Cbc;

    public CipherPadding Padding { get; init; } = CipherPadding.Pkcs7;

    public CipherKeySource KeySource { get; init; } = CipherKeySource.Passphrase;

    public string Passphrase { get; init; } = string.Empty;

    public CipherKdfOptions KeyDerivation { get; init; } = new();

    /// <summary>Key length to derive from the passphrase; null uses the cipher's default.</summary>
    public int? KeySizeBytes { get; init; }

    /// <summary>Explicit salt; when empty a random salt is generated and stored in the envelope.</summary>
    public string Salt { get; init; } = string.Empty;

    public ToolEncoding SaltEncoding { get; init; } = ToolEncoding.Hex;

    /// <summary>Raw key bytes, used when KeySource is RawKey and by XOR.</summary>
    public string Key { get; init; } = string.Empty;

    public ToolEncoding KeyEncoding { get; init; } = ToolEncoding.Hex;

    /// <summary>Explicit IV or nonce; when empty a random one is generated and stored in the envelope.</summary>
    public string Iv { get; init; } = string.Empty;

    public ToolEncoding IvEncoding { get; init; } = ToolEncoding.Hex;

    public string AssociatedData { get; init; } = string.Empty;

    public ToolEncoding AssociatedDataEncoding { get; init; } = ToolEncoding.Utf8;

    /// <summary>AEAD tag length; null uses the mode's default.</summary>
    public int? TagSizeBytes { get; init; }

    public int Shift { get; init; } = DefaultShift;

    public string Keyword { get; init; } = string.Empty;

    public string PublicKeyPem { get; init; } = string.Empty;

    public string PrivateKeyPem { get; init; } = string.Empty;

    /// <summary>Encoding of the plaintext: the input on encrypt and the output on decrypt.</summary>
    public ToolEncoding PlaintextEncoding { get; init; } = ToolEncoding.Utf8;

    /// <summary>Text form of the ciphertext: the output on encrypt and the input on decrypt.</summary>
    public ToolEncodingFormat CiphertextFormat { get; init; } = ToolEncodingFormat.Base64;

    public CipherOutputLayout Layout { get; init; } = CipherOutputLayout.Envelope;

    // Keeps passphrases and keys out of logs and debugger displays.
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"CipherId = {CipherId}, Mode = {Mode}, Padding = {Padding}, KeySource = {KeySource}, Layout = {Layout}");
        return true;
    }
}
