using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using RSAEncryptionPadding = System.Security.Cryptography.RSAEncryptionPadding;

namespace cScratch.Core.Tools.Crypto;

/// <summary>The cipher table behind CipherCatalog; sizes are in bytes and named by their bit length.</summary>
internal static class CipherCatalogEntries
{
    private const int Bits8 = 1;
    private const int Bits32 = 4;
    private const int Bits40 = 5;
    private const int Bits64 = 8;
    private const int Bits80 = 10;
    private const int Bits96 = 12;
    private const int Bits128 = 16;
    private const int Bits192 = 24;
    private const int Bits256 = 32;
    private const int Bits448 = 56;
    private const int Bits512 = 64;
    private const int Bits1024 = 128;
    private const int Bits2040 = 255;
    private const int Bits2048 = 256;
    private const int Bits8192 = 1024;
    private const int BitsPerByte = 8;
    private const int Rot13Shift = 13;

    private const string Sweet32Note = "64-bit block: keep the amount of data per key small (Sweet32).";
    private const string DesNote = "56-bit key that can be brute-forced quickly.";
    private const string TripleDesNote = "Deprecated by NIST; 64-bit block (Sweet32).";
    private const string Rc2Note = "Obsolete design with known attacks.";
    private const string SkipjackNote = "80-bit key, below modern security levels.";
    private const string TeaNote = "Equivalent keys and related-key attacks.";
    private const string Rc4Note = "Biased keystream; prohibited in TLS (RFC 7465).";
    private const string IsaacNote = "No nonce and known weak states; not a standardized cipher.";
    private const string Pkcs1Note = "Legacy padding open to padding-oracle attacks; prefer OAEP.";
    private const string ClassicalNote = "Historical cipher that offers no real secrecy.";
    private const string XorNote = "Repeating-key XOR is trivially broken.";

    private const CipherFields SymmetricFields = CipherFields.Passphrase | CipherFields.RawKey;
    private const CipherFields RsaFields = CipherFields.RsaPublicKey | CipherFields.RsaPrivateKey;

    private static readonly CipherPadding[] BlockPaddings =
        [CipherPadding.Pkcs7, CipherPadding.Iso10126, CipherPadding.X923, CipherPadding.Iso7816, CipherPadding.ZeroByte, CipherPadding.None];

    public static IReadOnlyList<CipherDescriptor> Create()
    {
        return [.. BlockCiphers(), .. StreamCiphers(), .. AeadCiphers(), .. RsaCiphers(), .. ClassicalCiphers()];
    }

