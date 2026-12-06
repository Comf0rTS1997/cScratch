using System.Diagnostics;
using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.Encodings;
using RandomNumberGenerator = System.Security.Cryptography.RandomNumberGenerator;

namespace cScratch.Tests.Tools.Crypto;

public sealed class CipherRoundTripTests
{
    private const int AlignedBlocks = 3;
    private const int SaltBytes = 16;
    private const int GcmNonceBytes = 12;
    private const int GcmTagBytes = 16;
    private const int LargeInputBytes = 4 * 1024 * 1024;
    private const int LargeInputSeconds = 20;
    private const int HexCharsPerByte = 2;
    private const int FastIterations = 1;
    private const int FastScryptCost = 1024;
    private const int FastArgon2MemoryKiB = 64;

    private readonly CipherService service = new(CipherTestData.Catalog);

    public static TheoryData<string, CipherMode, CipherPadding> ModeAndPaddingCombinations()
    {
        var data = new TheoryData<string, CipherMode, CipherPadding>();
        foreach (CipherDescriptor cipher in CipherTestData.SymmetricCiphers())
        {
            if (cipher.Kind != CipherKind.Block)
            {
                data.Add(cipher.Id, CipherMode.None, CipherPadding.None);
                continue;
            }

            foreach (CipherMode mode in cipher.Modes)
            {
                IEnumerable<CipherPadding> paddings = cipher.UsesPadding(mode) ? cipher.Paddings : [CipherPadding.None];
                foreach (CipherPadding padding in paddings)
                {
                    data.Add(cipher.Id, mode, padding);
                }
            }
        }

        return data;
    }

    public static TheoryData<string> SymmetricCipherIds()
    {
        return [.. CipherTestData.SymmetricCiphers().Select(cipher => cipher.Id)];
    }

    [Theory]
    [MemberData(nameof(ModeAndPaddingCombinations))]
    public void EncryptThenDecrypt_RandomRawKey_RestoresInput(string cipherId, CipherMode mode, CipherPadding padding)
    {
        CipherDescriptor cipher = CipherTestData.Catalog.Get(cipherId);
        bool aligned = cipher.UsesPadding(mode) && padding == CipherPadding.None;
        string input = aligned ? CipherTestData.RandomHex(cipher.BlockSizeBytes * AlignedBlocks) : CipherTestData.SampleText;
        var request = new CipherRequest
        {
            CipherId = cipherId,
            Mode = mode,
            Padding = padding,
            KeySource = CipherKeySource.RawKey,
            Key = CipherTestData.RandomHex(cipher.KeySizes!.DefaultBytes),
            AssociatedData = cipher.IsAead(mode) ? CipherTestData.AssociatedData : string.Empty,
            PlaintextEncoding = aligned ? ToolEncoding.Hex : ToolEncoding.Utf8,
        };

        string ciphertext = service.Encrypt(request, input);
        string decrypted = service.Decrypt(request, ciphertext);

        Assert.NotEqual(input, ciphertext);
        Assert.Equal(input, decrypted);
    }

    [Theory]
    [MemberData(nameof(SymmetricCipherIds))]
    public void EncryptThenDecrypt_PassphraseWithDefaults_RestoresInput(string cipherId)
    {
        CipherDescriptor cipher = CipherTestData.Catalog.Get(cipherId);
        var request = new CipherRequest
        {
            CipherId = cipherId,
            Mode = cipher.DefaultMode,
            Padding = cipher.DefaultPadding,
            Passphrase = CipherTestData.Passphrase,
            KeyDerivation = CipherTestData.FastKdf,
        };

        string ciphertext = service.Encrypt(request, CipherTestData.SampleText);

        Assert.Equal(CipherTestData.SampleText, service.Decrypt(request, ciphertext));
    }

    [Fact]
    public void Encrypt_SameInputTwice_UsesFreshSaltAndNonce()
    {
        CipherRequest request = AesGcmPassphrase();

        Assert.NotEqual(service.Encrypt(request, CipherTestData.SampleText), service.Encrypt(request, CipherTestData.SampleText));
    }

