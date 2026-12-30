using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.BrowseModes;

/// <summary>
/// Cached TMDb similarity signals for a single movie or TV series.
/// </summary>
public sealed class TmdbSimilarSignals
{
    /// <summary>
    /// Gets an empty signal set used when TMDb has no data or no API key is configured.
    /// </summary>
    public static TmdbSimilarSignals Empty { get; } = new();

    /// <summary>
    /// Gets the TMDb recommendation ranks keyed by TMDb id string (0-based rank, lower is stronger).
    /// </summary>
    public Dictionary<string, int> RecommendationRanks { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the TMDb similar ranks keyed by TMDb id string (0-based rank, lower is stronger).
    /// </summary>
    public Dictionary<string, int> SimilarRanks { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets normalized thematic keywords from TMDb for the anchor item.
    /// </summary>
    public HashSet<string> Keywords { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Metadata profile of the anchor movie or series for similarity scoring.
/// </summary>
public sealed class SimilarProfile
{
    /// <summary>
    /// Gets the anchor item id.
    /// </summary>
    public Guid AnchorId { get; init; }

    /// <summary>
    /// Gets a value indicating whether the anchor is a TV series.
    /// </summary>
    public bool IsSeries { get; init; }

    /// <summary>
    /// Gets normalized genre names.
    /// </summary>
    public HashSet<string> Genres { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets cleaned, normalized thematic tags and keywords.
    /// </summary>
    public HashSet<string> Tags { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets normalized studio names.
    /// </summary>
    public HashSet<string> Studios { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the anchor production year, when known.
    /// </summary>
    public int? Year { get; init; }
}

/// <summary>
/// One candidate movie or series being scored for similarity.
/// </summary>
public sealed class SimilarCandidate
{
    /// <summary>
    /// Gets the candidate item id.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Gets the candidate display title (used as final deterministic tie-breaker).
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the candidate is a TV series.
    /// </summary>
    public bool IsSeries { get; init; }

    /// <summary>
    /// Gets normalized genre names.
    /// </summary>
    public HashSet<string> Genres { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets cleaned, normalized thematic tags.
    /// </summary>
    public HashSet<string> Tags { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets normalized studio names.
    /// </summary>
    public HashSet<string> Studios { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the candidate production year, when known.
    /// </summary>
    public int? Year { get; init; }

    /// <summary>
    /// Gets the candidate community rating, when known.
    /// </summary>
    public float? CommunityRating { get; init; }

    /// <summary>
    /// Gets the 0-based TMDb recommendation rank if the candidate appeared in TMDb recommendations.
    /// </summary>
    public int? TmdbRecommendationRank { get; init; }

    /// <summary>
    /// Gets the 0-based TMDb similar rank if the candidate appeared in TMDb similar results.
    /// </summary>
    public int? TmdbSimilarRank { get; init; }
}

/// <summary>
/// Pure similarity scorer for <c>/Discover/Similar/{itemId}</c>.
/// </summary>
/// <remarks>
/// Blends TMDb collaborative recommendations and similar titles with high-precision local
/// cross-type matching (weighted Jaccard genre overlap, cleaned thematic tags, studios, era
/// proximity, and format-bucket mismatch guards). Candidates that do not clear a minimum
/// relevance floor are dropped instead of padding the list with unrelated titles.
/// </remarks>
public static class SimilarScorer
{
    private static readonly HashSet<string> BroadGenres = new(StringComparer.OrdinalIgnoreCase)
    {
        "drama",
        "comedy",
        "action",
        "adventure"
    };

    private static readonly HashSet<string> AnimationOrKidsGenres = new(StringComparer.OrdinalIgnoreCase)
    {
        "animation",
        "anime",
        "family",
        "kids",
        "children"
    };

    private static readonly HashSet<string> NonFictionGenres = new(StringComparer.OrdinalIgnoreCase)
    {
        "documentary",
        "news"
    };

    private static readonly HashSet<string> UnscriptedGenres = new(StringComparer.OrdinalIgnoreCase)
    {
        "reality",
        "talk",
        "talk show",
        "game show",
        "soap"
    };

    /// <summary>
    /// Boilerplate or structural TMDb tags that match unrelated movies/shows and add noise.
    /// </summary>
    private static readonly HashSet<string> NoisyTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "aftercreditsstinger",
        "duringcreditsstinger",
        "based on novel or book",
        "based on novel",
        "based on book",
        "based on comic",
        "based on true story",
        "based on play or musical",
        "based on video game",
        "based on tv series",
        "based on manga",
        "based on young adult novel",
        "woman director",
        "female protagonist",
        "sequel",
        "prequel",
        "remake",
        "reboot",
        "spin off",
        "miniseries",
        "tv movie",
        "short film",
        "3d",
        "imax",
        "independent film",
        "lgbt",
        "biography",
        "anthology",
        "flashback",
        "narration",
        "voice over",
        "live action",
        "live action and animation"
    };

    /// <summary>
    /// Filters out blank and boilerplate tags, returning a normalized set of thematic tags.
    /// </summary>
    /// <param name="rawTags">Raw tags or keywords.</param>
    /// <returns>Cleaned lowercase tag set.</returns>
    public static HashSet<string> CleanTags(IEnumerable<string?>? rawTags)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (rawTags is null)
        {
            return result;
        }

        foreach (var raw in rawTags)
        {
            var tag = raw?.Trim();
            if (string.IsNullOrEmpty(tag) || tag.Length < 3 || NoisyTags.Contains(tag))
            {
                continue;
            }

            result.Add(tag);
        }

        return result;
    }

    /// <summary>
    /// Computes a similarity score for <paramref name="candidate"/> against <paramref name="profile"/>,
    /// or returns <c>null</c> when the candidate does not clear the minimum relevance floor.
    /// </summary>
    /// <param name="profile">Anchor item profile.</param>
    /// <param name="candidate">Candidate item to score.</param>
    /// <returns>A positive score when relevant, or null to exclude the candidate.</returns>
    public static double? Score(SimilarProfile profile, SimilarCandidate candidate)
    {
        if (candidate.Id == profile.AnchorId)
        {
            return null;
        }

        var hasTmdbRec = candidate.TmdbRecommendationRank.HasValue;
        var hasTmdbSimilar = candidate.TmdbSimilarRank.HasValue;
        var hasTmdbSignal = hasTmdbRec || hasTmdbSimilar;

        var formatMismatch = HasFormatMismatch(profile.Genres, candidate.Genres);
        if (formatMismatch && !hasTmdbRec)
        {
            return null;
        }

        var sharedGenres = 0;
        var sharedSpecificGenres = 0;
        var sharedGenreWeight = 0.0;
        foreach (var genre in profile.Genres)
        {
            if (!candidate.Genres.Contains(genre))
            {
                continue;
            }

            sharedGenres++;
            var weight = GenreWeight(genre);
            sharedGenreWeight += weight;
            if (!BroadGenres.Contains(genre))
            {
                sharedSpecificGenres++;
            }
        }

        var unionGenreWeight = 0.0;
        foreach (var genre in profile.Genres)
        {
            unionGenreWeight += GenreWeight(genre);
        }

        foreach (var genre in candidate.Genres)
        {
            if (!profile.Genres.Contains(genre))
            {
                unionGenreWeight += GenreWeight(genre);
            }
        }

        var genreJaccard = unionGenreWeight > 0.0 ? sharedGenreWeight / unionGenreWeight : 0.0;

        var sharedTags = 0;
        foreach (var tag in profile.Tags)
        {
            if (candidate.Tags.Contains(tag))
            {
                sharedTags++;
            }
        }

        var sharedStudios = 0;
        foreach (var studio in profile.Studios)
        {
            if (candidate.Studios.Contains(studio))
            {
                sharedStudios++;
            }
        }

        // Minimum relevance floor: never include weak single-broad-genre matches.
        if (!hasTmdbSignal)
        {
            var strongTagMatch = sharedTags >= 2 || (sharedTags >= 1 && sharedGenres >= 1);
            var strongGenreMatch =
                (sharedGenres >= 2 && genreJaccard >= 0.45)
                || (sharedSpecificGenres >= 1 && genreJaccard >= 0.55);

            if (!strongTagMatch && !strongGenreMatch)
            {
                return null;
            }
        }

        var score = 0.0;

        if (candidate.TmdbRecommendationRank is int recRank)
        {
            score += Math.Max(14.0, 30.0 - (recRank * 0.4));
        }

        if (candidate.TmdbSimilarRank is int simRank)
        {
            score += Math.Max(8.0, 18.0 - (simRank * 0.25));
        }

        score += Math.Min(sharedTags, 4) * 5.0;
        score += genreJaccard * 12.0;
        if (sharedGenres > 1)
        {
            score += Math.Min(sharedGenres - 1, 2) * 2.0;
        }

        if (sharedStudios > 0)
        {
            score += 1.5;
        }

        if (profile.Year.HasValue && candidate.Year.HasValue)
        {
            var gap = Math.Abs(profile.Year.Value - candidate.Year.Value);
            if (gap <= 8)
            {
                score += 1.0;
            }
            else if (gap > 25 && !hasTmdbRec)
            {
                score -= 1.5;
            }
        }

        if (formatMismatch)
        {
            // Only reachable when TMDb explicitly recommended it; still demote slightly.
            score -= 6.0;
        }

        if (candidate.CommunityRating is float rating)
        {
            score += Math.Clamp(rating, 0f, 10f) * 0.08;
        }

        return score > 0.0 ? score : null;
    }

    /// <summary>
    /// Scores and ranks candidates strictly by relevance, dropping items below the quality floor.
    /// </summary>
    /// <param name="profile">Anchor item profile.</param>
    /// <param name="candidates">All candidate items in the user's library.</param>
    /// <param name="limit">Maximum number of results to return.</param>
    /// <returns>Ordered candidate ids, most similar first.</returns>
    public static List<Guid> Rank(
        SimilarProfile profile,
        IEnumerable<SimilarCandidate> candidates,
        int limit)
    {
        if (limit <= 0)
        {
            return new List<Guid>();
        }

        var scored = new List<(SimilarCandidate Candidate, double Score)>();
        foreach (var candidate in candidates)
        {
            var score = Score(profile, candidate);
            if (score.HasValue)
            {
                scored.Add((candidate, score.Value));
            }
        }

        return scored
            .OrderByDescending(entry => entry.Score)
            .ThenByDescending(entry => entry.Candidate.CommunityRating ?? 0f)
            .ThenBy(entry => entry.Candidate.Title, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .Select(entry => entry.Candidate.Id)
            .ToList();
    }

    private static double GenreWeight(string genre) => BroadGenres.Contains(genre) ? 1.0 : 2.2;

    private static bool HasFormatMismatch(HashSet<string> anchorGenres, HashSet<string> candidateGenres)
    {
        if (anchorGenres.Count == 0 || candidateGenres.Count == 0)
        {
            return false;
        }

        return BucketDiffers(anchorGenres, candidateGenres, AnimationOrKidsGenres)
            || BucketDiffers(anchorGenres, candidateGenres, NonFictionGenres)
            || BucketDiffers(anchorGenres, candidateGenres, UnscriptedGenres);
    }

    private static bool BucketDiffers(
        HashSet<string> anchorGenres,
        HashSet<string> candidateGenres,
        HashSet<string> bucket)
    {
        var anchorIn = anchorGenres.Any(bucket.Contains);
        var candidateIn = candidateGenres.Any(bucket.Contains);
        return anchorIn != candidateIn;
    }
}
