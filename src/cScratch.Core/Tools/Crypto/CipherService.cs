using System.Security.Cryptography;
using cScratch.Core.Tools.Encodings;
using Org.BouncyCastle.Crypto;

namespace cScratch.Core.Tools.Crypto;

public sealed class CipherService : ICipherService
{
    private const string AuthenticationFailedMessage = "Decryption failed: the authentication tag doesn't match. The key, nonce, associated data or ciphertext is wrong.";
    private const string PaddingFailedMessage = "Decryption failed: the padding is invalid. The key, IV or settings are wrong, or the ciphertext is corrupted.";
    private const string LengthFailedMessage = "The data length doesn't fit the cipher settings; the ciphertext may be truncated or was made with other settings.";
    private const string GenericFailedMessage = "The cipher couldn't process the data with these settings.";

    private readonly CipherCatalog catalog;

    public CipherService(CipherCatalog catalog)
    {
        this.catalog = catalog;
    }

    public string Encrypt(CipherRequest request, string text)
    {
        return Run(request, text, CipherDirection.Encrypt);
    }

    public string Decrypt(CipherRequest request, string text)
    {
        return Run(request, text, CipherDirection.Decrypt);
    }

    public IReadOnlyList<string> Validate(CipherRequest request)
    {
        return ValidateCore(request, null);
    }

    public IReadOnlyList<string> Validate(CipherRequest request, CipherDirection direction)
    {
        return ValidateCore(request, direction);
    }

    private IReadOnlyList<string> ValidateCore(CipherRequest request, CipherDirection? direction)
    {
        ArgumentNullException.ThrowIfNull(request);
        CipherDescriptor? descriptor = catalog.Find(request.CipherId);
        if (descriptor is null)
        {
            return [$"Unknown cipher '{request.CipherId}'."];
        }

        var problems = new List<string>();
        descriptor.Engine.Validate(descriptor, request, direction, problems);
        return problems;
    }

    private string Run(CipherRequest request, string text, CipherDirection direction)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(text);
        IReadOnlyList<string> problems = ValidateCore(request, direction);
        if (problems.Count > 0)
        {
            throw new CipherException(string.Join(Environment.NewLine, problems));
        }

        CipherDescriptor descriptor = catalog.Get(request.CipherId);
        try
        {
            return direction == CipherDirection.Encrypt
                ? descriptor.Engine.Encrypt(descriptor, request, text)
                : descriptor.Engine.Decrypt(descriptor, request, text);
        }
        catch (InvalidCipherTextException exception)
        {
            bool aead = descriptor.IsAead(descriptor.ResolveMode(request.Mode));
            throw new CipherException(aead ? AuthenticationFailedMessage : PaddingFailedMessage, exception);
        }
        catch (DataLengthException exception)
        {
            throw new CipherException(LengthFailedMessage, exception);
        }
        catch (Exception exception) when (exception is CryptoException or CryptographicException or ArgumentException)
        {
            throw new CipherException($"{GenericFailedMessage} {exception.Message}", exception);
        }
        catch (ToolEncodingException exception)
        {
            throw new CipherException(exception.Message, exception);
        }
    }
}
