using System.Buffers.Binary;
using System.IO.Hashing;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Digests;

namespace cScratch.Core.Tools.Hashing;

/// <summary>The hash table behind HashCatalog; digest sizes are in bits as the constructors expect.</summary>
internal static class HashCatalogEntries
{
    private const int BitsPerByte = 8;
    private const int Bits128 = 128;
    private const int Bits160 = 160;
    private const int Bits224 = 224;
    private const int Bits256 = 256;
    private const int Bits288 = 288;
    private const int Bits384 = 384;
    private const int Bits512 = 512;
    private const int Bits1024 = 1024;
    private const int Checksum32Bits = 32;
    private const int Checksum64Bits = 64;
    private const int Checksum128Bits = 128;
    private const int MinHmacBlockBytes = 16;

    private const HashTraits Secure = HashTraits.Cryptographic;
    private const HashTraits Broken = HashTraits.Cryptographic | HashTraits.Broken;

    public static IReadOnlyList<HashDescriptor> Create()
    {
        return [.. ShaAndMd(), .. Sponges(), .. Blake(), .. Others(), .. Checksums()];
    }

    private static HashDescriptor[] ShaAndMd()
    {
        return
        [
            Digest("md2", "MD2", HashFamily.Md, () => new MD2Digest(), Broken),
            Digest("md4", "MD4", HashFamily.Md, () => new MD4Digest(), Broken),
            Digest("md5", "MD5", HashFamily.Md, () => new MD5Digest(), Broken),
            Digest("sha1", "SHA-1", HashFamily.Sha1, () => new Sha1Digest(), Broken),
            Digest("sha224", "SHA-224", HashFamily.Sha2, () => new Sha224Digest(), Secure),
            Digest("sha256", "SHA-256", HashFamily.Sha2, () => new Sha256Digest(), Secure),
            Digest("sha384", "SHA-384", HashFamily.Sha2, () => new Sha384Digest(), Secure),
            Digest("sha512", "SHA-512", HashFamily.Sha2, () => new Sha512Digest(), Secure),
            Digest("sha512-224", "SHA-512/224", HashFamily.Sha2, () => new Sha512tDigest(Bits224), Secure),
            Digest("sha512-256", "SHA-512/256", HashFamily.Sha2, () => new Sha512tDigest(Bits256), Secure),
        ];
    }

    private static HashDescriptor[] Sponges()
    {
        return
        [
            Digest("sha3-224", "SHA3-224", HashFamily.Sha3, () => new Sha3Digest(Bits224), Secure),
            Digest("sha3-256", "SHA3-256", HashFamily.Sha3, () => new Sha3Digest(Bits256), Secure),
            Digest("sha3-384", "SHA3-384", HashFamily.Sha3, () => new Sha3Digest(Bits384), Secure),
            Digest("sha3-512", "SHA3-512", HashFamily.Sha3, () => new Sha3Digest(Bits512), Secure),
            Xof("shake128", "SHAKE128", HashFamily.Sha3, Bits256, () => new ShakeDigest(Bits128)),
            Xof("shake256", "SHAKE256", HashFamily.Sha3, Bits512, () => new ShakeDigest(Bits256)),
            Digest("keccak-224", "Keccak-224", HashFamily.Keccak, () => new KeccakDigest(Bits224), Secure),
            Digest("keccak-256", "Keccak-256", HashFamily.Keccak, () => new KeccakDigest(Bits256), Secure),
            Digest("keccak-288", "Keccak-288", HashFamily.Keccak, () => new KeccakDigest(Bits288), Secure),
            Digest("keccak-384", "Keccak-384", HashFamily.Keccak, () => new KeccakDigest(Bits384), Secure),
            Digest("keccak-512", "Keccak-512", HashFamily.Keccak, () => new KeccakDigest(Bits512), Secure),
            Digest("ascon-hash256", "Ascon-Hash256", HashFamily.Ascon, () => new AsconHash256(), Secure),
            Xof("ascon-xof128", "Ascon-XOF128", HashFamily.Ascon, Bits256, () => new AsconXof128()),
        ];
    }

