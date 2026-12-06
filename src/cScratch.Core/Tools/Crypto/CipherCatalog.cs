using System.Collections.Frozen;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Every cipher the encrypt/decrypt dialog offers, plus display names for modes, paddings and KDFs.</summary>
public sealed class CipherCatalog
{
    private readonly FrozenDictionary<string, CipherDescriptor> ciphersById;

    public CipherCatalog()
    {
        Ciphers = CipherCatalogEntries.Create();
        ciphersById = Ciphers.ToFrozenDictionary(cipher => cipher.Id, StringComparer.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<ToolOption<CipherMode>> ModeOptions { get; } =
    [
        new(CipherMode.None, "None"),
        new(CipherMode.Ecb, "ECB"),
        new(CipherMode.Cbc, "CBC"),
        new(CipherMode.Cfb, "CFB"),
        new(CipherMode.Ofb, "OFB"),
        new(CipherMode.Ctr, "CTR"),
        new(CipherMode.Cts, "CTS"),
        new(CipherMode.Gcm, "GCM"),
        new(CipherMode.Ccm, "CCM"),
        new(CipherMode.Eax, "EAX"),
        new(CipherMode.Ocb, "OCB"),
        new(CipherMode.GcmSiv, "GCM-SIV"),
    ];

    public static IReadOnlyList<ToolOption<CipherPadding>> PaddingOptions { get; } =
    [
        new(CipherPadding.Pkcs7, "PKCS#7"),
        new(CipherPadding.Iso10126, "ISO 10126"),
        new(CipherPadding.X923, "ANSI X9.23"),
        new(CipherPadding.Iso7816, "ISO/IEC 7816-4"),
        new(CipherPadding.ZeroByte, "Zero bytes"),
        new(CipherPadding.None, "None"),
    ];

    public static IReadOnlyList<ToolOption<CipherKdf>> KdfOptions { get; } =
    [
        new(CipherKdf.Pbkdf2Sha256, "PBKDF2-HMAC-SHA256"),
        new(CipherKdf.Pbkdf2Sha512, "PBKDF2-HMAC-SHA512"),
        new(CipherKdf.Pbkdf2Sha1, "PBKDF2-HMAC-SHA1"),
        new(CipherKdf.Scrypt, "scrypt"),
        new(CipherKdf.Argon2id, "Argon2id"),
    ];

    public static IReadOnlyList<ToolOption<CipherOutputLayout>> LayoutOptions { get; } =
    [
        new(CipherOutputLayout.Envelope, "Envelope (salt + IV + ciphertext)"),
        new(CipherOutputLayout.Raw, "Raw ciphertext"),
    ];

    public IReadOnlyList<CipherDescriptor> Ciphers { get; }

    public static string GetModeName(CipherMode mode)
    {
        return ModeOptions.First(option => option.Value == mode).DisplayName;
    }

    public static string GetPaddingName(CipherPadding padding)
    {
        return PaddingOptions.First(option => option.Value == padding).DisplayName;
    }

    public static string GetKdfName(CipherKdf kdf)
    {
        return KdfOptions.First(option => option.Value == kdf).DisplayName;
    }

    public CipherDescriptor? Find(string id)
    {
        return ciphersById.GetValueOrDefault(id);
    }

    public CipherDescriptor Get(string id)
    {
        return Find(id) ?? throw new CipherException($"Unknown cipher '{id}'.");
    }
}
