// Ported from fuse-swift (https://github.com/IvanMathy/fuse-swift), MIT, Copyright (c) 2017 Kirollos Risk.
namespace cScratch.Core.Search;

/// <summary>fuse-swift's case-insensitive fuzzy search over weighted item properties, matching each query word on its own.</summary>
internal sealed class FuseSearcher
{
    private const double FullWeight = 1;
    private const double ExactFullWeightScore = 0.001;

    private readonly double threshold;
    private readonly int location;
    private readonly int distance;

    public FuseSearcher(double threshold, int location, int distance)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(location);
        ArgumentOutOfRangeException.ThrowIfNegative(distance);
        this.threshold = threshold;
        this.location = location;
        this.distance = distance;
    }

    /// <summary>Scores every item and returns the matches, phrase matches first, stable-sorted by ascending score.</summary>
    public IReadOnlyList<FuseResult> Search<T>(string query, IReadOnlyList<T> items, Func<T, IReadOnlyList<FuseProperty>> propertiesOf)
    {
        return Search(FuseQuery.Create(query), items, propertiesOf);
    }

    /// <summary>Scores every item against an already built query; an item has to match every word in some property.</summary>
    public IReadOnlyList<FuseResult> Search<T>(FuseQuery? query, IReadOnlyList<T> items, Func<T, IReadOnlyList<FuseProperty>> propertiesOf)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(propertiesOf);

        if (query is null)
        {
            return [];
        }

        List<FuseResult> results = [];
        string?[] loweredValues = [];
        for (int index = 0; index < items.Count; index++)
        {
            IReadOnlyList<FuseProperty> properties = propertiesOf(items[index]);
            if (loweredValues.Length < properties.Count)
            {
                loweredValues = new string?[properties.Count];
            }

            LowerValues(properties, loweredValues);
            if (ScoreItem(query, properties, loweredValues) is double score)
            {
                results.Add(new FuseResult(index, score, IsPhraseMatch(query, properties, loweredValues)));
            }
        }

        return results.OrderByDescending(result => result.IsPhraseMatch).ThenBy(result => result.Score).ToList();
    }

    /// <summary>Returns the score of one text, or null when the pattern is empty or does not match.</summary>
    public double? Search(FusePattern? pattern, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (pattern is null)
        {
            return null;
        }

        return ScoreLowered(pattern, value.ToLowerInvariant());
    }

    private static void LowerValues(IReadOnlyList<FuseProperty> properties, string?[] loweredValues)
    {
        for (int index = 0; index < properties.Count; index++)
        {
            loweredValues[index] = properties[index].Value?.ToLowerInvariant();
        }
    }

    private static int IndexOfHeaviest(IReadOnlyList<FuseProperty> properties)
    {
        int heaviest = -1;
        for (int index = 0; index < properties.Count; index++)
        {
            if (heaviest < 0 || properties[index].Weight > properties[heaviest].Weight)
            {
                heaviest = index;
            }
        }

        return heaviest;
    }

    private double? ScoreLowered(FusePattern pattern, string loweredValue)
    {
        double score = FuseBitap.Score(pattern, loweredValue, threshold, location, distance);
        return score == FuseBitap.NoMatchScore ? null : score;
    }

    // The words' scores average, so one word alone scores exactly as the whole query used to.
    private double? ScoreItem(FuseQuery query, IReadOnlyList<FuseProperty> properties, string?[] loweredValues)
    {
        double totalScore = 0;
        for (int index = 0; index < query.Tokens.Count; index++)
        {
            if (ScoreToken(query.Tokens[index], properties, loweredValues) is not double tokenScore)
            {
                return null;
            }

            totalScore += tokenScore;
        }

        return totalScore / query.Tokens.Count;
    }

    private double? ScoreToken(FusePattern token, IReadOnlyList<FuseProperty> properties, string?[] loweredValues)
    {
        double totalScore = 0;
        int scoreCount = 0;
        for (int index = 0; index < properties.Count; index++)
        {
            string? loweredValue = loweredValues[index];
            if (loweredValue is null || ScoreLowered(token, loweredValue) is not double result)
            {
                continue;
            }

            double propertyWeight = properties[index].Weight;
            double weight = propertyWeight == FullWeight ? FullWeight : FullWeight - propertyWeight;
            bool isExactAtFullWeight = result == FuseBitap.ExactMatchScore && weight == FullWeight;
            totalScore += (isExactAtFullWeight ? ExactFullWeightScore : result) * weight;
            scoreCount++;
        }

        return scoreCount == 0 ? null : totalScore / scoreCount;
    }

    // Only the most important property counts, so a phrase in a description cannot outrank a name.
    private bool IsPhraseMatch(FuseQuery query, IReadOnlyList<FuseProperty> properties, string?[] loweredValues)
    {
        if (query.Phrase is null)
        {
            return false;
        }

        string? mainValue = loweredValues[IndexOfHeaviest(properties)];
        return mainValue is not null && ScoreLowered(query.Phrase, mainValue) is not null;
    }
}