    private static HashDescriptor[] Blake()
    {
        return
        [
            Digest("blake2b-160", "BLAKE2b-160", HashFamily.Blake, () => new Blake2bDigest(Bits160), Secure),
            Digest("blake2b-256", "BLAKE2b-256", HashFamily.Blake, () => new Blake2bDigest(Bits256), Secure),
            Digest("blake2b-384", "BLAKE2b-384", HashFamily.Blake, () => new Blake2bDigest(Bits384), Secure),
            Digest("blake2b-512", "BLAKE2b-512", HashFamily.Blake, () => new Blake2bDigest(Bits512), Secure),
            Digest("blake2s-128", "BLAKE2s-128", HashFamily.Blake, () => new Blake2sDigest(Bits128), Secure),
            Digest("blake2s-160", "BLAKE2s-160", HashFamily.Blake, () => new Blake2sDigest(Bits160), Secure),
            Digest("blake2s-224", "BLAKE2s-224", HashFamily.Blake, () => new Blake2sDigest(Bits224), Secure),
            Digest("blake2s-256", "BLAKE2s-256", HashFamily.Blake, () => new Blake2sDigest(Bits256), Secure),
            Xof("blake3", "BLAKE3", HashFamily.Blake, Bits256, () => new Blake3Digest(Bits256)),
        ];
    }

    private static HashDescriptor[] Others()
    {
        return
        [
            Digest("ripemd128", "RIPEMD-128", HashFamily.Ripemd, () => new RipeMD128Digest(), Secure),
            Digest("ripemd160", "RIPEMD-160", HashFamily.Ripemd, () => new RipeMD160Digest(), Secure),
            Digest("ripemd256", "RIPEMD-256", HashFamily.Ripemd, () => new RipeMD256Digest(), Secure),
            Digest("ripemd320", "RIPEMD-320", HashFamily.Ripemd, () => new RipeMD320Digest(), Secure),
            Digest("whirlpool", "Whirlpool", HashFamily.Other, () => new WhirlpoolDigest(), Secure),
            Digest("tiger", "Tiger", HashFamily.Other, () => new TigerDigest(), Secure),
            Digest("sm3", "SM3", HashFamily.Other, () => new SM3Digest(), Secure),
            Digest("gost3411-94", "GOST R 34.11-94", HashFamily.Gost, () => new Gost3411Digest(), Secure),
            Digest("streebog-256", "Streebog-256 (GOST R 34.11-2012)", HashFamily.Gost, () => new Gost3411_2012_256Digest(), Secure),
            Digest("streebog-512", "Streebog-512 (GOST R 34.11-2012)", HashFamily.Gost, () => new Gost3411_2012_512Digest(), Secure),
            Digest("skein-256-256", "Skein-256-256", HashFamily.Skein, () => new SkeinDigest(SkeinDigest.SKEIN_256, Bits256), Secure),
            Digest("skein-512-256", "Skein-512-256", HashFamily.Skein, () => new SkeinDigest(SkeinDigest.SKEIN_512, Bits256), Secure),
            Digest("skein-512-512", "Skein-512-512", HashFamily.Skein, () => new SkeinDigest(SkeinDigest.SKEIN_512, Bits512), Secure),
            Digest("skein-1024-1024", "Skein-1024-1024", HashFamily.Skein, () => new SkeinDigest(SkeinDigest.SKEIN_1024, Bits1024), Secure),
            Digest("kupyna-256", "Kupyna-256 (DSTU 7564)", HashFamily.Kupyna, () => new Dstu7564Digest(Bits256), Secure),
            Digest("kupyna-384", "Kupyna-384 (DSTU 7564)", HashFamily.Kupyna, () => new Dstu7564Digest(Bits384), Secure),
            Digest("kupyna-512", "Kupyna-512 (DSTU 7564)", HashFamily.Kupyna, () => new Dstu7564Digest(Bits512), Secure),
        ];
    }

