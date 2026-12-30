using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.BrowseModes.Configuration;
using Jellyfin.Plugin.BrowseModes.Data;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.BrowseModes;

/// <summary>
/// Downloads and parses the snapshot ranked lists for the non-TMDb sources.
/// </summary>
/// <remarks>
/// Each source is fetched by a configured URL (or a built-in default) and parsed into a flat list
/// of titles, then handed to <see cref="SourceListStore"/> so the controller can serve it from
/// SQLite. A failed refresh keeps the last stored list, so a transient error never empties a view.
/// </remarks>
public sealed class SnapshotListFetcher
{
    private const string RottenTomatoesShowsAudienceTopRatedUrl =
        "https://www.rottentomatoes.com/browse/tv_series_browse/sort:audience_highest";

    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36";

    private static readonly IReadOnlyDictionary<(string Key, string Kind), string> DefaultUrls =
        new Dictionary<(string, string), string>
        {
            [("imdb", "trending")] = "https://raw.githubusercontent.com/crazyuploader/IMDb-Top-50/main/data/popular/movies.json",
            [("imdb", "toprated")] = "https://raw.githubusercontent.com/crazyuploader/IMDb-Top-50/main/data/top250/movies.json",
            [("imdb-shows", "trending")] = "https://raw.githubusercontent.com/crazyuploader/IMDb-Top-50/main/data/popular/shows.json",
            [("imdb-shows", "toprated")] = "https://raw.githubusercontent.com/crazyuploader/IMDb-Top-50/main/data/top250/shows.json",
            [("letterboxd", "toprated")] = "https://raw.githubusercontent.com/L-Dot/Letterboxd-list-scraper/master/example_output/json/lb_top250.json",
            [("rottentomatoes", "toprated")] = "https://raw.githubusercontent.com/minakdr/Rotten-Tomatoes-Certified-Fresh-Movies-Dataset-September-2024-Edition-/main/MoviesRatingRottenTomato.csv",
            [("rottentomatoes-shows", "trending")] = "https://www.rottentomatoes.com/browse/tv_series_browse/sort:popular",
            [("rottentomatoes-shows", "toprated")] = "https://www.rottentomatoes.com/browse/tv_series_browse/sort:critic_highest",
            // Trakt's lists live behind its API (a client_id header this fetcher does not send), so
            // these URLs are placeholders until a public snapshot mirror or a keyed fetch path
            // exists. ParseTrakt handles Trakt's JSON list shape regardless of the final URL.
            [("trakt", "trending")] = "https://PLACEHOLDER/trakt-trending.json",
            [("trakt", "toprated")] = "https://PLACEHOLDER/trakt-popular.json"
        };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SourceListStore _store;
    private readonly TmdbDiscoverClient _discoverClient;
    private readonly PosterStore _posterStore;
    private readonly ILogger<SnapshotListFetcher> _logger;

    // Caps the parallel TMDb year lookups so a refresh cannot hammer the TMDb rate limit.
    private static readonly SemaphoreSlim EnrichmentSemaphore = new(8);

    /// <summary>
    /// Initializes a new instance of the <see cref="SnapshotListFetcher"/> class.
    /// </summary>
    /// <param name="httpClientFactory">Instance of the <see cref="IHttpClientFactory"/> interface.</param>
    /// <param name="store">Instance of <see cref="SourceListStore"/>.</param>
    /// <param name="discoverClient">Instance of <see cref="TmdbDiscoverClient"/>, used for TMDb year lookups.</param>
    /// <param name="posterStore">Instance of <see cref="PosterStore"/>, used to warm posters into the cache.</param>
    /// <param name="logger">Instance of the <see cref="ILogger{SnapshotListFetcher}"/> interface.</param>
    public SnapshotListFetcher(
        IHttpClientFactory httpClientFactory,
        SourceListStore store,
        TmdbDiscoverClient discoverClient,
        PosterStore posterStore,
        ILogger<SnapshotListFetcher> logger)
    {
        _httpClientFactory = httpClientFactory;
        _store = store;
        _discoverClient = discoverClient;
        _posterStore = posterStore;
        _logger = logger;
    }

