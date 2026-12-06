namespace cScratch.Core.Tools.Crypto;

/// <summary>Dialog fields a cipher needs for a given mode, so the form can be built from the catalog.</summary>
[Flags]
public enum CipherFields
{
    None = 0,
    Mode = 1 << 0,
    Padding = 1 << 1,
    Passphrase = 1 << 2,
    RawKey = 1 << 3,
    Iv = 1 << 4,
    AssociatedData = 1 << 5,
    TagSize = 1 << 6,
    Shift = 1 << 7,
    Keyword = 1 << 8,
    RsaPublicKey = 1 << 9,
    RsaPrivateKey = 1 << 10,
}
