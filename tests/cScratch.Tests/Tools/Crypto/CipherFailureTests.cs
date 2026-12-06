using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Tests.Tools.Crypto;

public sealed class CipherFailureTests
{
    private const string WrongPassphrase = "incorrect horse battery staple";
    private const int ShortAesKeyBytes = 15;
    private const int WrongIvBytes = 8;
    private const int AesBlockBytes = 16;
    private const int IllegalAesKeyBytes = 20;
    private const int IllegalCcmTagBytes = 5;
    private const int NonPowerOfTwoScryptCost = 1000;

    private readonly CipherService service = new(CipherTestData.Catalog);

    [Theory]
    [InlineData("aes", CipherMode.Gcm)]
    [InlineData("aes", CipherMode.Cbc)]
    [InlineData("chacha20-poly1305", CipherMode.None)]
    [InlineData("xchacha20-poly1305", CipherMode.None)]
    [InlineData("camellia", CipherMode.Ocb)]
    public void Decrypt_WrongPassphrase_ThrowsCipherException(string cipherId, CipherMode mode)
    {
        CipherRequest request = Passphrase(cipherId, mode);
        string ciphertext = service.Encrypt(request, CipherTestData.SampleText);

        Assert.Throws<CipherException>(() => service.Decrypt(request with { Passphrase = WrongPassphrase }, ciphertext));
    }

    [Theory]
    [InlineData("aes", CipherMode.Gcm)]
    [InlineData("aes", CipherMode.Ccm)]
    [InlineData("aes", CipherMode.Eax)]
    [InlineData("aes", CipherMode.GcmSiv)]
    [InlineData("chacha20-poly1305", CipherMode.None)]
    [InlineData("ascon-aead128", CipherMode.None)]
    public void Decrypt_TamperedAeadCiphertext_ReportsTagMismatch(string cipherId, CipherMode mode)
    {
        CipherRequest request = Passphrase(cipherId, mode);
        byte[] envelope = Convert.FromBase64String(service.Encrypt(request, CipherTestData.SampleText));
        envelope[^1] ^= 0x01;

        CipherException exception = Assert.Throws<CipherException>(() => service.Decrypt(request, Convert.ToBase64String(envelope)));

        Assert.Contains("authentication tag", exception.Message);
        Assert.NotNull(exception.InnerException);
    }

    [Fact]
    public void Decrypt_WrongAssociatedData_ThrowsCipherException()
    {
        CipherRequest request = Passphrase("aes", CipherMode.Gcm) with { AssociatedData = CipherTestData.AssociatedData };
        string ciphertext = service.Encrypt(request, CipherTestData.SampleText);

        Assert.Throws<CipherException>(() => service.Decrypt(request with { AssociatedData = "other header" }, ciphertext));
    }

    [Fact]
    public void Decrypt_MalformedBase64_NamesTheCiphertext()
    {
        CipherException exception = Assert.Throws<CipherException>(() => service.Decrypt(Passphrase("aes", CipherMode.Gcm), "not*base64"));

        Assert.StartsWith("Ciphertext:", exception.Message);
    }

    [Fact]
    public void Decrypt_TruncatedEnvelope_SaysItIsTooShort()
    {
        CipherException exception = Assert.Throws<CipherException>(() => service.Decrypt(Passphrase("aes", CipherMode.Gcm), "AAAA"));

        Assert.Contains("too short", exception.Message);
    }

    [Fact]
    public void Decrypt_CbcCiphertextNotWholeBlocks_ThrowsCipherException()
    {
        CipherRequest request = RawKey("aes", CipherMode.Cbc) with { Layout = CipherOutputLayout.Raw, Iv = CipherTestData.RandomHex(AesBlockBytes) };

        Assert.Throws<CipherException>(() => service.Decrypt(request, Convert.ToBase64String(new byte[AesBlockBytes + 1])));
    }

    [Fact]
    public void Encrypt_NoPaddingUnalignedInput_ExplainsTheBlockSize()
    {
        CipherRequest request = RawKey("aes", CipherMode.Cbc) with { Padding = CipherPadding.None };

        CipherException exception = Assert.Throws<CipherException>(() => service.Encrypt(request, "seventeen bytes!!"));

        Assert.Contains("multiple of 16 bytes", exception.Message);
    }

    [Fact]
    public void Encrypt_CtsShorterThanOneBlock_ThrowsCipherException()
    {
        CipherException exception = Assert.Throws<CipherException>(() => service.Encrypt(RawKey("aes", CipherMode.Cts), "short"));

        Assert.Contains("at least 16 bytes", exception.Message);
    }

