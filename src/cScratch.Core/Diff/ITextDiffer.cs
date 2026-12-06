namespace cScratch.Core.Diff;

/// <summary>Computes a side-by-side line diff with intra-line highlights; CPU-bound, so callers run it off the UI thread.</summary>
public interface ITextDiffer
{
    /// <summary>Diffs left against right, throwing OperationCanceledException promptly once the token is cancelled.</summary>
    TextDiffResult Diff(string left, string right, TextDiffOptions options, CancellationToken cancellationToken);
}