    /// <summary>
    /// Refreshes every enabled snapshot list.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when every list has been fetched and stored.</returns>
    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var sources = Plugin.Instance?.Configuration.Sources ?? new List<SourceListConfig>();
        foreach (var source in sources.Where(s => s.Enabled && !PluginConfiguration.IsRetiredSourceKey(s.Key)))
        {
            await RefreshOneAsync(source, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RefreshOneAsync(SourceListConfig source, CancellationToken cancellationToken)
    {
        if (PluginConfiguration.IsRetiredSourceKey(source.Key))
        {
            return;
        }

        var urls = ResolveUrls(source);
        if (urls.Count == 0)
        {
            _logger.LogInformation("No snapshot URL for source {Source} ({Kind}); skipping", source.Key, source.Kind);
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            var bodies = new List<string>(urls.Count);
            foreach (var url in urls)
            {
                bodies.Add(await FetchBodyAsync(client, source.Key, url, cancellationToken).ConfigureAwait(false));
            }

            IReadOnlyList<SourceListItem> items;
            IReadOnlyList<(int Index, string TtId)> imdbIds;
            if (bodies.Count > 1)
            {
                var lists = bodies.Select(body => Parse(source.Key, body).Items).ToList();
                items = MergeInterleaved(lists);
                imdbIds = Array.Empty<(int Index, string TtId)>();
            }
            else
            {
                (items, imdbIds) = Parse(source.Key, bodies[0]);
            }

            await EnrichImdbYearsAsync(items, imdbIds, cancellationToken).ConfigureAwait(false);
            await EnrichYearsByTitleAsync(source.Key, items, cancellationToken).ConfigureAwait(false);
            var posterSpecs = ResolvePosterUrls(items);
            var kind = source.Kind.Equals("trending", StringComparison.OrdinalIgnoreCase)
                ? SourceListKind.Trending
                : SourceListKind.TopRated;
            var title = DisplayTitle(source.Key, source.Kind);

            _store.ReplaceList(source.Key, kind, title, items);

            // Warm posters after the list is live so a slow download never delays the ranked data;
            // the warm is best-effort and never fails the refresh.
            await WarmPostersAsync(posterSpecs, cancellationToken).ConfigureAwait(false);

            _logger.LogInformation("Refreshed {Source} ({Kind}): {Count} titles", source.Key, source.Kind, items.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Unable to refresh snapshot list {Source} ({Kind})", source.Key, source.Kind);
        }
    }

    /// <summary>
    /// Fills in missing years on IMDb entries by resolving each row's tt id on TMDb. IMDb's
    /// snapshot JSON carries no year, and the year-aware library matching in the controller only
    /// applies when one is present. Lookup failures are swallowed so a title that cannot be
    /// enriched simply stays yearless.
    /// </summary>
    private async Task EnrichImdbYearsAsync(IReadOnlyList<SourceListItem> items, IReadOnlyList<(int Index, string TtId)> imdbIds, CancellationToken cancellationToken)
    {
        if (imdbIds.Count == 0)
        {
            return;
        }

        var lookups = new Task[imdbIds.Count];
        for (var i = 0; i < imdbIds.Count; i++)
        {
            lookups[i] = LookupImdbYearAsync(items, imdbIds[i], cancellationToken);
        }

        await Task.WhenAll(lookups).ConfigureAwait(false);
    }

    private async Task LookupImdbYearAsync(IReadOnlyList<SourceListItem> items, (int Index, string TtId) imdbId, CancellationToken cancellationToken)
    {
        await EnrichmentSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var item = items[imdbId.Index];
            var match = await _discoverClient.FindByImdbIdAsync(imdbId.TtId, item.IsSeries, cancellationToken).ConfigureAwait(false);
            if (match.HasValue && item.Year is null)
            {
                item.Year = match.Value.Year;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "Unable to resolve year for IMDb title {TtId}", imdbId.TtId);
        }
        finally
        {
            EnrichmentSemaphore.Release();
        }
    }

    /// <summary>
    /// Fills in missing years on Rotten Tomatoes and Trakt entries by searching each
    /// title on TMDb. Those sources carry no year (or an incomplete one), and the year-aware
    /// library matching in the controller only applies when one is present. Lookup failures are
    /// swallowed so a title that cannot be enriched simply stays yearless.
    /// </summary>
    private async Task EnrichYearsByTitleAsync(string sourceKey, IReadOnlyList<SourceListItem> items, CancellationToken cancellationToken)
    {
        if (!sourceKey.Equals("rottentomatoes", StringComparison.Ordinal)
            && !sourceKey.Equals("rottentomatoes-shows", StringComparison.Ordinal)
            && !sourceKey.Equals("trakt", StringComparison.Ordinal))
        {
            return;
        }

        var lookups = new List<Task>();
        foreach (var item in items)
        {
            if (item.Year is not null || string.IsNullOrWhiteSpace(item.Title))
            {
                continue;
            }

            lookups.Add(LookupYearByTitleAsync(item, cancellationToken));
        }

        if (lookups.Count == 0)
        {
            return;
        }

        await Task.WhenAll(lookups).ConfigureAwait(false);
    }

    private async Task LookupYearByTitleAsync(SourceListItem item, CancellationToken cancellationToken)
    {
        await EnrichmentSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var year = await _discoverClient.SearchForYearAsync(item.Title, item.IsSeries, cancellationToken).ConfigureAwait(false);
            if (year.HasValue && item.Year is null)
            {
                item.Year = year.Value;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "Unable to resolve year for title {Title}", item.Title);
        }
        finally
        {
            EnrichmentSemaphore.Release();
        }
    }

    private IReadOnlyList<string> ResolvePosterUrls(IReadOnlyList<SourceListItem> items)
    {
        var specs = new List<string>(items.Count);
        foreach (var item in items)
        {
            // Look every title up on TMDb so all posters share the w342 size, regardless of source.
            var spec = PosterStore.SearchPrefix + item.Title + '\u001f' + (item.Year?.ToString() ?? string.Empty)
                + (item.IsSeries ? "\u001ftv" : string.Empty);
            specs.Add(spec);
            item.PosterUrl = PosterStore.EncodeProxyUrl(spec);
        }

        return specs;
    }

    /// <summary>
    /// Pre-fetches each poster into the on-disk cache so the first client request serves from disk
    /// instead of triggering a slow TMDb lookup. Kept sequential because TMDb rate-limits searches
    /// and <see cref="PosterStore"/> already serialises downloads; failures are swallowed so one bad
    /// title never aborts the refresh.
    /// </summary>
    private async Task WarmPostersAsync(IReadOnlyList<string> posterSpecs, CancellationToken cancellationToken)
    {
        foreach (var spec in posterSpecs)
        {
            try
            {
                await _posterStore.GetOrDownloadAsync(spec, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (ex is OperationCanceledException)
                {
                    _logger.LogDebug("Poster warm cancelled");
                    return;
                }

                _logger.LogDebug(ex, "Unable to warm poster {Spec}", spec);
            }
        }
    }

    private static IReadOnlyList<string> ResolveUrls(SourceListConfig source)
    {
        if (!string.IsNullOrWhiteSpace(source.Url))
        {
            return new[] { source.Url.Trim() };
        }

        if (!DefaultUrls.TryGetValue((source.Key, source.Kind), out var url))
        {
            return Array.Empty<string>();
        }

        if (source.Key.Equals("rottentomatoes-shows", StringComparison.OrdinalIgnoreCase)
            && source.Kind.Equals("toprated", StringComparison.OrdinalIgnoreCase))
        {
            return new[] { url, RottenTomatoesShowsAudienceTopRatedUrl };
        }

        return new[] { url };
    }

    private static async Task<string> FetchBodyAsync(HttpClient client, string sourceKey, string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (sourceKey.StartsWith("rottentomatoes", StringComparison.OrdinalIgnoreCase))
        {
            request.Headers.TryAddWithoutValidation("User-Agent", BrowserUserAgent);
        }

        using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string DisplayName(string key) => key switch
    {
        "imdb" => "IMDb",
        "imdb-shows" => "IMDb",
        "letterboxd" => "Letterboxd",
        "rottentomatoes" => "Rotten Tomatoes",
        "rottentomatoes-shows" => "Rotten Tomatoes",
        "trakt" => "Trakt",
        _ => key
    };

    private static string DisplayTitle(string key, string kind)
    {
        var trending = kind.Equals("trending", StringComparison.OrdinalIgnoreCase);
        return key switch
        {
            "imdb-shows" => trending ? "IMDb Popular Shows" : "IMDb Top 250 Shows",
            "rottentomatoes-shows" => trending ? "Rotten Tomatoes Popular Shows" : "Rotten Tomatoes Top Shows",
            _ => $"{DisplayName(key)} {(trending ? "Trending" : "Top Rated")}"
        };
    }

    private static IReadOnlyList<SourceListItem> MergeInterleaved(IReadOnlyList<IReadOnlyList<SourceListItem>> lists)
    {
        var merged = new List<SourceListItem>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var maxCount = lists.Count == 0 ? 0 : lists.Max(list => list.Count);
        for (var index = 0; index < maxCount; index++)
        {
            foreach (var list in lists)
            {
                if (index >= list.Count)
                {
                    continue;
                }

                var item = list[index];
                var key = NormalizeTitle(item.Title);
                if (key.Length == 0 || !seen.Add(key))
                {
                    continue;
                }

                merged.Add(new SourceListItem
                {
                    Rank = merged.Count + 1,
                    Title = item.Title,
                    Year = item.Year,
                    PosterUrl = item.PosterUrl,
                    IsSeries = item.IsSeries
                });
            }
        }

        return merged;
    }

    private static string NormalizeTitle(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var builder = new System.Text.StringBuilder();
        foreach (var c in name.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    private static (IReadOnlyList<SourceListItem> Items, IReadOnlyList<(int Index, string TtId)> ImdbIds) Parse(string key, string body)
    {
        if (key.Equals("imdb", StringComparison.Ordinal))
        {
            return ParseImdb(body, isSeries: false);
        }

        if (key.Equals("imdb-shows", StringComparison.Ordinal))
        {
            return ParseImdb(body, isSeries: true);
        }

        if (key.Equals("letterboxd", StringComparison.Ordinal))
        {
            return (ParseLetterboxd(body), Array.Empty<(int Index, string TtId)>());
        }

        if (key.Equals("rottentomatoes", StringComparison.Ordinal))
        {
            return (ParseRottenTomatoes(body), Array.Empty<(int Index, string TtId)>());
        }

        if (key.Equals("rottentomatoes-shows", StringComparison.Ordinal))
        {
            return (ParseRottenTomatoesJsonLd(body), Array.Empty<(int Index, string TtId)>());
        }

        if (key.Equals("trakt", StringComparison.Ordinal))
        {
            return (ParseTrakt(body), Array.Empty<(int Index, string TtId)>());
        }

        return (Array.Empty<SourceListItem>(), Array.Empty<(int Index, string TtId)>());
    }

    internal static (IReadOnlyList<SourceListItem> Items, IReadOnlyList<(int Index, string TtId)> ImdbIds) ParseImdb(string json, bool isSeries)
    {
        using var document = JsonDocument.Parse(json);
        var items = new List<SourceListItem>();
        var imdbIds = new List<(int Index, string TtId)>();
        var position = 0;
        foreach (var element in document.RootElement.EnumerateArray())
        {
            position++;

            var title = element.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null;
            if (string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            var rank = position;
            if (element.TryGetProperty("Rank", out var rankElement) && rankElement.TryGetInt32(out var explicitRank))
            {
                rank = explicitRank;
            }

            var posterUrl = element.TryGetProperty("image", out var imageElement) ? imageElement.GetString() : null;
            var link = element.TryGetProperty("link", out var linkElement) ? linkElement.GetString() : null;
            // IMDb "link" is a full URL (https://www.imdb.com/title/tt31450459/); TMDb /find wants the bare tt id.
            var ttIdMatch = link is null ? null : Regex.Match(link, @"tt\d+", RegexOptions.IgnoreCase);
            if (ttIdMatch?.Success == true)
            {
                // Track the tt id alongside the entry's index so the year can be backfilled
                // after parsing; stored entries have no id column of their own.
                imdbIds.Add((items.Count, ttIdMatch.Value));
            }

            items.Add(new SourceListItem
            {
                Rank = rank,
                // The IMDb feed HTML-encodes titles; matching against the library needs the real characters.
                Title = WebUtility.HtmlDecode(title).Trim(),
                Year = null,
                PosterUrl = string.IsNullOrWhiteSpace(posterUrl) ? null : posterUrl,
                IsSeries = isSeries
            });
        }

        return (items, imdbIds);
    }

    private static IReadOnlyList<SourceListItem> ParseLetterboxd(string json)
    {
        using var document = JsonDocument.Parse(json);
        var items = new List<SourceListItem>();
        var position = 0;
        foreach (var element in document.RootElement.EnumerateArray())
        {
            position++;

            var title = element.TryGetProperty("Film_title", out var titleElement) ? titleElement.GetString() : null;
            if (string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            var year = element.TryGetProperty("Release_year", out var yearElement) && yearElement.TryGetInt32(out var y)
                ? (int?)y
                : null;

            items.Add(new SourceListItem
            {
                Rank = position,
                Title = title.Trim(),
                Year = year
            });
        }

        return items;
    }

    private static IReadOnlyList<SourceListItem> ParseRottenTomatoes(string csv)
    {
        // The dataset is a flat Certified Fresh dump, not an ordered chart, so the list is ranked
        // by critic score and de-duplicated by title.
        var entries = new List<(string Title, int Score)>();
        var lines = csv.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var fields = SplitCsvLine(lines[i]);
            if (fields.Count < 3)
            {
                continue;
            }

            if (i == 0 && fields[0].Equals("title", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var title = fields[0].Trim();
            if (string.IsNullOrWhiteSpace(title) || !int.TryParse(fields[2].Trim().TrimEnd('%'), out var score))
            {
                continue;
            }

            entries.Add((title, score));
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ranked = entries
            .Where(e => seen.Add(e.Title))
            .OrderByDescending(e => e.Score)
            .Take(250)
            .Select((e, index) => new SourceListItem
            {
                Rank = index + 1,
                Title = e.Title,
                Year = null
            })
            .ToList();

        return ranked;
    }

    private static IReadOnlyList<SourceListItem> ParseRottenTomatoesJsonLd(string html)
    {
        var items = new List<SourceListItem>();
        if (string.IsNullOrWhiteSpace(html))
        {
            return items;
        }

        var blocks = Regex.Matches(
            html,
            @"<script[^>]*\btype\s*=\s*[""']application/ld\+json[""'][^>]*>(.*?)</script>",
            RegexOptions.Singleline | RegexOptions.IgnoreCase);
        foreach (Match block in blocks)
        {
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(block.Groups[1].Value);
            }
            catch (JsonException)
            {
                continue;
            }

            using (document)
            {
                var itemList = FindItemList(document.RootElement);
                if (itemList is null)
                {
                    continue;
                }

                CollectRottenTomatoesItems(itemList.Value, items);
                if (items.Count > 0)
                {
                    break;
                }
            }
        }

        return items;
    }

    private static JsonElement? FindItemList(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                if (element.TryGetProperty("@type", out var type) && IsJsonLdType(type, "ItemList"))
                {
                    return element;
                }

                if (element.TryGetProperty("@graph", out var graph))
                {
                    var graphMatch = FindItemList(graph);
                    if (graphMatch is not null)
                    {
                        return graphMatch;
                    }
                }

                return null;
            case JsonValueKind.Array:
                foreach (var child in element.EnumerateArray())
                {
                    var match = FindItemList(child);
                    if (match is not null)
                    {
                        return match;
                    }
                }

                return null;
            default:
                return null;
        }
    }

    private static bool IsJsonLdType(JsonElement type, string expected)
    {
        if (type.ValueKind == JsonValueKind.String)
        {
            return string.Equals(type.GetString(), expected, StringComparison.OrdinalIgnoreCase);
        }

        if (type.ValueKind == JsonValueKind.Array)
        {
            foreach (var entry in type.EnumerateArray())
            {
                if (entry.ValueKind == JsonValueKind.String
                    && string.Equals(entry.GetString(), expected, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void CollectRottenTomatoesItems(JsonElement listElement, List<SourceListItem> items)
    {
        if (!listElement.TryGetProperty("itemListElement", out var entries))
        {
            return;
        }

        if (entries.ValueKind == JsonValueKind.Object)
        {
            // Rotten Tomatoes nests a second ItemList inside the root ItemList.
            CollectRottenTomatoesItems(entries, items);
            return;
        }

        if (entries.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (var entry in entries.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            if (entry.TryGetProperty("itemListElement", out _))
            {
                CollectRottenTomatoesItems(entry, items);
                continue;
            }

            var item = entry.TryGetProperty("item", out var nested) && nested.ValueKind == JsonValueKind.Object
                ? nested
                : entry;
            var name = ReadJsonLdString(item, "name") ?? ReadJsonLdString(entry, "name");
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var position = ReadJsonLdInt(item, "position")
                ?? ReadJsonLdInt(entry, "position")
                ?? items.Count + 1;
            if (position <= 0)
            {
                position = items.Count + 1;
            }

            var dateCreated = ReadJsonLdString(item, "dateCreated") ?? ReadJsonLdString(entry, "dateCreated");
            var image = ReadJsonLdImage(item) ?? ReadJsonLdImage(entry);
            items.Add(new SourceListItem
            {
                Rank = position,
                Title = name.Trim(),
                Year = ParseYearFromDate(dateCreated),
                PosterUrl = image,
                IsSeries = true
            });
        }
    }

    private static string? ReadJsonLdString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static int? ReadJsonLdInt(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
        {
            return number;
        }

        if (value.ValueKind == JsonValueKind.String
            && int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static string? ReadJsonLdImage(JsonElement element)
    {
        if (!element.TryGetProperty("image", out var image))
        {
            return null;
        }

        if (image.ValueKind == JsonValueKind.String)
        {
            return image.GetString();
        }

        if (image.ValueKind == JsonValueKind.Object)
        {
            return ReadJsonLdString(image, "url");
        }

        if (image.ValueKind == JsonValueKind.Array)
        {
            foreach (var entry in image.EnumerateArray())
            {
                if (entry.ValueKind == JsonValueKind.String)
                {
                    return entry.GetString();
                }

                if (entry.ValueKind == JsonValueKind.Object)
                {
                    var url = ReadJsonLdString(entry, "url");
                    if (!string.IsNullOrWhiteSpace(url))
                    {
                        return url;
                    }
                }
            }
        }

        return null;
    }

    private static int? ParseYearFromDate(string? date)
    {
        if (string.IsNullOrWhiteSpace(date) || date.Length < 4)
        {
            return null;
        }

        if (!int.TryParse(date.Substring(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var year))
        {
            return null;
        }

        return year >= 1800 && year <= 2100 ? year : null;
    }

    /// <summary>
    /// Parses a Trakt ranked list. Trakt's own API nests each entry under a "movie" or "show"
    /// object; a combined community export may instead be a flat array with a "type"/"media_type"
    /// tag. Both shapes are handled, and the movie/series flag is carried through for the
    /// controller's kind narrowing.
    /// </summary>
    private static IReadOnlyList<SourceListItem> ParseTrakt(string json)
    {
        using var document = JsonDocument.Parse(json);
        var items = new List<SourceListItem>();
        var position = 0;
        foreach (var element in document.RootElement.EnumerateArray())
        {
            position++;

            string? title;
            int? year;
            bool isSeries;

            if (element.TryGetProperty("movie", out var movie) && movie.ValueKind == JsonValueKind.Object)
            {
                title = movie.TryGetProperty("title", out var movieTitle) ? movieTitle.GetString() : null;
                year = movie.TryGetProperty("year", out var movieYear) && movieYear.TryGetInt32(out var my)
                    ? my
                    : (int?)null;
                isSeries = false;
            }
            else if (element.TryGetProperty("show", out var show) && show.ValueKind == JsonValueKind.Object)
            {
                title = show.TryGetProperty("title", out var showTitle) ? showTitle.GetString() : null;
                year = show.TryGetProperty("year", out var showYear) && showYear.TryGetInt32(out var sy)
                    ? sy
                    : (int?)null;
                isSeries = true;
            }
            else
            {
                title = element.TryGetProperty("title", out var flatTitle) ? flatTitle.GetString() : null;
                year = element.TryGetProperty("year", out var flatYear) && flatYear.TryGetInt32(out var fy)
                    ? fy
                    : (int?)null;
                var typeHint = element.TryGetProperty("type", out var typeElement)
                    ? typeElement.GetString()
                    : element.TryGetProperty("media_type", out var mediaElement)
                        ? mediaElement.GetString()
                        : null;
                isSeries = typeHint is not null
                    && (typeHint.Equals("show", StringComparison.OrdinalIgnoreCase)
                        || typeHint.Equals("tv", StringComparison.OrdinalIgnoreCase)
                        || typeHint.Equals("series", StringComparison.OrdinalIgnoreCase));
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            items.Add(new SourceListItem
            {
                Rank = position,
                Title = title.Trim(),
                Year = year,
                IsSeries = isSeries
            });
        }

        return items;
    }

    private static List<string> SplitCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields;
    }
}
