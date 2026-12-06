using System.Collections.Frozen;

namespace cScratch.Core.Tools.Hashing;

/// <summary>Every hash, checksum and XOF the "calculate hash" dialog offers.</summary>
public sealed class HashCatalog
{
    private readonly FrozenDictionary<string, HashDescriptor> algorithmsById;

    public HashCatalog()
    {
        Algorithms = HashCatalogEntries.Create();
        algorithmsById = Algorithms.ToFrozenDictionary(algorithm => algorithm.Id, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<HashDescriptor> Algorithms { get; }

    public HashDescriptor? Find(string id)
    {
        return algorithmsById.GetValueOrDefault(id);
    }

    public HashDescriptor Get(string id)
    {
        return Find(id) ?? throw new HashException($"Unknown hash algorithm '{id}'.");
    }
}
