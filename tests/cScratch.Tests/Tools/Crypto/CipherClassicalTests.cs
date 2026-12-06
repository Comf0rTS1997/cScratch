using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Tests.Tools.Crypto;

public sealed class CipherClassicalTests
{
    private readonly CipherService service = new(CipherTestData.Catalog);

    [Theory]
    [InlineData("caesar", "Hello, World!", "Khoor, Zruog!")]
    [InlineData("rot13", "Hello, World!", "Uryyb, Jbeyq!")]
    [InlineData("rot47", "Hello, World!", "w6==@[ (@C=5P")]
    [InlineData("atbash", "Hello, World!", "Svool, Dliow!")]
    public void Encrypt_FixedAlphabetCiphers_MatchKnownOutput(string cipherId, string plaintext, string expected)
    {
        var request = new CipherRequest { CipherId = cipherId };

        Assert.Equal(expected, service.Encrypt(request, plaintext));
        Assert.Equal(plaintext, service.Decrypt(request, expected));
    }

    [Theory]
    [InlineData(3, "xyz ABC", "abc DEF")]
    [InlineData(-1, "abc", "zab")]
    [InlineData(29, "abc", "def")]
    public void Caesar_WrapsAnyShift(int shift, string plaintext, string expected)
    {
        var request = new CipherRequest { CipherId = "caesar", Shift = shift };

        Assert.Equal(expected, service.Encrypt(request, plaintext));
        Assert.Equal(plaintext, service.Decrypt(request, expected));
    }

    [Fact]
    public void Vigenere_MatchesTextbookExample()
    {
        var request = new CipherRequest { CipherId = "vigenere", Keyword = "LEMON" };

        Assert.Equal("LXFOPV EF RNHR!", service.Encrypt(request, "ATTACK AT DAWN!"));
        Assert.Equal("attack at dawn", service.Decrypt(request with { Keyword = "lemon" }, "lxfopv ef rnhr"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("lem0n")]
    public void Vigenere_InvalidKeyword_IsReported(string keyword)
    {
        var request = new CipherRequest { CipherId = "vigenere", Keyword = keyword };

        Assert.Single(service.Validate(request));
        Assert.Throws<CipherException>(() => service.Encrypt(request, "text"));
    }

    [Fact]
    public void Xor_EncryptsBytesAndRoundTrips()
    {
        var request = new CipherRequest
        {
            CipherId = "xor",
            Key = "20",
            KeyEncoding = ToolEncoding.Hex,
            CiphertextFormat = ToolEncodingFormat.HexLower,
        };

        Assert.Equal("616263", service.Encrypt(request, "ABC"));
        Assert.Equal("ABC", service.Decrypt(request, "616263"));
    }

    [Fact]
    public void Xor_RepeatingUtf8Key_RoundTrips()
    {
        var request = new CipherRequest { CipherId = "xor", Key = "key", KeyEncoding = ToolEncoding.Utf8 };

        Assert.Equal(CipherTestData.SampleText, service.Decrypt(request, service.Encrypt(request, CipherTestData.SampleText)));
    }

    [Fact]
    public void Xor_EmptyKey_IsReported()
    {
        var request = new CipherRequest { CipherId = "xor" };

        Assert.Equal("Enter a key.", Assert.Single(service.Validate(request)));
    }

    [Fact]
    public void Catalog_MarksClassicalCiphersInsecure()
    {
        Assert.All(CipherTestData.Catalog.Ciphers.Where(cipher => cipher.Kind == CipherKind.Classical), cipher => Assert.True(cipher.IsInsecure));
    }
}