    private static CipherDescriptor[] BlockCiphers()
    {
        CipherSizeSet aesKeys = CipherSizeSet.Range(Bits128, Bits256, Bits64, Bits256);
        return
        [
            Block("aes", "AES", Bits128, aesKeys, AesUtilities.CreateEngine, CipherRisk.None),
            Block("aria", "ARIA", Bits128, aesKeys, () => new AriaEngine(), CipherRisk.None),
            Block("blowfish", "Blowfish", Bits64, CipherSizeSet.Range(Bits32, Bits448, Bits8, Bits128), () => new BlowfishEngine(), CipherRisk.Caution(Sweet32Note)),
            Block("camellia", "Camellia", Bits128, aesKeys, () => new CamelliaEngine(), CipherRisk.None),
            Block("cast5", "CAST5 (CAST-128)", Bits64, CipherSizeSet.Range(Bits40, Bits128, Bits8, Bits128), () => new Cast5Engine(), CipherRisk.Caution(Sweet32Note)),
            Block("cast6", "CAST6 (CAST-256)", Bits128, CipherSizeSet.Range(Bits128, Bits256, Bits32, Bits256), () => new Cast6Engine(), CipherRisk.None),
            Block("des", "DES", Bits64, CipherSizeSet.Exactly(Bits64), () => new DesEngine(), CipherRisk.Insecure(DesNote)),
            Block("3des", "Triple DES (DESede)", Bits64, CipherSizeSet.Range(Bits128, Bits192, Bits64, Bits192), () => new DesEdeEngine(), CipherRisk.Insecure(TripleDesNote)),
            Block("gost28147", "GOST 28147-89", Bits64, CipherSizeSet.Exactly(Bits256), () => new Gost28147Engine(), CipherRisk.Caution(Sweet32Note)),
            Block("idea", "IDEA", Bits64, CipherSizeSet.Exactly(Bits128), () => new IdeaEngine(), CipherRisk.Caution(Sweet32Note)),
            Block("kalyna-128", "Kalyna-128 (DSTU 7624)", Bits128, CipherSizeSet.Range(Bits128, Bits256, Bits128, Bits256), () => new Dstu7624Engine(Bits128 * BitsPerByte), CipherRisk.None),
            Block("kalyna-256", "Kalyna-256 (DSTU 7624)", Bits256, CipherSizeSet.Range(Bits256, Bits512, Bits256, Bits512), () => new Dstu7624Engine(Bits256 * BitsPerByte), CipherRisk.None),
            Block("kalyna-512", "Kalyna-512 (DSTU 7624)", Bits512, CipherSizeSet.Exactly(Bits512), () => new Dstu7624Engine(Bits512 * BitsPerByte), CipherRisk.None),
            Block("noekeon", "Noekeon", Bits128, CipherSizeSet.Exactly(Bits128), () => new NoekeonEngine(), CipherRisk.None),
            Block("rc2", "RC2", Bits64, CipherSizeSet.Range(Bits8, Bits1024, Bits8, Bits128), () => new RC2Engine(), CipherRisk.Insecure(Rc2Note)),
            Block("rc5", "RC5-32/12", Bits64, CipherSizeSet.Range(Bits8, Bits2040, Bits8, Bits128), () => new RC532Engine(), CipherRisk.Caution(Sweet32Note)),
            Block("rc6", "RC6", Bits128, aesKeys, () => new RC6Engine(), CipherRisk.None),
            Block("rijndael-256", "Rijndael-256 (256-bit block)", Bits256, CipherSizeSet.Range(Bits128, Bits256, Bits32, Bits256), () => new RijndaelEngine(Bits256 * BitsPerByte), CipherRisk.None),
            Block("seed", "SEED", Bits128, CipherSizeSet.Exactly(Bits128), () => new SeedEngine(), CipherRisk.None),
            Block("serpent", "Serpent", Bits128, aesKeys, () => new SerpentEngine(), CipherRisk.None),
            Block("sm4", "SM4", Bits128, CipherSizeSet.Exactly(Bits128), () => new SM4Engine(), CipherRisk.None),
            Block("skipjack", "Skipjack", Bits64, CipherSizeSet.Exactly(Bits80), () => new SkipjackEngine(), CipherRisk.Insecure(SkipjackNote)),
            Block("tea", "TEA", Bits64, CipherSizeSet.Exactly(Bits128), () => new TeaEngine(), CipherRisk.Insecure(TeaNote)),
            Block("xtea", "XTEA", Bits64, CipherSizeSet.Exactly(Bits128), () => new XteaEngine(), CipherRisk.Caution(Sweet32Note)),
            Block("threefish-256", "Threefish-256", Bits256, CipherSizeSet.Exactly(Bits256), () => new ThreefishEngine(Bits256 * BitsPerByte), CipherRisk.None),
            Block("threefish-512", "Threefish-512", Bits512, CipherSizeSet.Exactly(Bits512), () => new ThreefishEngine(Bits512 * BitsPerByte), CipherRisk.None),
            Block("threefish-1024", "Threefish-1024", Bits1024, CipherSizeSet.Exactly(Bits1024), () => new ThreefishEngine(Bits1024 * BitsPerByte), CipherRisk.None),
            Block("twofish", "Twofish", Bits128, aesKeys, () => new TwofishEngine(), CipherRisk.None),
        ];
    }

    private static CipherDescriptor[] StreamCiphers()
    {
        CipherSizeSet shortOrLongKey = CipherSizeSet.Range(Bits128, Bits256, Bits128, Bits256);
        CipherSizeSet vmpcSizes = CipherSizeSet.Range(Bits128, Bits512, Bits8, Bits256);
        return
        [
            Stream("chacha20", "ChaCha20 (RFC 8439)", CipherSizeSet.Exactly(Bits256), CipherSizeSet.Exactly(Bits96), () => new ChaCha7539Engine(), CipherRisk.None),
            Stream("chacha20-legacy", "ChaCha20 (original, 64-bit nonce)", shortOrLongKey, CipherSizeSet.Exactly(Bits64), () => new ChaChaEngine(), CipherRisk.None),
            Stream("xchacha20", "XChaCha20", CipherSizeSet.Exactly(Bits256), CipherSizeSet.Exactly(Bits192), () => new XChaCha20Engine(), CipherRisk.None),
            Stream("salsa20", "Salsa20", shortOrLongKey, CipherSizeSet.Exactly(Bits64), () => new Salsa20Engine(), CipherRisk.None),
            Stream("xsalsa20", "XSalsa20", CipherSizeSet.Exactly(Bits256), CipherSizeSet.Exactly(Bits192), () => new XSalsa20Engine(), CipherRisk.None),
            Stream("hc128", "HC-128", CipherSizeSet.Exactly(Bits128), CipherSizeSet.Exactly(Bits128), () => new HC128Engine(), CipherRisk.None),
            Stream("hc256", "HC-256", shortOrLongKey, shortOrLongKey, () => new HC256Engine(), CipherRisk.None),
            Stream("vmpc", "VMPC", vmpcSizes, CipherSizeSet.Range(Bits128, Bits512, Bits8, Bits128), () => new VmpcEngine(), CipherRisk.None),
            Stream("vmpc-ksa3", "VMPC-KSA3", vmpcSizes, CipherSizeSet.Range(Bits128, Bits512, Bits8, Bits128), () => new VmpcKsa3Engine(), CipherRisk.None),
            Stream("rc4", "RC4 (ARCFOUR)", CipherSizeSet.Range(Bits40, Bits2048, Bits8, Bits128), null, () => new RC4Engine(), CipherRisk.Insecure(Rc4Note)),
            Stream("isaac", "ISAAC", CipherSizeSet.Range(Bits8, Bits8192, Bits8, Bits256), null, () => new IsaacEngine(), CipherRisk.Insecure(IsaacNote)),
        ];
    }

