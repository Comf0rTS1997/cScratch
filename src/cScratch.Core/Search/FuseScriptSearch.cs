// Ported from the original Swift script search (MIT, Copyright (c) 2019 Ivan Mathy).
using cScratch.Core.Scripting;

namespace cScratch.Core.Search;

/// <summary>The original search, with each query word matched on its own in any order: Fuse over name, tags and description, a quality cut-off, then per-item bias.</summary>
public sealed class FuseScriptSearch : IScriptSearch, IMetadataSearch
{
    internal const int MaxQueryLength = 20;
    internal const int MaxQueryWordCount = 8;
    internal const string ListAllQuery = "*";
    internal const double NameWeight = 0.9;
    internal const double TagsWeight = 0.6;
    internal const double DescriptionWeight = 0.2;

    private const double FuseThreshold = 0.2;
    private const int FuseLocation = 0;
    private const int FuseDistance = 100;
    private const double MaxResultScore = 0.4;

    private readonly FuseSearcher searcher;

    public FuseScriptSearch()
    {
        searcher = new FuseSearcher(FuseThreshold, FuseLocation, FuseDistance);
    }

    public IReadOnlyList<Script> Search(IReadOnlyList<Script> scripts, string query)
    {
        ArgumentNullException.ThrowIfNull(scripts);
        return Search(scripts, MetadataOf, query);
    }

    public IReadOnlyList<T> Search<T>(IReadOnlyList<T> items, Func<T, ScriptMetadata> metadataOf, string query)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(metadataOf);
        ArgumentNullException.ThrowIfNull(query);

        // Long words and long word lists are usually accidental pastes, which the original ignores instead of fuzzy matching.
        string[] words = FuseQuery.SplitWords(query, MaxQueryWordCount + 1);
        if (IsPaste(words))
        {
            return [];
        }

        // Fuse matches nothing for an empty pattern, so skip collecting metadata.
        if (words.Length == 0)
        {
            return [];
        }

        ScriptMetadata[] metadata = CollectMetadata(items, metadataOf);
        if (words.Length == 1 && words[0] == ListAllQuery)
        {
            return Enumerable.Range(0, items.Count)
                .OrderBy(index => metadata[index].Name ?? string.Empty, StringComparer.Ordinal)
                .Select(index => items[index])
                .ToList();
        }

        return searcher.Search(FuseQuery.Create(words), metadata, PropertiesOf)
            .Where(result => result.Score < MaxResultScore)
            .OrderByDescending(result => result.IsPhraseMatch)
            .ThenBy(result => result.Score - metadata[result.Index].Bias)
            .Select(result => items[result.Index])
            .ToList();
    }

    private static bool IsPaste(string[] words)
    {
        return words.Length > MaxQueryWordCount || words.Any(word => word.Length >= MaxQueryLength);
    }

    private static ScriptMetadata MetadataOf(Script script)
    {
        return script.Metadata;
    }

    private static ScriptMetadata[] CollectMetadata<T>(IReadOnlyList<T> items, Func<T, ScriptMetadata> metadataOf)
    {
        ScriptMetadata[] metadata = new ScriptMetadata[items.Count];
        for (int index = 0; index < items.Count; index++)
        {
            metadata[index] = metadataOf(items[index])
                ?? throw new InvalidOperationException($"The metadata selector returned null for the item at index {index}.");
        }

        return metadata;
    }

    private static FuseProperty[] PropertiesOf(ScriptMetadata metadata)
    {
        return
        [
            new FuseProperty(metadata.Name, NameWeight),
            new FuseProperty(metadata.Tags, TagsWeight),
            new FuseProperty(metadata.Description, DescriptionWeight)
        ];
    }
}
