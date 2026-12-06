using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Macs;
using Org.BouncyCastle.Crypto.Parameters;

namespace cScratch.Core.Tools.Hashing;

public sealed class HashService : IHashService
{
    private const int BitsPerByte = 8;
    private const int ChunkSizeBytes = 1024 * 1024;

    // Below this size thread hand-off costs more than hashing every algorithm on one thread.
    private const int ParallelThresholdBytes = 64 * 1024;

    private const int MaxExtendableOutputBits = 65_536;

    private readonly HashCatalog catalog;

    public HashService(HashCatalog catalog)
    {
        this.catalog = catalog;
    }

    public byte[] Compute(string algorithmId, ReadOnlySpan<byte> data)
    {
        HashDescriptor descriptor = catalog.Get(algorithmId);
        return Compute(descriptor, data, descriptor.OutputBits);
    }

    public byte[] Compute(string algorithmId, ReadOnlySpan<byte> data, int outputBits)
    {
        return Compute(catalog.Get(algorithmId), data, outputBits);
    }

    public byte[] ComputeHmac(string algorithmId, ReadOnlySpan<byte> key, ReadOnlySpan<byte> data)
    {
        IHashFunction function = CreateHmac(catalog.Get(algorithmId), key);
        function.Append(data);
        return function.Finish();
    }

    public IReadOnlyList<HashResult> ComputeAll(ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        return RunAll(catalog.Algorithms, descriptor => descriptor.CreateFunction(descriptor.OutputBits / BitsPerByte), data, cancellationToken);
    }

    public IReadOnlyList<HashResult> ComputeAllHmac(ReadOnlyMemory<byte> key, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        HashDescriptor[] algorithms = [.. catalog.Algorithms.Where(algorithm => algorithm.SupportsHmac)];
        return RunAll(algorithms, descriptor => CreateHmac(descriptor, key.Span), data, cancellationToken);
    }

    private static byte[] Compute(HashDescriptor descriptor, ReadOnlySpan<byte> data, int outputBits)
    {
        ValidateOutputBits(descriptor, outputBits);
        IHashFunction function = descriptor.CreateFunction(outputBits / BitsPerByte);
        function.Append(data);
        return function.Finish();
    }

    private static void ValidateOutputBits(HashDescriptor descriptor, int outputBits)
    {
        if (!descriptor.IsExtendableOutput)
        {
            if (outputBits != descriptor.OutputBits)
            {
                throw new HashException($"{descriptor.DisplayName} always produces {descriptor.OutputBits} bits.");
            }

            return;
        }

        if (outputBits <= 0 || outputBits > MaxExtendableOutputBits || outputBits % BitsPerByte != 0)
        {
            throw new HashException($"Output length must be a multiple of {BitsPerByte} bits from {BitsPerByte} to {MaxExtendableOutputBits}.");
        }
    }

    private static IHashFunction CreateHmac(HashDescriptor descriptor, ReadOnlySpan<byte> key)
    {
        if (!descriptor.SupportsHmac)
        {
            throw new HashException($"HMAC isn't available for {descriptor.DisplayName}.");
        }

        var hmac = new HMac(descriptor.CreateHmacDigest());
        byte[] keyBytes = key.ToArray();
        try
        {
            hmac.Init(new KeyParameter(keyBytes));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(keyBytes);
        }

        return new HashMacFunction(hmac);
    }

    private static HashResult[] RunAll(IReadOnlyList<HashDescriptor> algorithms, Func<HashDescriptor, IHashFunction> create, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        byte[][] hashes = new byte[algorithms.Count][];
        if (data.Length < ParallelThresholdBytes)
        {
            for (int index = 0; index < algorithms.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                hashes[index] = HashInChunks(create(algorithms[index]), data.Span, cancellationToken);
            }
        }
        else
        {
            var options = new ParallelOptions { CancellationToken = cancellationToken };
            Parallel.For(0, algorithms.Count, options, index => hashes[index] = HashInChunks(create(algorithms[index]), data.Span, cancellationToken));
        }

        cancellationToken.ThrowIfCancellationRequested();
        return [.. algorithms.Select((descriptor, index) => new HashResult(descriptor, hashes[index]))];
    }

    // Returns an empty hash on cancellation; the caller throws once all workers have stopped.
    private static byte[] HashInChunks(IHashFunction function, ReadOnlySpan<byte> data, CancellationToken cancellationToken)
    {
        for (int offset = 0; offset < data.Length; offset += ChunkSizeBytes)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return [];
            }

            function.Append(data.Slice(offset, Math.Min(ChunkSizeBytes, data.Length - offset)));
        }

        return function.Finish();
    }
}
