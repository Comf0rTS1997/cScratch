using System.Text;
using cScratch.Core.Tools.Hashing;

namespace cScratch.Tests.Tools.Hashing;

public sealed class HashServiceTests
{
    private const string Abc = "abc";
    private const string CheckInput = "123456789";
    private const int LargeInputBytes = 256 * 1024;
    private const int BitsPerByte = 8;
    private const int Sha256Bytes = 32;
    private const int ShortXofBits = 128;
    private const int LongXofBits = 1024;
    private const int RandomSeed = 42;

    private static readonly HashCatalog Catalog = new();

    private readonly HashService service = new(Catalog);

    [Theory]
    [InlineData("md5", "", "d41d8cd98f00b204e9800998ecf8427e")]
    [InlineData("md5", Abc, "900150983cd24fb0d6963f7d28e17f72")]
    [InlineData("sha1", "", "da39a3ee5e6b4b0d3255bfef95601890afd80709")]
    [InlineData("sha1", Abc, "a9993e364706816aba3e25717850c26c9cd0d89d")]
    [InlineData("sha256", "", "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855")]
    [InlineData("sha256", Abc, "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")]
    [InlineData("sha512", "", "cf83e1357eefb8bdf1542850d66d8007d620e4050b5715dc83f4a921d36ce9ce47d0d13c5d85f2b0ff8318d2877eec2f63b931bd47417a81a538327af927da3e")]
    [InlineData("sha512", Abc, "ddaf35a193617abacc417349ae20413112e6fa4e89a97ea20a9eeee64b55d39a2192992a274fc1a836ba3c23a3feebbd454d4423643ce80e2a9ac94fa54ca49f")]
    [InlineData("sha3-256", "", "a7ffc6f8bf1ed76651c14756a061d662f580ff4de43b49fa82d80a4b80f8434a")]
    [InlineData("sha3-256", Abc, "3a985da74fe225b2045c172d6bd390bd855f086e3e9d525b46bfe24511431532")]
    [InlineData("keccak-256", "", "c5d2460186f7233c927e7db2dcc703c0e500b653ca82273b7bfad8045d85a470")]
    [InlineData("blake2b-512", "", "786a02f742015903c6c6fd852552d272912f4740e15847618a86e217f71f5419d25e1031afee585313896444934eb04b903a685b1448b755d56f701afe9be2ce")]
    [InlineData("blake2b-512", Abc, "ba80a53f981c4d0d6a2797b69f12f6e94c212f14685ac4b74b12bb6fdbffa2d17d87c5392aab792dc252d5de4533cc9518d38aa8dbf1925ab92386edd4009923")]
    [InlineData("blake3", "", "af1349b9f5f9a1a6a0404dea36dcc9499bcb25c9adc112b7cc9a93cae41f3262")]
    [InlineData("blake3", Abc, "6437b3ac38465133ffb63b75273a8db548c558465d79db03fd359c6cd5bd9d85")]
    [InlineData("ripemd160", "", "9c1185a5c5e9fc54612808977ee8f548b2258d31")]
    [InlineData("ripemd160", Abc, "8eb208f7e05d987a9b044a8e98c6b087f15a0bfc")]
    [InlineData("shake128", "", "7f9c2ba4e88f827d616045507605853ed73b8093f6efbc88eb1a6eacfa66ef26")]
    [InlineData("shake256", "", "46b9dd2b0ba88d13233b3feb743eeb243fcd52ea62b81b82b50c27646ed5762fd75dc4ddd8c0f200cb05019d67b592f6fc821c49479ab48640292eacb3b7c4be")]
    [InlineData("crc32", "", "00000000")]
    [InlineData("crc32", Abc, "352441c2")]
    [InlineData("crc32c", CheckInput, "e3069283")]
    [InlineData("crc64", CheckInput, "6c40df5f0b497347")]
    [InlineData("crc64-nvme", CheckInput, "ae8b14860a799888")]
    [InlineData("adler32", Abc, "024d0127")]
    [InlineData("xxh64", "", "ef46db3751d8e999")]
    [InlineData("xxh64", Abc, "44bc2cf5ad770999")]
    [InlineData("xxh3-64", "", "2d06800538d394c2")]
    [InlineData("xxh128", "", "99aa06d3014798d86001c324468d497f")]
    public void Compute_MatchesKnownVector(string algorithmId, string input, string expectedHex)
    {
        byte[] hash = service.Compute(algorithmId, Encoding.ASCII.GetBytes(input));

        Assert.Equal(expectedHex, Convert.ToHexStringLower(hash));
    }

