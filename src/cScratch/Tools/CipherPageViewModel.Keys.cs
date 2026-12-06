using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.Encodings;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Tools;

/// <summary>The "Generate" buttons: random keys, IVs and salts, and RSA key pairs.</summary>
public sealed partial class CipherPageViewModel
{
    // XOR accepts any key length, so its generated key uses the AES block size.
    private const int DefaultXorKeyBytes = 16;

    [RelayCommand]
    private void GenerateKey()
    {
        RunReported(() =>
        {
            int length = SelectedCipher?.KeySizes?.DefaultBytes ?? DefaultXorKeyBytes;
            ToolEncodingFormat format = PrepareRandomFormat(SelectedKeyEncodingIndex, index => SelectedKeyEncodingIndex = index);
            Key = keyGenerator.GenerateRandomBytes(length, format);
        });
    }

    [RelayCommand]
    private void GenerateIv()
    {
        RunReported(() =>
        {
            if (SelectedCipher?.GetIvSizes(SelectedMode) is not { } sizes)
            {
                return;
            }

            ToolEncodingFormat format = PrepareRandomFormat(SelectedIvEncodingIndex, index => SelectedIvEncodingIndex = index);
            Iv = keyGenerator.GenerateRandomBytes(sizes.DefaultBytes, format);
        });
    }

    [RelayCommand]
    private void GenerateSalt()
    {
        RunReported(() =>
        {
            int length = ToInt(SaltSize) > 0 ? ToInt(SaltSize) : CipherKdfOptions.DefaultSaltSizeBytes;
            ToolEncodingFormat format = PrepareRandomFormat(SelectedSaltEncodingIndex, index => SelectedSaltEncodingIndex = index);
            Salt = keyGenerator.GenerateRandomBytes(length, format);
        });
    }

    [RelayCommand]
    private Task GenerateKeyPairAsync()
    {
        return RunReportedAsync(async cancellationToken =>
        {
            int bits = SelectedRsaKeySizeBits;
            CipherRsaKeyPair pair = await Task.Run(() => keyGenerator.GenerateRsaKeyPair(bits), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            PublicKeyPem = pair.PublicKeyPem;
            PrivateKeyPem = pair.PrivateKeyPem;
        });
    }

    /// <summary>Random bytes are not valid text, so a character encoding is switched to hex first.</summary>
    private static ToolEncodingFormat PrepareRandomFormat(int encodingIndex, Action<int> setEncodingIndex)
    {
        ToolEncoding encoding = EncodingAt(encodingIndex);
        if (encoding == ToolEncoding.Base64)
        {
            return ToolEncodingFormat.Base64;
        }

        if (encoding != ToolEncoding.Hex)
        {
            setEncodingIndex(EncodingIndex(ToolEncoding.Hex));
        }

        return ToolEncodingFormat.HexLower;
    }
}
