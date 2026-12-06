namespace cScratch.Core.Editing;

/// <summary>Finds every match of a query in a text.</summary>
public interface ITextFinder
{
    /// <summary>Returns all matches, or none and an error message for a query that cannot run; throws OperationCanceledException when cancelled.</summary>
    TextFindResult FindAll(string text, string query, TextFindOptions options, CancellationToken cancellationToken);
}