    [Fact]
    public void ComputeHmac_Sha256_MatchesRfc4231TestCase2()
    {
        byte[] mac = service.ComputeHmac("sha256", Encoding.ASCII.GetBytes("Jefe"), Encoding.ASCII.GetBytes("what do ya want for nothing?"));

        Assert.Equal("5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843", Convert.ToHexStringLower(mac));
    }

    [Fact]
    public void ComputeHmac_EmptyKey_IsAllowed()
    {
        Assert.Equal(Sha256Bytes, service.ComputeHmac("sha256", [], Encoding.ASCII.GetBytes(Abc)).Length);
    }

    [Fact]
    public void ComputeHmac_ChecksumAlgorithm_ThrowsHashException()
    {
        Assert.Throws<HashException>(() => service.ComputeHmac("crc32", [1], [2]));
    }

    [Fact]
    public void Compute_ExtendableOutputAtChosenLength_IsPrefixOfLongerOutput()
    {
        byte[] data = Encoding.ASCII.GetBytes(Abc);

        byte[] shortHash = service.Compute("shake256", data, ShortXofBits);
        byte[] longHash = service.Compute("shake256", data, LongXofBits);

        Assert.Equal(ShortXofBits / BitsPerByte, shortHash.Length);
        Assert.Equal(shortHash, longHash[..shortHash.Length]);
    }

    [Theory]
    [InlineData("sha256", 512)]
    [InlineData("shake128", 12)]
    [InlineData("blake3", 0)]
    public void Compute_IllegalOutputLength_ThrowsHashException(string algorithmId, int outputBits)
    {
        Assert.Throws<HashException>(() => service.Compute(algorithmId, [], outputBits));
    }

    [Fact]
    public void Compute_UnknownAlgorithm_ThrowsHashException()
    {
        Assert.Throws<HashException>(() => service.Compute("sha-9000", []));
    }

    [Fact]
    public void ComputeAll_SmallInput_ReturnsOneRowPerAlgorithmInCatalogOrder()
    {
        byte[] data = Encoding.ASCII.GetBytes(Abc);

        IReadOnlyList<HashResult> results = service.ComputeAll(data, CancellationToken.None);

        Assert.Equal(Catalog.Algorithms, results.Select(result => result.Descriptor));
        Assert.All(results, result => Assert.Equal(result.Descriptor.OutputBits / BitsPerByte, result.Hash.Length));
    }

    [Fact]
    public void ComputeAll_LargeInputInParallel_MatchesSingleComputations()
    {
        byte[] data = new byte[LargeInputBytes];
        new Random(RandomSeed).NextBytes(data);

        IReadOnlyList<HashResult> results = service.ComputeAll(data, CancellationToken.None);

        Assert.All(results, result => Assert.Equal(service.Compute(result.Descriptor.Id, data), result.Hash));
    }

    [Fact]
    public void ComputeAllHmac_IncludesOnlyHmacCapableAlgorithms()
    {
        IReadOnlyList<HashResult> results = service.ComputeAllHmac(new byte[] { 1, 2, 3 }, new byte[] { 4, 5, 6 }, CancellationToken.None);

        Assert.NotEmpty(results);
        Assert.All(results, result => Assert.True(result.Descriptor.SupportsHmac));
    }

    [Fact]
    public void ComputeAll_CancelledToken_Throws()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => service.ComputeAll(new byte[LargeInputBytes], cancellation.Token));
    }

    [Fact]
    public void Catalog_FlagsBrokenAndNonCryptographicAlgorithms()
    {
        Assert.True(Catalog.Get("md5").IsBroken);
        Assert.True(Catalog.Get("sha1").IsBroken);
        Assert.False(Catalog.Get("sha256").IsBroken);
        Assert.False(Catalog.Get("crc32").IsCryptographic);
        Assert.True(Catalog.Get("shake128").IsExtendableOutput);
        Assert.True(Catalog.Get("sha3-256").SupportsHmac);
        Assert.False(Catalog.Get("xxh64").SupportsHmac);
        Assert.False(Catalog.Get("ascon-hash256").SupportsHmac);
    }
}
