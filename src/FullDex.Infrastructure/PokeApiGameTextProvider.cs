using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using FullDex.Application;

namespace FullDex.Infrastructure;

/// <summary>
/// Retrieves localized game object names from PokéAPI and caches them in memory and on disk.
/// </summary>
/// <remarks>
/// Each name needs one PokéAPI resource, such as <c>ability</c>. Only the identifier and the names are kept, in one
/// cache file per resource, reused without expiry as the PokéAPI fair use policy asks. Delete the cache directory to
/// refresh it.
/// </remarks>
public sealed class PokeApiGameTextProvider : IGameTextProvider
{
    private const string FallbackLanguage = "en";

    private readonly HttpClient httpClient;
    private readonly string cacheDirectory;
    private readonly ConcurrentDictionary<(string Resource, int Id), IReadOnlyDictionary<string, string>> memoryCache = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PokeApiGameTextProvider"/> class.
    /// </summary>
    /// <param name="httpClient">The client used to call PokéAPI. Configure its timeout before passing it.</param>
    /// <param name="cacheDirectory">The directory that stores cached names.</param>
    public PokeApiGameTextProvider(HttpClient httpClient, string cacheDirectory)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        this.cacheDirectory = cacheDirectory;
    }

    /// <inheritdoc />
    public ValueTask<string> GetAbilityNameAsync(int abilityId, string languageCode, CancellationToken cancellationToken = default) =>
        GetNameAsync("ability", abilityId, languageCode, cancellationToken);

    /// <summary>
    /// Reduces a PokéAPI resource to the cached form, which keeps only the identifier and the names.
    /// </summary>
    /// <param name="json">The resource response body.</param>
    /// <returns>The reduced JSON document.</returns>
    /// <exception cref="GameTextUnavailableException">Thrown when the response is not a valid JSON object.</exception>
    internal static string Reduce(string json)
    {
        try
        {
            var resource = JsonNode.Parse(json)?.AsObject() ?? throw Invalid("The response is empty.");
            return new JsonObject
            {
                ["id"] = resource["id"]?.DeepClone(),
                ["names"] = resource["names"]?.DeepClone()
            }.ToJsonString();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            throw new GameTextUnavailableException("The PokéAPI response is not a valid JSON object.", exception);
        }
    }

    /// <summary>
    /// Parses and validates a reduced resource document.
    /// </summary>
    /// <param name="json">The reduced document created by <see cref="Reduce"/>.</param>
    /// <param name="id">The expected resource identifier.</param>
    /// <returns>The non-empty names keyed by PokéAPI language name.</returns>
    /// <exception cref="GameTextUnavailableException">Thrown when the document is invalid or describes another resource.</exception>
    internal static IReadOnlyDictionary<string, string> Parse(string json, int id)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.GetProperty("id").GetInt32() != id)
            {
                throw Invalid("The response describes a different resource.");
            }

            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var element in root.GetProperty("names").EnumerateArray())
            {
                var language = element.GetProperty("language").GetProperty("name").GetString();
                var name = element.GetProperty("name").GetString();
                if (!string.IsNullOrWhiteSpace(language) && !string.IsNullOrWhiteSpace(name))
                {
                    names.TryAdd(language, name.Trim());
                }
            }

            return names;
        }
        catch (JsonException exception)
        {
            throw new GameTextUnavailableException("The PokéAPI response is not valid JSON.", exception);
        }
        catch (Exception exception) when (exception is InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw new GameTextUnavailableException("The PokéAPI response has an unexpected shape.", exception);
        }
    }

    private static GameTextUnavailableException Invalid(string message) => new(message);

    private async ValueTask<string> GetNameAsync(string resource, int id, string languageCode, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);

        var names = await GetNamesAsync(resource, id, cancellationToken).ConfigureAwait(false);
        return names.TryGetValue(languageCode.ToLowerInvariant(), out var name)
            || names.TryGetValue(FallbackLanguage, out name)
                ? name
                : throw Invalid($"The {resource} has no name in English.");
    }

    private async Task<IReadOnlyDictionary<string, string>> GetNamesAsync(string resource, int id, CancellationToken cancellationToken)
    {
        if (memoryCache.TryGetValue((resource, id), out var cached))
        {
            return cached;
        }

        var cachePath = Path.Combine(cacheDirectory, $"{resource}-{id}.json");
        var names = await TryReadCacheAsync(cachePath, id, cancellationToken).ConfigureAwait(false);
        if (names is null)
        {
            var reduced = Reduce(await DownloadAsync($"{resource}/{id}/", cancellationToken).ConfigureAwait(false));
            names = Parse(reduced, id);
            await TryWriteCacheAsync(cachePath, reduced, cancellationToken).ConfigureAwait(false);
        }

        memoryCache[(resource, id)] = names;
        return names;
    }

    private async Task<string> DownloadAsync(string relativePath, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient
                .GetStringAsync(new Uri(PokeApiSpeciesDetailsProvider.ApiRoot, relativePath), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new GameTextUnavailableException("PokéAPI could not be reached.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new GameTextUnavailableException("PokéAPI did not respond in time.", exception);
        }
    }

    private static async Task<IReadOnlyDictionary<string, string>?> TryReadCacheAsync(
        string cachePath,
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Parse(await File.ReadAllTextAsync(cachePath, cancellationToken).ConfigureAwait(false), id);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or GameTextUnavailableException)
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