    [Fact]
    public void Encrypt_PassphraseEnvelope_IsSaltThenNonceThenCiphertextAndTag()
    {
        const string input = "envelope";

        byte[] envelope = Convert.FromBase64String(service.Encrypt(AesGcmPassphrase(), input));

        Assert.Equal(SaltBytes + GcmNonceBytes + input.Length + GcmTagBytes, envelope.Length);
    }

    [Fact]
    public void EncryptThenDecrypt_RawLayoutWithExplicitSaltAndIv_OutputsCiphertextOnly()
    {
        const string input = "raw layout";
        CipherRequest request = AesGcmPassphrase() with
        {
            Layout = CipherOutputLayout.Raw,
            Salt = CipherTestData.RandomHex(SaltBytes),
            Iv = CipherTestData.RandomHex(GcmNonceBytes),
            CiphertextFormat = ToolEncodingFormat.HexUpper,
        };

        string ciphertext = service.Encrypt(request, input);

        Assert.Equal((input.Length + GcmTagBytes) * HexCharsPerByte, ciphertext.Length);
        Assert.Equal(input, service.Decrypt(request, ciphertext));
    }

    [Fact]
    public void EncryptThenDecrypt_ExplicitIvInEnvelope_LeavesIvOut()
    {
        const string input = "explicit iv";
        CipherRequest request = AesGcmPassphrase() with { Iv = CipherTestData.RandomHex(GcmNonceBytes) };

        byte[] envelope = Convert.FromBase64String(service.Encrypt(request, input));

        Assert.Equal(SaltBytes + input.Length + GcmTagBytes, envelope.Length);
        Assert.Equal(input, service.Decrypt(request, Convert.ToBase64String(envelope)));
    }

    [Theory]
    [InlineData(CipherKdf.Pbkdf2Sha512)]
    [InlineData(CipherKdf.Pbkdf2Sha1)]
    [InlineData(CipherKdf.Scrypt)]
    [InlineData(CipherKdf.Argon2id)]
    public void EncryptThenDecrypt_EachKeyDerivation_RestoresInput(CipherKdf kdf)
    {
        CipherRequest request = AesGcmPassphrase() with
        {
            KeyDerivation = new CipherKdfOptions
            {
                Function = kdf,
                Pbkdf2Iterations = FastIterations,
                ScryptCost = FastScryptCost,
                Argon2Iterations = FastIterations,
                Argon2MemoryKiB = FastArgon2MemoryKiB,
            },
        };

        string ciphertext = service.Encrypt(request, CipherTestData.SampleText);

        Assert.Equal(CipherTestData.SampleText, service.Decrypt(request, ciphertext));
    }

    [Fact]
    public void EncryptThenDecrypt_DefaultKdfSettings_RestoresInput()
    {
        CipherRequest request = AesGcmPassphrase() with { KeyDerivation = new CipherKdfOptions() };

        string ciphertext = service.Encrypt(request, CipherTestData.SampleText);

        Assert.Equal(CipherTestData.SampleText, service.Decrypt(request, ciphertext));
    }

    [Theory]
    [InlineData("aes", CipherMode.Gcm)]
    [InlineData("aes", CipherMode.Cbc)]
    [InlineData("chacha20-poly1305", CipherMode.None)]
    public void EncryptThenDecrypt_MultiMegabyteInput_FinishesQuickly(string cipherId, CipherMode mode)
    {
        string input = Convert.ToBase64String(RandomNumberGenerator.GetBytes(LargeInputBytes));
        var request = new CipherRequest
        {
            CipherId = cipherId,
            Mode = mode,
            KeySource = CipherKeySource.RawKey,
            Key = CipherTestData.RandomHex(CipherTestData.Catalog.Get(cipherId).KeySizes!.DefaultBytes),
        };
        Stopwatch stopwatch = Stopwatch.StartNew();

        string decrypted = service.Decrypt(request, service.Encrypt(request, input));

        Assert.Equal(input, decrypted);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(LargeInputSeconds), $"Took {stopwatch.Elapsed}.");
    }

    private static CipherRequest AesGcmPassphrase()
    {
        return new CipherRequest
        {
            CipherId = "aes",
            Mode = CipherMode.Gcm,
            Passphrase = CipherTestData.Passphrase,
            KeyDerivation = CipherTestData.FastKdf,
        };
    }
}
