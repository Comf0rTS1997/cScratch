using System.Security.Cryptography;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Block, stream and AEAD ciphers: resolves keys, salts and IVs, runs the cipher and builds the envelope.</summary>
internal sealed class CipherSymmetricEngine : CipherEngine
{
    public override string Encrypt(CipherDescriptor descriptor, CipherRequest request, string text)
    {
        CipherMode mode = descriptor.ResolveMode(request.Mode);
        byte[] plaintext = CipherFieldCodec.Parse(text, request.PlaintextEncoding, CipherFieldCodec.InputLabel);
        CheckPlaintextLength(descriptor, mode, request.Padding, plaintext.Length);

        bool envelope = request.Layout == CipherOutputLayout.Envelope;
        byte[] generatedSalt = envelope && SaltComesFromEnvelope(request) ? RandomNumberGenerator.GetBytes(request.KeyDerivation.SaltSizeBytes) : [];
        int generatedIvBytes = envelope ? GetEnvelopeIvBytes(descriptor, request, mode) : 0;
        byte[] generatedIv = generatedIvBytes > 0 ? RandomNumberGenerator.GetBytes(generatedIvBytes) : [];

        CipherSymmetricInput input = CreateInput(descriptor, request, mode, generatedSalt, generatedIv);
        try
        {
            byte[] body = CipherSymmetricTransform.Run(descriptor, input, true, plaintext);
            return ToolEncodingConverter.Format(CipherEnvelope.Pack(generatedSalt, generatedIv, body), request.CiphertextFormat);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(input.Key);
        }
    }

    public override string Decrypt(CipherDescriptor descriptor, CipherRequest request, string text)
    {
        CipherMode mode = descriptor.ResolveMode(request.Mode);
        byte[] data = CipherFieldCodec.ParseCiphertext(text, request.CiphertextFormat);

        bool envelope = request.Layout == CipherOutputLayout.Envelope;
        int saltBytes = envelope && SaltComesFromEnvelope(request) ? request.KeyDerivation.SaltSizeBytes : 0;
        int ivBytes = envelope ? GetEnvelopeIvBytes(descriptor, request, mode) : 0;
        CipherEnvelope parts = CipherEnvelope.Unpack(data, saltBytes, ivBytes);

        CipherSymmetricInput input = CreateInput(descriptor, request, mode, parts.Salt, parts.Iv);
        try
        {
            byte[] plaintext = CipherSymmetricTransform.Run(descriptor, input, false, parts.Body);
            return CipherFieldCodec.FormatPlaintext(plaintext, request.PlaintextEncoding);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(input.Key);
        }
    }

    public override void Validate(CipherDescriptor descriptor, CipherRequest request, CipherDirection? direction, ICollection<string> problems)
    {
        CipherSymmetricValidator.Validate(descriptor, request, problems);
    }

    private static bool SaltComesFromEnvelope(CipherRequest request)
    {
        return request.KeySource == CipherKeySource.Passphrase && string.IsNullOrEmpty(request.Salt);
    }

    private static int GetEnvelopeIvBytes(CipherDescriptor descriptor, CipherRequest request, CipherMode mode)
    {
        CipherSizeSet? ivSizes = descriptor.GetIvSizes(mode);
        return ivSizes is not null && string.IsNullOrEmpty(request.Iv) ? ivSizes.DefaultBytes : 0;
    }

    private static void CheckPlaintextLength(CipherDescriptor descriptor, CipherMode mode, CipherPadding padding, int length)
    {
        int blockSize = descriptor.BlockSizeBytes;
        if (descriptor.UsesPadding(mode) && padding == CipherPadding.None && length % blockSize != 0)
        {
            throw new CipherException($"Without padding, the input must be a multiple of {blockSize} bytes; it is {length} bytes. Choose a padding or change the input.");
        }

        int minimum = descriptor.Kind == CipherKind.Block ? CipherModeRules.GetMinimumInputBytes(mode, blockSize) : 0;
        if (length < minimum)
        {
            throw new CipherException($"{CipherCatalog.GetModeName(mode)} mode needs at least {minimum} bytes of input; it is {length} bytes.");
        }
    }

    private static CipherSymmetricInput CreateInput(CipherDescriptor descriptor, CipherRequest request, CipherMode mode, byte[] envelopeSalt, byte[] envelopeIv)
    {
        byte[] iv = envelopeIv;
        if (iv.Length == 0 && descriptor.GetIvSizes(mode) is not null)
        {
            iv = CipherFieldCodec.Parse(request.Iv, request.IvEncoding, CipherSymmetricValidator.GetIvLabel(descriptor, mode));
        }

        bool aead = descriptor.IsAead(mode);
        byte[] associatedData = aead
            ? CipherFieldCodec.Parse(request.AssociatedData, request.AssociatedDataEncoding, CipherFieldCodec.AssociatedDataLabel)
            : [];
        int tagSize = descriptor.GetTagSizes(mode) is CipherSizeSet tagSizes ? request.TagSizeBytes ?? tagSizes.DefaultBytes : 0;
        byte[] key = ResolveKey(descriptor, request, envelopeSalt);
        return new CipherSymmetricInput(mode, request.Padding, key, iv, associatedData, tagSize);
    }

    private static byte[] ResolveKey(CipherDescriptor descriptor, CipherRequest request, byte[] envelopeSalt)
    {
        if (request.KeySource == CipherKeySource.RawKey)
        {
            return CipherFieldCodec.Parse(request.Key, request.KeyEncoding, CipherFieldCodec.KeyLabel);
        }

        byte[] salt = envelopeSalt.Length > 0
            ? envelopeSalt
            : CipherFieldCodec.Parse(request.Salt, request.SaltEncoding, CipherFieldCodec.SaltLabel);
        CipherSizeSet keySizes = descriptor.KeySizes ?? throw new InvalidOperationException($"Cipher '{descriptor.Id}' has no key sizes.");
        return CipherKeyDerivation.DeriveKey(request.KeyDerivation, request.Passphrase, salt, request.KeySizeBytes ?? keySizes.DefaultBytes);
    }
}
