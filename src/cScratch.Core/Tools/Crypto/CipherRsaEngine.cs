using System.Security.Cryptography;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Core.Tools.Crypto;

/// <summary>RSA with a PEM public key for encryption and a PEM private key for decryption.</summary>
internal sealed class CipherRsaEngine : CipherEngine
{
    private const string PublicKeyLabel = "Public key";
    private const string PrivateKeyLabel = "Private key";
    private const string PrivateKeyPemMarker = "PRIVATE KEY";
    private const string EncryptedPemMarker = "ENCRYPTED";
    private const int BitsPerByte = 8;
    private const int Pkcs1OverheadBytes = 11;
    private const int OaepHashCount = 2;
    private const int OaepFixedOverheadBytes = 2;

    private readonly RSAEncryptionPadding padding;
    private readonly int overheadBytes;

    public CipherRsaEngine(RSAEncryptionPadding padding)
    {
        this.padding = padding;
        overheadBytes = GetOverheadBytes(padding);
    }

    public override string Encrypt(CipherDescriptor descriptor, CipherRequest request, string text)
    {
        byte[] data = CipherFieldCodec.Parse(text, request.PlaintextEncoding, CipherFieldCodec.InputLabel);
        using RSA rsa = ImportKey(request.PublicKeyPem, PublicKeyLabel);
        int maxBytes = (rsa.KeySize / BitsPerByte) - overheadBytes;
        if (data.Length > maxBytes)
        {
            throw new CipherException($"RSA-{rsa.KeySize} with {descriptor.DisplayName} can encrypt at most {maxBytes} bytes; the input is {data.Length} bytes. Use a symmetric cipher for longer text.");
        }

        return ToolEncodingConverter.Format(rsa.Encrypt(data, padding), request.CiphertextFormat);
    }

    public override string Decrypt(CipherDescriptor descriptor, CipherRequest request, string text)
    {
        byte[] data = CipherFieldCodec.ParseCiphertext(text, request.CiphertextFormat);
        using RSA rsa = ImportKey(request.PrivateKeyPem, PrivateKeyLabel);
        byte[] plaintext;
        try
        {
            plaintext = rsa.Decrypt(data, padding);
        }
        catch (CryptographicException exception)
        {
            throw new CipherException("RSA decryption failed: the private key or padding doesn't match, or the ciphertext is corrupted.", exception);
        }

        return CipherFieldCodec.FormatPlaintext(plaintext, request.PlaintextEncoding);
    }

    public override void Validate(CipherDescriptor descriptor, CipherRequest request, CipherDirection? direction, ICollection<string> problems)
    {
        if (direction is null && string.IsNullOrWhiteSpace(request.PublicKeyPem) && string.IsNullOrWhiteSpace(request.PrivateKeyPem))
        {
            problems.Add("Enter an RSA public key to encrypt or a private key to decrypt.");
            return;
        }

        if (direction != CipherDirection.Decrypt)
        {
            ValidateKey(request.PublicKeyPem, PublicKeyLabel, false, direction == CipherDirection.Encrypt, problems);
        }

        if (direction != CipherDirection.Encrypt)
        {
            ValidateKey(request.PrivateKeyPem, PrivateKeyLabel, true, direction == CipherDirection.Decrypt, problems);
        }
    }

    private static int GetOverheadBytes(RSAEncryptionPadding padding)
    {
        if (padding.Mode == RSAEncryptionPaddingMode.Pkcs1)
        {
            return Pkcs1OverheadBytes;
        }

        using IncrementalHash hash = IncrementalHash.CreateHash(padding.OaepHashAlgorithm);
        return (OaepHashCount * hash.HashLengthInBytes) + OaepFixedOverheadBytes;
    }

    private static void ValidateKey(string pem, string label, bool mustBePrivate, bool required, ICollection<string> problems)
    {
        if (string.IsNullOrWhiteSpace(pem))
        {
            if (required)
            {
                problems.Add($"Enter the RSA {label.ToLowerInvariant()} as PEM text.");
            }

            return;
        }

        string? problem = DescribePemProblem(pem, label, mustBePrivate);
        if (problem is not null)
        {
            problems.Add(problem);
        }
    }

    private static string? DescribePemProblem(string pem, string label, bool mustBePrivate)
    {
        if (!PemEncoding.TryFind(pem, out PemFields fields))
        {
            return $"{label}: no PEM block found; paste the whole key including the BEGIN and END lines.";
        }

        string pemLabel = pem[fields.Label];
        if (pemLabel.Contains(EncryptedPemMarker, StringComparison.Ordinal))
        {
            return $"{label}: password-protected keys aren't supported; export the key without a password.";
        }

        if (mustBePrivate && !pemLabel.Contains(PrivateKeyPemMarker, StringComparison.Ordinal))
        {
            return $"{label}: this PEM block isn't a private key.";
        }

        try
        {
            using RSA rsa = RSA.Create();
            rsa.ImportFromPem(pem);
            return null;
        }
        catch (Exception exception) when (exception is ArgumentException or CryptographicException)
        {
            return $"{label}: not a valid RSA key.";
        }
    }

    private static RSA ImportKey(string pem, string label)
    {
        RSA rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(pem);
            return rsa;
        }
        catch (Exception exception) when (exception is ArgumentException or CryptographicException)
        {
            rsa.Dispose();
            throw new CipherException($"{label}: not a valid PEM-encoded RSA key.", exception);
        }
    }
}
