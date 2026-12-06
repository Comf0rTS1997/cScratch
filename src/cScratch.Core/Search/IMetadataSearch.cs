using cScratch.Core.Scripting;

namespace cScratch.Core.Search;

/// <summary>Ranks any picker item, script or native tool, by its script-style metadata using the original rules.</summary>
public interface IMetadataSearch
{
    /// <summary>Returns the matching items best first; metadataOf is called at most once per item and must not return null.</summary>
    IReadOnlyList<T> Search<T>(IReadOnlyList<T> items, Func<T, ScriptMetadata> metadataOf, string query);
}
