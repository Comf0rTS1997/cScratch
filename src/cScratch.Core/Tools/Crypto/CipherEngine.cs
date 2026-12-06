namespace cScratch.Core.Tools.Crypto;

/// <summary>Per-family strategy that turns a validated request into ciphertext or plaintext.</summary>
internal abstract class CipherEngine
{
    public abstract string Encrypt(CipherDescriptor descriptor, CipherRequest request, string text);

    public abstract string Decrypt(CipherDescriptor descriptor, CipherRequest request, string text);

    /// <summary>Adds user-facing problems; a null direction checks only what both directions share.</summary>
    public abstract void Validate(CipherDescriptor descriptor, CipherRequest request, CipherDirection? direction, ICollection<string> problems);
}
