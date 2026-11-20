using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Infrastructure;

/// <summary>
/// Retrieves regional Pokédex numbering from PokéAPI and caches it in memory and on disk.
/// </summary>
/// <remarks>
/// PokéAPI's fair use policy asks clients to cache resources locally. Regional numbering for the supported
/// games does not change, so a cached response is reused without expiry. Delete the cache directory to refresh it.
/// </remarks>
public sealed class PokeApiRegionalPokedexProvider : IRegionalPokedexProvider
{
    /// <summary>
    /// The base address of the PokéAPI Pokédex resource.
    /// </summary>
    public static readonly Uri PokedexEndpoint = new("https://pokeapi.co/api/v2/pokedex/");

    private readonly HttpClient httpClient;
    private readonly string cacheDirectory;
    private readonly ConcurrentDictionary<RegionalPokedex, IReadOnlyList<RegionalPokedexEntry>> memoryCache = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PokeApiRegionalPokedexProvider"/> class.
    /// </summary>
    /// <param name="httpClient">The client used to call PokéAPI. Configure its timeout before passing it.</param>
    /// <param name="cacheDirectory">The directory that stores cached PokéAPI responses.</param>
    public PokeApiRegionalPokedexProvider(HttpClient httpClient, string cacheDirectory)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        this.cacheDirectory = cacheDirectory;
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<RegionalPokedexEntry>> GetEntriesAsync(
        RegionalPokedex pokedex,
        CancellationToken cancellationToken = default)
    {
        if (memoryCache.TryGetValue(pokedex, out var cachedEntries))
        {
            return cachedEntries;
        }

        var slug = GetSlug(pokedex);
        var cachePath = Path.Combine(cacheDirectory, $"pokedex-{slug}.json");
        var entries = await TryReadCacheAsync(cachePath, cancellationToken).ConfigureAwait(false);
        if (entries is null)
        {
            var json = await DownloadAsync(slug, cancellationToken).ConfigureAwait(false);
            entries = Parse(json);
            await TryWriteCacheAsync(cachePath, json, cancellationToken).ConfigureAwait(false);
        }

        memoryCache[pokedex] = entries;
        return entries;
    }

    /// <summary>
    /// Gets the PokéAPI name of a regional Pokédex.
    /// </summary>
    /// <param name="pokedex">The regional Pokédex.</param>
    /// <returns>The PokéAPI resource name.</returns>
    internal static string GetSlug(RegionalPokedex pokedex) => pokedex switch
    {
        RegionalPokedex.Kanto => "kanto",
        RegionalPokedex.Hoenn => "hoenn",
        RegionalPokedex.OriginalSinnoh => "original-sinnoh",
        RegionalPokedex.ExtendedSinnoh => "extended-sinnoh",
        RegionalPokedex.UpdatedJohto => "updated-johto",
        RegionalPokedex.OriginalUnova => "original-unova",
        RegionalPokedex.UpdatedUnova => "updated-unova",
        _ => throw new ArgumentOutOfRangeException(nameof(pokedex), pokedex, "The regional Pokédex is not supported.")
    };

    /// <summary>
    /// Parses and validates a PokéAPI Pokédex response.
    /// </summary>
    /// <param name="json">The response body.</param>
    /// <returns>The entries, ordered by regional number.</returns>
    /// <exception cref="RegionalPokedexUnavailableException">Thrown when the response is not a valid Pokédex.</exception>
    internal static IReadOnlyList<RegionalPokedexEntry> Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("pokemon_entries", out var entriesElement)
                || entriesElement.ValueKind != JsonValueKind.Array)
            {
                throw Invalid("The response has no Pokédex entries.");
            }

            var entries = new List<RegionalPokedexEntry>();
            var regionalNumbers = new HashSet<int>();
            var speciesIds = new HashSet<int>();
            foreach (var entryElement in entriesElement.EnumerateArray())
            {
                var entry = ParseEntry(entryElement);
                if (!regionalNumbers.Add(entry.RegionalNumber) || !speciesIds.Add(entry.SpeciesId))
                {
                    throw Invalid("The response repeats a regional number or species.");
                }

                entries.Add(entry);
            }

            if (entries.Count == 0)
            {
                throw Invalid("The response has no Pokédex entries.");
            }

            return entries.OrderBy(entry => entry.RegionalNumber).ToArray();
        }
        catch (JsonException exception)
        {
            throw new RegionalPokedexUnavailableException("The PokéAPI response is not valid JSON.", exception);
        }
        catch (Exception exception) when (exception is InvalidOperationException
            or KeyNotFoundException
            or FormatException)
        {
            throw new RegionalPokedexUnavailableException("The PokéAPI response has an unexpected shape.", exception);
        }
    }

    private static RegionalPokedexEntry ParseEntry(JsonElement entryElement)
    {
        var regionalNumber = entryElement.GetProperty("entry_number").GetInt32();
        var speciesUrl = entryElement.GetProperty("pokemon_species").GetProperty("url").GetString();
        var lastSegment = speciesUrl?.TrimEnd('/').Split('/').LastOrDefault();
        if (regionalNumber < 0
            || !int.TryParse(lastSegment, NumberStyles.None, CultureInfo.InvariantCulture, out var speciesId)
            || speciesId <= 0)
        {
            throw Invalid("The response has an invalid regional number or species address.");
        }

        return new RegionalPokedexEntry(regionalNumber, speciesId);
    }

    private static RegionalPokedexUnavailableException Invalid(string message) => new(message);

    private async Task<string> DownloadAsync(string slug, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient
                .GetStringAsync(new Uri(PokedexEndpoint, $"{slug}/"), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new RegionalPokedexUnavailableException("PokéAPI could not be reached.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new RegionalPokedexUnavailableException("PokéAPI did not respond in time.", exception);
        }
    }

    private static async Task<IReadOnlyList<RegionalPokedexEntry>?> TryReadCacheAsync(
        string cachePath,
        CancellationToken cancellationToken)
    {
        try
        {
            var json = await File.ReadAllTextAsync(cachePath, cancellationToken).ConfigureAwait(false);
            return Parse(json);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or RegionalPokedexUnavailableException)
        {
            return null;
        }
    }

    private async Task TryWriteCacheAsync(string cachePath, string json, CancellationToken cancellationToken)
    {
        var temporaryPath = $"{cachePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(cacheDirectory);
            await File.WriteAllTextAsync(temporaryPath, json, cancellationToken).ConfigureAwait(false);
            File.Move(temporaryPath, cachePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            TryDelete(temporaryPath);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