    private static HashDescriptor[] Checksums()
    {
        return
        [
            Checksum("crc32", "CRC-32", HashFamily.Crc, Checksum32Bits, () => new Crc32(), crc => ToBigEndian(crc.GetCurrentHashAsUInt32())),
            Checksum("crc32c", "CRC-32C (Castagnoli)", HashFamily.Crc, Checksum32Bits, () => new Crc32(Crc32ParameterSet.Crc32C), crc => ToBigEndian(crc.GetCurrentHashAsUInt32())),
            Checksum("crc64", "CRC-64 (ECMA-182)", HashFamily.Crc, Checksum64Bits, () => new Crc64(), crc => ToBigEndian(crc.GetCurrentHashAsUInt64())),
            Checksum("crc64-nvme", "CRC-64/NVME", HashFamily.Crc, Checksum64Bits, () => new Crc64(Crc64ParameterSet.Nvme), crc => ToBigEndian(crc.GetCurrentHashAsUInt64())),
            Checksum("adler32", "Adler-32", HashFamily.Checksum, Checksum32Bits, () => new Adler32(), adler => ToBigEndian(adler.GetCurrentHashAsUInt32())),
            Checksum("xxh32", "xxHash32", HashFamily.XxHash, Checksum32Bits, () => new XxHash32(), xx => ToBigEndian(xx.GetCurrentHashAsUInt32())),
            Checksum("xxh64", "xxHash64", HashFamily.XxHash, Checksum64Bits, () => new XxHash64(), xx => ToBigEndian(xx.GetCurrentHashAsUInt64())),
            Checksum("xxh3-64", "XXH3-64", HashFamily.XxHash, Checksum64Bits, () => new XxHash3(), xx => ToBigEndian(xx.GetCurrentHashAsUInt64())),
            Checksum("xxh128", "XXH128", HashFamily.XxHash, Checksum128Bits, () => new XxHash128(), xx => ToBigEndian(xx.GetCurrentHashAsUInt128())),
        ];
    }

    private static HashDescriptor Digest(string id, string name, HashFamily family, Func<IDigest> createDigest, HashTraits traits)
    {
        IDigest sample = createDigest();
        int outputBits = sample.GetDigestSize() * BitsPerByte;

        // HMAC needs a block of at least 16 bytes, which rules out small-rate sponges such as Ascon-Hash256.
        Func<IDigest>? createHmacDigest = sample.GetByteLength() >= MinHmacBlockBytes ? createDigest : null;
        return new HashDescriptor(id, name, family, outputBits, traits, _ => new HashDigestFunction(createDigest()), createHmacDigest);
    }

    private static HashDescriptor Xof(string id, string name, HashFamily family, int defaultOutputBits, Func<IXof> createXof)
    {
        HashTraits traits = HashTraits.Cryptographic | HashTraits.ExtendableOutput;
        return new HashDescriptor(id, name, family, defaultOutputBits, traits, outputBytes => new HashXofFunction(createXof(), outputBytes), null);
    }

    private static HashDescriptor Checksum<T>(string id, string name, HashFamily family, int outputBits, Func<T> create, Func<T, byte[]> finish)
        where T : NonCryptographicHashAlgorithm
    {
        return new HashDescriptor(id, name, family, outputBits, HashTraits.None, _ => new HashChecksumFunction<T>(create(), finish), null);
    }

    private static byte[] ToBigEndian(uint value)
    {
        byte[] bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

    private static byte[] ToBigEndian(ulong value)
    {
        byte[] bytes = new byte[sizeof(ulong)];
        BinaryPrimitives.WriteUInt64BigEndian(bytes, value);
        return bytes;
    }

    private static byte[] ToBigEndian(UInt128 value)
    {
        byte[] bytes = new byte[Checksum128Bits / BitsPerByte];
        BinaryPrimitives.WriteUInt128BigEndian(bytes, value);
        return bytes;
    }
}
