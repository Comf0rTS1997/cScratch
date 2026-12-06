namespace cScratch.Core.Tools.Crypto;

/// <summary>Encrypts and decrypts text with any catalog cipher; every failure surfaces as a CipherException.</summary>
public interface ICipherService
{
    string Encrypt(CipherRequest request, string text);

    string Decrypt(CipherRequest request, string text);

    /// <summary>Problems shared by both directions, for live feedback while the dialog is being filled in.</summary>
    IReadOnlyList<string> Validate(CipherRequest request);

    /// <summary>All problems that would stop the request from running in the given direction.</summary>
    IReadOnlyList<string> Validate(CipherRequest request, CipherDirection direction);
}