    [Fact]
    public void Validate_RawKeyOfWrongLength_ListsLegalSizes()
    {
        CipherRequest request = RawKey("aes", CipherMode.Gcm) with { Key = CipherTestData.RandomHex(ShortAesKeyBytes) };

        string problem = Assert.Single(service.Validate(request));

        Assert.Contains("16, 24 or 32 bytes", problem);
        Assert.Contains("it is 15 bytes", problem);
        Assert.Throws<CipherException>(() => service.Encrypt(request, CipherTestData.SampleText));
    }

    [Fact]
    public void Validate_PassphraseKeySizeNotLegal_ReportsIt()
    {
        CipherRequest request = Passphrase("aes", CipherMode.Gcm) with { KeySizeBytes = IllegalAesKeyBytes };

        Assert.Contains(service.Validate(request), problem => problem.StartsWith("Key size must be", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_MalformedHexKey_NamesTheField()
    {
        CipherRequest request = RawKey("aes", CipherMode.Gcm) with { Key = "zz" };

        Assert.Equal("Key: 'z' is not a hex digit.", Assert.Single(service.Validate(request)));
    }

    [Fact]
    public void Validate_ExplicitNonceOfWrongLength_ReportsIt()
    {
        CipherRequest request = Passphrase("aes", CipherMode.Gcm) with { Iv = CipherTestData.RandomHex(WrongIvBytes) };

        Assert.Contains(service.Validate(request), problem => problem.StartsWith("Nonce must be", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_ModeTheCipherDoesNotSupport_ReportsIt()
    {
        CipherRequest request = RawKey("des", CipherMode.Gcm);

        Assert.Equal("DES does not support GCM mode.", Assert.Single(service.Validate(request)));
    }

    [Fact]
    public void Validate_RawLayoutWithoutIvOrSalt_AsksForBoth()
    {
        CipherRequest request = Passphrase("aes", CipherMode.Gcm) with { Layout = CipherOutputLayout.Raw };

        IReadOnlyList<string> problems = service.Validate(request);

        Assert.Contains(problems, problem => problem.Contains("explicit salt", StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.Contains("explicit nonce", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_EmptyPassphrase_AsksForOne()
    {
        CipherRequest request = Passphrase("aes", CipherMode.Gcm) with { Passphrase = string.Empty };

        Assert.Equal("Enter a passphrase.", Assert.Single(service.Validate(request)));
    }

    [Fact]
    public void Validate_TagSizeOutsideMode_ReportsIt()
    {
        CipherRequest request = Passphrase("aes", CipherMode.Ccm) with { TagSizeBytes = IllegalCcmTagBytes };

        Assert.Contains(service.Validate(request), problem => problem.StartsWith("Tag size must be", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(CipherKdf.Scrypt)]
    [InlineData(CipherKdf.Argon2id)]
    public void Validate_KdfSettingsOutOfRange_ReportsThem(CipherKdf kdf)
    {
        var options = new CipherKdfOptions { Function = kdf, ScryptCost = NonPowerOfTwoScryptCost, Argon2MemoryKiB = int.MaxValue };
        CipherRequest request = Passphrase("aes", CipherMode.Gcm) with { KeyDerivation = options };

        Assert.NotEmpty(service.Validate(request));
    }

    [Fact]
    public void Validate_UnknownCipher_ReportsItAndEncryptThrows()
    {
        var request = new CipherRequest { CipherId = "no-such-cipher" };

        Assert.Equal("Unknown cipher 'no-such-cipher'.", Assert.Single(service.Validate(request)));
        Assert.Throws<CipherException>(() => service.Encrypt(request, CipherTestData.SampleText));
    }

    [Fact]
    public void Validate_ValidRequest_HasNoProblems()
    {
        Assert.Empty(service.Validate(Passphrase("aes", CipherMode.Gcm), CipherDirection.Encrypt));
        Assert.Empty(service.Validate(RawKey("serpent", CipherMode.Cbc), CipherDirection.Decrypt));
    }

    [Fact]
    public void ToString_DoesNotRevealSecrets()
    {
        CipherRequest request = Passphrase("aes", CipherMode.Gcm) with { Key = "00112233" };

        string text = request.ToString();

        Assert.DoesNotContain(CipherTestData.Passphrase, text);
        Assert.DoesNotContain("00112233", text);
    }

    private static CipherRequest Passphrase(string cipherId, CipherMode mode)
    {
        return new CipherRequest
        {
            CipherId = cipherId,
            Mode = mode,
            Passphrase = CipherTestData.Passphrase,
            KeyDerivation = CipherTestData.FastKdf,
        };
    }

    private static CipherRequest RawKey(string cipherId, CipherMode mode)
    {
        return new CipherRequest
        {
            CipherId = cipherId,
            Mode = mode,
            KeySource = CipherKeySource.RawKey,
            Key = CipherTestData.RandomHex(CipherTestData.Catalog.Get(cipherId).KeySizes!.DefaultBytes),
            CiphertextFormat = ToolEncodingFormat.Base64,
        };
    }
}
