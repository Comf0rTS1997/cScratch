using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Tests.Tools.Crypto;

/// <summary>Generates the RSA key pairs once because key generation dominates the test time.</summary>
public sealed class CipherRsaKeyFixture
{
    private const int KeySizeBits = 2048;

    public CipherRsaKeyFixture()
    {
        var generator = new CipherKeyGenerator();
        KeyPair = generator.GenerateRsaKeyPair(KeySizeBits);
        OtherKeyPair = generator.GenerateRsaKeyPair(KeySizeBits);
    }

    public CipherRsaKeyPair KeyPair { get; }

    public CipherRsaKeyPair OtherKeyPair { get; }
}

public sealed class CipherRsaTests : IClassFixture<CipherRsaKeyFixture>
{
    // RSA-2048 with OAEP-SHA256 fits 256 - 2 * 32 - 2 bytes.
    private const int OaepSha256MaxBytes = 190;
    private const int UnsupportedKeySizeBits = 1024;
    private const int RandomKeyBytes = 32;
    private const int HexCharsPerByte = 2;

    private readonly CipherService service = new(CipherTestData.Catalog);
    private readonly CipherRsaKeyFixture keys;

    public CipherRsaTests(CipherRsaKeyFixture keys)
    {
        this.keys = keys;
    }

    [Theory]
    [InlineData("rsa-oaep-sha256")]
    [InlineData("rsa-oaep-sha512")]
    [InlineData("rsa-oaep-sha1")]
    [InlineData("rsa-pkcs1")]
    public void EncryptThenDecrypt_GeneratedKeyPair_RestoresInput(string cipherId)
    {
        CipherRequest request = Request(cipherId, keys.KeyPair);

        string ciphertext = service.Encrypt(request, "Hello, RSA ✓");

        Assert.Equal("Hello, RSA ✓", service.Decrypt(request, ciphertext));
    }

    [Fact]
    public void GenerateRsaKeyPair_ProducesSpkiAndPkcs8Pem()
    {
        Assert.StartsWith("-----BEGIN PUBLIC KEY-----", keys.KeyPair.PublicKeyPem);
        Assert.StartsWith("-----BEGIN PRIVATE KEY-----", keys.KeyPair.PrivateKeyPem);
    }

    [Fact]
    public void Encrypt_LongestAllowedInput_Succeeds()
    {
        CipherRequest request = Request("rsa-oaep-sha256", keys.KeyPair);
        string input = new('x', OaepSha256MaxBytes);

        Assert.Equal(input, service.Decrypt(request, service.Encrypt(request, input)));
    }

    [Fact]
    public void Encrypt_InputLongerThanKeyAllows_StatesTheLimit()
    {
        CipherRequest request = Request("rsa-oaep-sha256", keys.KeyPair);

        CipherException exception = Assert.Throws<CipherException>(() => service.Encrypt(request, new string('x', OaepSha256MaxBytes + 1)));

        Assert.Contains($"at most {OaepSha256MaxBytes} bytes", exception.Message);
    }

    [Fact]
    public void Decrypt_WithAnotherPrivateKey_ThrowsCipherException()
    {
        string ciphertext = service.Encrypt(Request("rsa-oaep-sha256", keys.KeyPair), "secret");

        CipherException exception = Assert.Throws<CipherException>(() => service.Decrypt(Request("rsa-oaep-sha256", keys.OtherKeyPair), ciphertext));

        Assert.NotNull(exception.InnerException);
    }

    [Fact]
    public void Validate_DecryptWithPublicKeyInPrivateField_ReportsIt()
    {
        CipherRequest request = Request("rsa-oaep-sha256", keys.KeyPair) with { PrivateKeyPem = keys.KeyPair.PublicKeyPem };

        string problem = Assert.Single(service.Validate(request, CipherDirection.Decrypt));

        Assert.Contains("isn't a private key", problem);
    }

    [Fact]
    public void Validate_EncryptWithoutPublicKey_AsksForIt()
    {
        CipherRequest request = Request("rsa-oaep-sha256", keys.KeyPair) with { PublicKeyPem = string.Empty };

        Assert.Equal("Enter the RSA public key as PEM text.", Assert.Single(service.Validate(request, CipherDirection.Encrypt)));
    }

    [Fact]
    public void Validate_GarbagePem_ReportsIt()
    {
        CipherRequest request = Request("rsa-oaep-sha256", keys.KeyPair) with { PublicKeyPem = "-----BEGIN PUBLIC KEY-----\nAAAA\n-----END PUBLIC KEY-----" };

        Assert.Contains(service.Validate(request), problem => problem.StartsWith("Public key:", StringComparison.Ordinal));
    }

    [Fact]
    public void GenerateRsaKeyPair_UnsupportedSize_ThrowsCipherException()
    {
        Assert.Throws<CipherException>(() => new CipherKeyGenerator().GenerateRsaKeyPair(UnsupportedKeySizeBits));
    }

    [Fact]
    public void GenerateRandomBytes_ReturnsRequestedLength()
    {
        string key = new CipherKeyGenerator().GenerateRandomBytes(RandomKeyBytes, ToolEncodingFormat.HexLower);

        Assert.Equal(RandomKeyBytes * HexCharsPerByte, key.Length);
    }

    private static CipherRequest Request(string cipherId, CipherRsaKeyPair keyPair)
    {
        return new CipherRequest
        {
            CipherId = cipherId,
            PublicKeyPem = keyPair.PublicKeyPem,
            PrivateKeyPem = keyPair.PrivateKeyPem,
        };
    }
}
