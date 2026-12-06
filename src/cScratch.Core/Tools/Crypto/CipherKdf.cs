namespace cScratch.Core.Tools.Crypto;

/// <summary>Passphrase-based key derivation functions.</summary>
public enum CipherKdf
{
    Pbkdf2Sha256,
    Pbkdf2Sha512,
    Pbkdf2Sha1,
    Scrypt,
    Argon2id,
}
