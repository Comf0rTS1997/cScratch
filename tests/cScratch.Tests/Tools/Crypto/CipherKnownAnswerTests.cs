using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Tests.Tools.Crypto;

public sealed class CipherKnownAnswerTests
{
    // NIST SP 800-38A, F.2.1 CBC-AES128.Encrypt.
    private const string Aes128CbcKey = "2b7e151628aed2a6abf7158809cf4f3c";
    private const string Aes128CbcIv = "000102030405060708090a0b0c0d0e0f";
    private const string Aes128CbcPlaintext =
        "6bc1bee22e409f96e93d7e117393172aae2d8a571e03ac9c9eb76fac45af8e5130c81c46a35ce411e5fbc1191a0a52eff69f2445df4f9b17ad2b417be66c3710";
    private const string Aes128CbcCiphertext =
        "7649abac8119b246cee98e9b12e9197d5086cb9b507219ee95db113a917678b273bed6b8e3c1743b7116e69e222295163ff1caa1681fac09120eca307586e1a7";

    // GCM specification (McGrew and Viega) test case 2.
    private const string GcmZeroKey = "00000000000000000000000000000000";
    private const string GcmZeroNonce = "000000000000000000000000";
    private const string GcmZeroPlaintext = "00000000000000000000000000000000";
    private const string GcmZeroCiphertextAndTag = "0388dace60b6a392f328c2b971b2fe78ab6e47d42cec13bdf53a67b21257bddf";

    // GCM specification (McGrew and Viega) test case 4, with associated data.
    private const string GcmKey = "feffe9928665731c6d6a8f9467308308";
    private const string GcmNonce = "cafebabefacedbaddecaf888";
    private const string GcmAssociatedData = "feedfacedeadbeeffeedfacedeadbeefabaddad2";
    private const string GcmPlaintext =
        "d9313225f88406e5a55909c5aff5269a86a7a9531534f7da2e4c303d8a318a721c3c0c95956809532fcf0e2449a6b525b16aedf5aa0de657ba637b39";
    private const string GcmCiphertextAndTag =
        "42831ec2217774244b7221b784d0d49ce3aa212f2c02a4e035c17e2329aca12e21d514b25466931c7d8f6a5aac84aa051ba30b396a0aac973d58e091"
        + "5bc94fbc3221a5db94fae95ae7121a47";

    // RFC 8439 section 2.8.2 AEAD_CHACHA20_POLY1305.
    private const string ChaChaKey = "808182838485868788898a8b8c8d8e8f909192939495969798999a9b9c9d9e9f";
    private const string ChaChaNonce = "070000004041424344454647";
    private const string ChaChaAssociatedData = "50515253c0c1c2c3c4c5c6c7";
    private const string ChaChaPlaintext =
        "Ladies and Gentlemen of the class of '99: If I could offer you only one tip for the future, sunscreen would be it.";
    private const string ChaChaCiphertextAndTag =
        "d31a8d34648e60db7b86afbc53ef7ec2a4aded51296e08fea9e2b5a736ee62d63dbea45e8ca9671282fafb69da92728b1a71de0a9e060b2905d6a5b67ecd3b36"
        + "92ddbd7f2d778b8c9803aee328091b58fab324e4fad675945585808b4831d7bc3ff4def08e4b7a9de576d26586cec64b6116"
        + "1ae10b594f09e26a7e902ecbd0600691";

    // Classic DES worked example (key 133457799BBCDFF1).
    private const string DesKey = "133457799bbcdff1";
    private const string DesPlaintext = "0123456789abcdef";
    private const string DesCiphertext = "85e813540f0ab405";

    private readonly CipherService service = new(CipherTestData.Catalog);

    [Fact]
    public void Aes128Cbc_MatchesNistSp80038a()
    {
        CipherRequest request = RawHex("aes", CipherMode.Cbc, Aes128CbcKey, Aes128CbcIv) with { Padding = CipherPadding.None };

        Assert.Equal(Aes128CbcCiphertext, service.Encrypt(request, Aes128CbcPlaintext));
        Assert.Equal(Aes128CbcPlaintext, service.Decrypt(request, Aes128CbcCiphertext));
    }

    [Fact]
    public void AesGcm_ZeroKey_MatchesGcmSpecTestCase2()
    {
        CipherRequest request = RawHex("aes", CipherMode.Gcm, GcmZeroKey, GcmZeroNonce);

        Assert.Equal(GcmZeroCiphertextAndTag, service.Encrypt(request, GcmZeroPlaintext));
        Assert.Equal(GcmZeroPlaintext, service.Decrypt(request, GcmZeroCiphertextAndTag));
    }

    [Fact]
    public void AesGcm_WithAssociatedData_MatchesGcmSpecTestCase4()
    {
        CipherRequest request = RawHex("aes", CipherMode.Gcm, GcmKey, GcmNonce) with
        {
            AssociatedData = GcmAssociatedData,
            AssociatedDataEncoding = ToolEncoding.Hex,
        };

        Assert.Equal(GcmCiphertextAndTag, service.Encrypt(request, GcmPlaintext));
        Assert.Equal(GcmPlaintext, service.Decrypt(request, GcmCiphertextAndTag));
    }

    [Fact]
    public void ChaCha20Poly1305_MatchesRfc8439()
    {
        CipherRequest request = RawHex("chacha20-poly1305", CipherMode.None, ChaChaKey, ChaChaNonce) with
        {
            AssociatedData = ChaChaAssociatedData,
            AssociatedDataEncoding = ToolEncoding.Hex,
            PlaintextEncoding = ToolEncoding.Utf8,
        };

        Assert.Equal(ChaChaCiphertextAndTag, service.Encrypt(request, ChaChaPlaintext));
        Assert.Equal(ChaChaPlaintext, service.Decrypt(request, ChaChaCiphertextAndTag));
    }

    [Fact]
    public void DesEcb_MatchesClassicWorkedExample()
    {
        CipherRequest request = RawHex("des", CipherMode.Ecb, DesKey, string.Empty) with { Padding = CipherPadding.None };

        Assert.Equal(DesCiphertext, service.Encrypt(request, DesPlaintext));
        Assert.Equal(DesPlaintext, service.Decrypt(request, DesCiphertext));
    }

    private static CipherRequest RawHex(string cipherId, CipherMode mode, string keyHex, string ivHex)
    {
        return new CipherRequest
        {
            CipherId = cipherId,
            Mode = mode,
            KeySource = CipherKeySource.RawKey,
            Key = keyHex,
            Iv = ivHex,
            Layout = CipherOutputLayout.Raw,
            PlaintextEncoding = ToolEncoding.Hex,
            CiphertextFormat = ToolEncodingFormat.HexLower,
        };
    }
}
