using System.Security.Cryptography;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Checks a symmetric request against the cipher's modes, key sizes, IV sizes and tag sizes.</summary>
internal static class CipherSymmetricValidator
{
    public const string IvLabel = "IV";
    public const string NonceLabel = "Nonce";

    public static void Validate(CipherDescriptor descriptor, CipherRequest request, ICollection<string> problems)
    {
        CipherMode mode = descriptor.ResolveMode(request.Mode);
        if (!ValidateMode(descriptor, request, mode, problems))
        {
            return;
        }

        ValidateKey(descriptor, request, problems);
        ValidateIv(descriptor, request, mode, problems);
        ValidateAead(descriptor, request, mode, problems);
    }

    public static string GetIvLabel(CipherDescriptor descriptor, CipherMode mode)
    {
        return descriptor.IsAead(mode) || descriptor.Kind == CipherKind.Stream ? NonceLabel : IvLabel;
    }

    private static bool ValidateMode(CipherDescriptor descriptor, CipherRequest request, CipherMode mode, ICollection<string> problems)
    {
        if (descriptor.Kind != CipherKind.Block)
        {
            return true;
        }

        if (!descriptor.Modes.Contains(mode))
        {
            problems.Add($"{descriptor.DisplayName} does not support {CipherCatalog.GetModeName(mode)} mode.");
            return false;
        }

        if (descriptor.UsesPadding(mode) && !descriptor.Paddings.Contains(request.Padding))
        {
            problems.Add($"{descriptor.DisplayName} does not support {CipherCatalog.GetPaddingName(request.Padding)} padding.");
        }

        return true;
    }

    private static void ValidateKey(CipherDescriptor descriptor, CipherRequest request, ICollection<string> problems)
    {
        CipherSizeSet keySizes = descriptor.KeySizes ?? throw new InvalidOperationException($"Cipher '{descriptor.Id}' has no key sizes.");
        if (request.KeySource == CipherKeySource.RawKey)
        {
            ValidateRawKey(keySizes, request, problems);
            return;
        }

        if (string.IsNullOrEmpty(request.Passphrase))
        {
            problems.Add("Enter a passphrase.");
        }

        if (request.KeySizeBytes is int keySize && !keySizes.Contains(keySize))
        {
            problems.Add($"Key size must be {keySizes.Describe()}.");
        }

        CipherKeyDerivation.Validate(request.KeyDerivation, problems);
        ValidateSalt(request, problems);
    }

    private static void ValidateRawKey(CipherSizeSet keySizes, CipherRequest request, ICollection<string> problems)
    {
        if (string.IsNullOrEmpty(request.Key))
        {
            problems.Add("Enter a key.");
            return;
        }

        if (!CipherFieldCodec.TryParse(request.Key, request.KeyEncoding, CipherFieldCodec.KeyLabel, problems, out byte[] key))
        {
            return;
        }

        if (!keySizes.Contains(key.Length))
        {
            problems.Add($"Key must be {keySizes.Describe()}; it is {key.Length} bytes.");
        }

        CryptographicOperations.ZeroMemory(key);
    }

    private static void ValidateSalt(CipherRequest request, ICollection<string> problems)
    {
        if (string.IsNullOrEmpty(request.Salt))
        {
            if (request.Layout == CipherOutputLayout.Raw)
            {
                problems.Add("Raw output with a passphrase needs an explicit salt, because the salt isn't stored in the output.");
            }

            return;
        }

        if (CipherFieldCodec.TryParse(request.Salt, request.SaltEncoding, CipherFieldCodec.SaltLabel, problems, out byte[] salt)
            && salt.Length < CipherKeyDerivation.MinSaltBytes)
        {
            problems.Add($"Salt must be at least {CipherKeyDerivation.MinSaltBytes} bytes; it is {salt.Length} bytes.");
        }
    }

    private static void ValidateIv(CipherDescriptor descriptor, CipherRequest request, CipherMode mode, ICollection<string> problems)
    {
        CipherSizeSet? ivSizes = descriptor.GetIvSizes(mode);
        if (ivSizes is null)
        {
            return;
        }

        string label = GetIvLabel(descriptor, mode);
        if (string.IsNullOrEmpty(request.Iv))
        {
            if (request.Layout == CipherOutputLayout.Raw)
            {
                string term = label == IvLabel ? label : label.ToLowerInvariant();
                problems.Add($"Raw output needs an explicit {term}, because it isn't stored in the output.");
            }

            return;
        }

        if (CipherFieldCodec.TryParse(request.Iv, request.IvEncoding, label, problems, out byte[] iv) && !ivSizes.Contains(iv.Length))
        {
            problems.Add($"{label} must be {ivSizes.Describe()}; it is {iv.Length} bytes.");
        }
    }

    private static void ValidateAead(CipherDescriptor descriptor, CipherRequest request, CipherMode mode, ICollection<string> problems)
    {
        if (!descriptor.IsAead(mode))
        {
            return;
        }

        if (!string.IsNullOrEmpty(request.AssociatedData))
        {
            CipherFieldCodec.TryParse(request.AssociatedData, request.AssociatedDataEncoding, CipherFieldCodec.AssociatedDataLabel, problems, out _);
        }

        CipherSizeSet? tagSizes = descriptor.GetTagSizes(mode);
        if (request.TagSizeBytes is int tagSize && tagSizes is not null && !tagSizes.Contains(tagSize))
        {
            problems.Add($"Tag size must be {tagSizes.Describe()}.");
        }
    }
}
