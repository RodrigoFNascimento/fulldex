using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Infrastructure;

/// <summary>
/// Retrieves species Pokédex entries from PokéAPI and caches them in memory and on disk.
/// </summary>
/// <remarks>
/// Each species needs the PokéAPI <c>pokemon-species</c> and <c>pokemon</c> resources. Only the fields FullDex uses
/// are kept, combined into one cache file per species and reused without expiry, as the PokéAPI fair use policy asks.
/// Delete the cache directory to refresh it.
/// </remarks>
public sealed partial class PokeApiSpeciesDetailsProvider : ISpeciesDetailsProvider
{
    /// <summary>
    /// The base address of the PokéAPI resources.
    /// </summary>
    public static readonly Uri ApiRoot = new("https://pokeapi.co/api/v2/");

    private const string FallbackLanguage = "en";

    private static readonly string[] Numerals = ["i", "ii", "iii", "iv", "v", "vi", "vii", "viii", "ix", "x"];

    private readonly HttpClient httpClient;
    private readonly string cacheDirectory;
    private readonly ConcurrentDictionary<int, SpeciesRecord> memoryCache = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PokeApiSpeciesDetailsProvider"/> class.
    /// </summary>
    /// <param name="httpClient">The client used to call PokéAPI. Configure its timeout before passing it.</param>
    /// <param name="cacheDirectory">The directory that stores cached species entries.</param>
    public PokeApiSpeciesDetailsProvider(HttpClient httpClient, string cacheDirectory)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        this.cacheDirectory = cacheDirectory;
    }

    /// <inheritdoc />
    public async ValueTask<SpeciesDetails> GetDetailsAsync(
        int speciesId,
        RegionalPokedex? game,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(speciesId);
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);

        var record = await GetRecordAsync(speciesId, cancellationToken).ConfigureAwait(false);
        return Select(record, game, languageCode);
    }

    /// <summary>
    /// Combines PokéAPI <c>pokemon-species</c> and <c>pokemon</c> responses into the cached form, which keeps only the fields FullDex uses.
    /// </summary>
    /// <param name="speciesJson">The <c>pokemon-species</c> response body.</param>
    /// <param name="pokemonJson">The <c>pokemon</c> response body of the species' default form.</param>
    /// <returns>The combined JSON document.</returns>
    /// <exception cref="SpeciesDetailsUnavailableException">Thrown when a response is not valid JSON.</exception>
    internal static string Combine(string speciesJson, string pokemonJson)
    {
        try
        {
            var species = JsonNode.Parse(speciesJson)?.AsObject() ?? throw Invalid("The species response is empty.");
            var pokemon = JsonNode.Parse(pokemonJson)?.AsObject() ?? throw Invalid("The Pokémon response is empty.");
            var combined = new JsonObject
            {
                ["species"] = Keep(species, "id", "genera", "flavor_text_entries"),
                ["pokemon"] = Keep(pokemon, "height", "weight", "types", "past_types")
            };
            return combined.ToJsonString();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            throw new SpeciesDetailsUnavailableException("The PokéAPI response is not a valid JSON object.", exception);
        }
    }

    /// <summary>
    /// Parses and validates a combined species document.
    /// </summary>
    /// <param name="json">The combined document created by <see cref="Combine"/>.</param>
    /// <returns>The species data in every language and version PokéAPI provides.</returns>
    /// <exception cref="SpeciesDetailsUnavailableException">Thrown when the document is invalid.</exception>
    internal static SpeciesRecord Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var species = document.RootElement.GetProperty("species");
            var pokemon = document.RootElement.GetProperty("pokemon");

            var speciesId = species.GetProperty("id").GetInt32();
            var heightDecimeters = pokemon.GetProperty("height").GetInt32();
            var weightHectograms = pokemon.GetProperty("weight").GetInt32();
            if (speciesId <= 0 || heightDecimeters <= 0 || weightHectograms <= 0)
            {
                throw Invalid("The response has an invalid species identifier, height, or weight.");
            }

            var genera = species.GetProperty("genera").EnumerateArray()
                .Select(element => new LocalizedText(
                    GetName(element.GetProperty("language")),
                    element.GetProperty("genus").GetString() ?? string.Empty))
                .ToArray();
            var descriptions = species.GetProperty("flavor_text_entries").EnumerateArray()
                .Select(element => new VersionText(
                    GetName(element.GetProperty("version")),
                    GetName(element.GetProperty("language")),
                    element.GetProperty("flavor_text").GetString() ?? string.Empty))
                .ToArray();
            var types = ParseTypes(pokemon.GetProperty("types"));
            var pastTypes = pokemon.TryGetProperty("past_types", out var pastTypesElement)
                ? pastTypesElement.EnumerateArray()
                    .Select(element => new PastTypes(
                        ParseGeneration(GetName(element.GetProperty("generation"))),
                        ParseTypes(element.GetProperty("types"))))
                    .ToArray()
                : [];

            return new SpeciesRecord(speciesId, genera, descriptions, types, pastTypes, heightDecimeters, weightHectograms);
        }
        catch (JsonException exception)
        {
            throw new SpeciesDetailsUnavailableException("The PokéAPI response is not valid JSON.", exception);
        }
        catch (Exception exception) when (exception is InvalidOperationException
            or KeyNotFoundException
            or FormatException)
        {
            throw new SpeciesDetailsUnavailableException("The PokéAPI response has an unexpected shape.", exception);
        }
    }

    /// <summary>
    /// Selects the types, category, and description a game shows, in the preferred language.
    /// </summary>
    /// <param name="record">The species data.</param>
    /// <param name="game">The regional Pokédex of the save's game, or <see langword="null"/> for the latest data.</param>
    /// <param name="languageCode">The two-letter code of the preferred language.</param>
    /// <returns>The species entry.</returns>
    /// <exception cref="SpeciesDetailsUnavailableException">Thrown when the species has no category in the preferred language or English.</exception>
    internal static SpeciesDetails Select(SpeciesRecord record, RegionalPokedex? game, string languageCode)
    {
        string[] languages = [languageCode.ToLowerInvariant(), FallbackLanguage];
        var category = languages
            .Select(language => record.Genera.FirstOrDefault(text => text.Language == language)?.Text)
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text))
            ?? throw Invalid("The species has no category.");

        var types = record.Types;
        if (game is { } pokedex)
        {
            var generation = GetGeneration(pokedex);
            types = record.PastTypes
                .Where(past => past.Generation >= generation)
                .OrderBy(past => past.Generation)
                .FirstOrDefault()?.Types ?? types;
        }

        return new SpeciesDetails(
            record.SpeciesId,
            category,
            types,
            record.HeightDecimeters / 10m,
            record.WeightHectograms / 10m,
            SelectDescription(record.Descriptions, game, languages));
    }

    /// <summary>
    /// Gets the PokéAPI version names of the games that use a regional Pokédex, in order of preference.
    /// </summary>
    /// <param name="pokedex">The regional Pokédex.</param>
    /// <returns>The version names.</returns>
    internal static IReadOnlyList<string> GetVersions(RegionalPokedex pokedex) => pokedex switch
    {
        RegionalPokedex.Kanto => ["firered", "leafgreen"],
        RegionalPokedex.Hoenn => ["ruby", "sapphire", "emerald"],
        RegionalPokedex.OriginalSinnoh => ["diamond", "pearl"],
        RegionalPokedex.ExtendedSinnoh => ["platinum"],
        RegionalPokedex.UpdatedJohto => ["heartgold", "soulsilver"],
        RegionalPokedex.OriginalUnova => ["black", "white"],
        RegionalPokedex.UpdatedUnova => ["black-2", "white-2"],
        _ => throw new ArgumentOutOfRangeException(nameof(pokedex), pokedex, "The regional Pokédex is not supported.")
    };

    /// <summary>
    /// Gets the generation of the games that use a regional Pokédex.
    /// </summary>
    /// <param name="pokedex">The regional Pokédex.</param>
    /// <returns>The generation number.</returns>
    internal static int GetGeneration(RegionalPokedex pokedex) => pokedex switch
    {
        RegionalPokedex.Kanto or RegionalPokedex.Hoenn => 3,
        RegionalPokedex.OriginalSinnoh or RegionalPokedex.ExtendedSinnoh or RegionalPokedex.UpdatedJohto => 4,
        RegionalPokedex.OriginalUnova or RegionalPokedex.UpdatedUnova => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(pokedex), pokedex, "The regional Pokédex is not supported.")
    };

    /// <summary>
    /// Joins the lines of a PokéAPI description into one paragraph.
    /// </summary>
    /// <param name="text">The description as PokéAPI returns it, with the game's line and page breaks.</param>
    /// <returns>The description on one line.</returns>
    internal static string CleanDescription(string text)
    {
        var joined = SoftHyphenBreak().Replace(text, string.Empty).Replace("­", string.Empty, StringComparison.Ordinal);
        return Whitespace().Replace(joined, " ").Trim();
    }

    private static string? SelectDescription(
        IReadOnlyList<VersionText> descriptions,
        RegionalPokedex? game,
        IReadOnlyList<string> languages)
    {
        foreach (var language in languages)
        {
            var inLanguage = descriptions.Where(text => text.Language == language).ToArray();
            var match = game is { } pokedex
                ? GetVersions(pokedex)
                    .Select(version => inLanguage.FirstOrDefault(text => text.Version == version))
                    .FirstOrDefault(text => text is not null)
                : inLanguage.LastOrDefault();
            if (match is not null && !string.IsNullOrWhiteSpace(match.Text))
            {
                return CleanDescription(match.Text);
            }
        }

        return null;
    }

    private static PokemonType[] ParseTypes(JsonElement typesElement)
    {
        var types = typesElement.EnumerateArray()
            .OrderBy(element => element.TryGetProperty("slot", out var slot) ? slot.GetInt32() : 0)
            .Select(element => ParseType(GetName(element.GetProperty("type"))))
            .ToArray();
        if (types.Length is < 1 or > 2 || types.Distinct().Count() != types.Length)
        {
            throw Invalid("The response has an invalid number of types.");
        }

        return types;
    }

    private static PokemonType ParseType(string name) =>
        Enum.TryParse<PokemonType>(name, ignoreCase: true, out var type) && Enum.IsDefined(type)
            ? type
            : throw Invalid($"The response has an unknown type '{name}'.");

    private static int ParseGeneration(string name)
    {
        const string prefix = "generation-";
        var index = name.StartsWith(prefix, StringComparison.Ordinal)
            ? Array.IndexOf(Numerals, name[prefix.Length..])
            : -1;
        return index >= 0 ? index + 1 : throw Invalid($"The response has an unknown generation '{name}'.");
    }

    private static string GetName(JsonElement resource) =>
        resource.GetProperty("name").GetString() ?? throw Invalid("The response has a resource without a name.");

    private static JsonObject Keep(JsonObject source, params string[] propertyNames)
    {
        var result = new JsonObject();
        foreach (var name in propertyNames)
        {
            if (source.TryGetPropertyValue(name, out var value))
            {
                result[name] = value?.DeepClone();
            }
        }

        return result;
    }

    private static SpeciesDetailsUnavailableException Invalid(string message) => new(message);

    private async Task<SpeciesRecord> GetRecordAsync(int speciesId, CancellationToken cancellationToken)
    {
        if (memoryCache.TryGetValue(speciesId, out var cachedRecord))
        {
            return cachedRecord;
        }

        var cachePath = Path.Combine(cacheDirectory, $"species-{speciesId}.json");
        var record = await TryReadCacheAsync(cachePath, speciesId, cancellationToken).ConfigureAwait(false);
        if (record is null)
        {
            var speciesJson = await DownloadAsync($"pokemon-species/{speciesId}/", cancellationToken).ConfigureAwait(false);
            var pokemonJson = await DownloadAsync($"pokemon/{speciesId}/", cancellationToken).ConfigureAwait(false);
            var combined = Combine(speciesJson, pokemonJson);
            record = Parse(combined);
            if (record.SpeciesId != speciesId)
            {
                throw Invalid("The response describes a different species.");
            }

            await TryWriteCacheAsync(cachePath, combined, cancellationToken).ConfigureAwait(false);
        }

        memoryCache[speciesId] = record;
        return record;
    }

    private async Task<string> DownloadAsync(string relativePath, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient
                .GetStringAsync(new Uri(ApiRoot, relativePath), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new SpeciesDetailsUnavailableException("PokéAPI could not be reached.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SpeciesDetailsUnavailableException("PokéAPI did not respond in time.", exception);
        }
    }

    private static async Task<SpeciesRecord?> TryReadCacheAsync(
        string cachePath,
        int speciesId,
        CancellationToken cancellationToken)
    {
        try
        {
            var json = await File.ReadAllTextAsync(cachePath, cancellationToken).ConfigureAwait(false);
            var record = Parse(json);
            return record.SpeciesId == speciesId ? record : null;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or SpeciesDetailsUnavailableException)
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

    [GeneratedRegex(@"­\s+")]
    private static partial Regex SoftHyphenBreak();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    /// <summary>
    /// Holds the species data PokéAPI provides, in every language and version.
    /// </summary>
    /// <param name="SpeciesId">The national species identifier.</param>
    /// <param name="Genera">The category in each language.</param>
    /// <param name="Descriptions">The description in each game version and language.</param>
    /// <param name="Types">The current types, primary type first.</param>
    /// <param name="PastTypes">The types used up to earlier generations.</param>
    /// <param name="HeightDecimeters">The height in decimeters.</param>
    /// <param name="WeightHectograms">The weight in hectograms.</param>
    internal sealed record SpeciesRecord(
        int SpeciesId,
        IReadOnlyList<LocalizedText> Genera,
        IReadOnlyList<VersionText> Descriptions,
        IReadOnlyList<PokemonType> Types,
        IReadOnlyList<PastTypes> PastTypes,
        int HeightDecimeters,
        int WeightHectograms);

    /// <summary>
    /// Holds a text in one language.
    /// </summary>
    /// <param name="Language">The PokéAPI language name.</param>
    /// <param name="Text">The text.</param>
    internal sealed record LocalizedText(string Language, string Text);

    /// <summary>
    /// Holds a text from one game version in one language.
    /// </summary>
    /// <param name="Version">The PokéAPI version name.</param>
    /// <param name="Language">The PokéAPI language name.</param>
    /// <param name="Text">The text.</param>
    internal sealed record VersionText(string Version, string Language, string Text);

    /// <summary>
    /// Holds the types a species had up to and including a generation.
    /// </summary>
    /// <param name="Generation">The last generation that used these types.</param>
    /// <param name="Types">The types, primary type first.</param>
    internal sealed record PastTypes(int Generation, IReadOnlyList<PokemonType> Types);
}