    private static CipherDescriptor[] AeadCiphers()
    {
        CipherSizeSet fullTag = CipherSizeSet.Exactly(Bits128);
        return
        [
            Aead("chacha20-poly1305", "ChaCha20-Poly1305 (RFC 8439)", CipherSizeSet.Exactly(Bits256), CipherSizeSet.Exactly(Bits96), fullTag, () => new ChaCha20Poly1305()),
            Aead("xchacha20-poly1305", "XChaCha20-Poly1305", CipherSizeSet.Exactly(Bits256), CipherSizeSet.Exactly(Bits192), fullTag, () => new XChaCha20Poly1305()),
            Aead("ascon-aead128", "Ascon-AEAD128 (NIST SP 800-232)", CipherSizeSet.Exactly(Bits128), CipherSizeSet.Exactly(Bits128), fullTag, () => new AsconAead128()),
            Aead("grain128-aead", "Grain-128AEAD", CipherSizeSet.Exactly(Bits128), CipherSizeSet.Exactly(Bits96), CipherSizeSet.Exactly(Bits64), () => new Grain128AeadEngine()),
        ];
    }

    private static CipherDescriptor[] RsaCiphers()
    {
        return
        [
            Rsa("rsa-oaep-sha256", "RSA-OAEP (SHA-256)", RSAEncryptionPadding.OaepSHA256, CipherRisk.None),
            Rsa("rsa-oaep-sha512", "RSA-OAEP (SHA-512)", RSAEncryptionPadding.OaepSHA512, CipherRisk.None),
            Rsa("rsa-oaep-sha1", "RSA-OAEP (SHA-1)", RSAEncryptionPadding.OaepSHA1, CipherRisk.None),
            Rsa("rsa-pkcs1", "RSA PKCS#1 v1.5", RSAEncryptionPadding.Pkcs1, CipherRisk.Insecure(Pkcs1Note)),
        ];
    }

    private static CipherDescriptor[] ClassicalCiphers()
    {
        return
        [
            Classical("caesar", "Caesar", CipherFields.Shift, new CipherCaesarEngine(), ClassicalNote),
            Classical("rot13", "ROT13", CipherFields.None, new CipherCaesarEngine(Rot13Shift), ClassicalNote),
            Classical("rot47", "ROT47", CipherFields.None, new CipherRot47Engine(), ClassicalNote),
            Classical("atbash", "Atbash", CipherFields.None, new CipherAtbashEngine(), ClassicalNote),
            Classical("vigenere", "Vigenère", CipherFields.Keyword, new CipherVigenereEngine(), ClassicalNote),
            Classical("xor", "XOR (repeating key)", CipherFields.RawKey, new CipherXorEngine(), XorNote),
        ];
    }

    private static CipherDescriptor Block(string id, string name, int blockSizeBytes, CipherSizeSet keySizes, Func<IBlockCipher> createEngine, CipherRisk risk)
    {
        return new CipherDescriptor(id, name, CipherKind.Block, risk, new CipherSymmetricEngine())
        {
            BlockSizeBytes = blockSizeBytes,
            KeySizes = keySizes,
            Modes = CipherModeRules.ForBlockSize(blockSizeBytes),
            DefaultMode = CipherModeRules.DefaultFor(blockSizeBytes),
            Paddings = BlockPaddings,
            BaseFields = SymmetricFields,
            CreateBlockCipher = createEngine,
        };
    }

    private static CipherDescriptor Stream(string id, string name, CipherSizeSet keySizes, CipherSizeSet? nonceSizes, Func<IStreamCipher> createEngine, CipherRisk risk)
    {
        return new CipherDescriptor(id, name, CipherKind.Stream, risk, new CipherSymmetricEngine())
        {
            KeySizes = keySizes,
            NonceSizes = nonceSizes,
            BaseFields = SymmetricFields,
            CreateStreamCipher = createEngine,
        };
    }

    private static CipherDescriptor Aead(string id, string name, CipherSizeSet keySizes, CipherSizeSet nonceSizes, CipherSizeSet tagSizes, Func<IAeadCipher> createCipher)
    {
        return new CipherDescriptor(id, name, CipherKind.Aead, CipherRisk.None, new CipherSymmetricEngine())
        {
            KeySizes = keySizes,
            NonceSizes = nonceSizes,
            TagSizes = tagSizes,
            BaseFields = SymmetricFields,
            CreateAeadCipher = createCipher,
        };
    }

    private static CipherDescriptor Rsa(string id, string name, RSAEncryptionPadding padding, CipherRisk risk)
    {
        return new CipherDescriptor(id, name, CipherKind.Asymmetric, risk, new CipherRsaEngine(padding))
        {
            BaseFields = RsaFields,
        };
    }

    private static CipherDescriptor Classical(string id, string name, CipherFields fields, CipherEngine engine, string note)
    {
        return new CipherDescriptor(id, name, CipherKind.Classical, CipherRisk.Insecure(note), engine)
        {
            BaseFields = fields,
        };
    }
}
