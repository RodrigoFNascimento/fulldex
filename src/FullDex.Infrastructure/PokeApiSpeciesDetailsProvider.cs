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
/// A regional form, such as Alolan Rattata, uses the <c>pokemon</c> resource of that form and a cache file of its own.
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

    private readonly PokeApiResourceCache cache;
    private readonly ConcurrentDictionary<(int SpeciesId, RegionalForm? Form), SpeciesRecord> memoryCache = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PokeApiSpeciesDetailsProvider"/> class.
    /// </summary>
    /// <param name="httpClient">The client used to call PokéAPI. Configure its timeout before passing it.</param>
    /// <param name="cacheDirectory">The directory that stores cached species entries.</param>
    public PokeApiSpeciesDetailsProvider(HttpClient httpClient, string cacheDirectory)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        cache = new PokeApiResourceCache(
            httpClient,
            cacheDirectory,
            (message, inner) => inner is null
                ? new SpeciesDetailsUnavailableException(message)
                : new SpeciesDetailsUnavailableException(message, inner));
    }

    /// <inheritdoc />
    public async ValueTask<SpeciesDetails> GetDetailsAsync(
        int speciesId,
        GameFamily? game,
        string languageCode,
        RegionalForm? form = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(speciesId);
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);

        var record = await GetRecordAsync(speciesId, form, cancellationToken).ConfigureAwait(false);
        return Select(record, game, languageCode);
    }

    /// <summary>
    /// Combines PokéAPI <c>pokemon-species</c> and <c>pokemon</c> responses into the cached form, which keeps only the fields FullDex uses.
    /// </summary>
    /// <param name="speciesJson">The <c>pokemon-species</c> response body.</param>
    /// <param name="pokemonJson">The <c>pokemon</c> response body of the species' form.</param>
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
    /// <param name="game">The family of the save's game, or <see langword="null"/> for the latest data.</param>
    /// <param name="languageCode">The two-letter code of the preferred language.</param>
    /// <returns>The species entry.</returns>
    /// <exception cref="SpeciesDetailsUnavailableException">Thrown when the species has no category in the preferred language or English.</exception>
    internal static SpeciesDetails Select(SpeciesRecord record, GameFamily? game, string languageCode)
    {
        string[] languages = [languageCode.ToLowerInvariant(), FallbackLanguage];
        var category = languages
            .Select(language => record.Genera.FirstOrDefault(text => text.Language == language)?.Text)
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text))
            ?? throw Invalid("The species has no category.");

        var types = record.Types;
        if (game is { } family)
        {
            var generation = GetGeneration(family);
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
    /// Gets the PokéAPI version names of the games of a family, in order of preference.
    /// </summary>
    /// <param name="family">The game family.</param>
    /// <returns>The version names.</returns>
    internal static IReadOnlyList<string> GetVersions(GameFamily family) => family switch
    {
        GameFamily.RedBlue => ["red", "blue"],
        GameFamily.Yellow => ["yellow"],
        GameFamily.GoldSilver => ["gold", "silver"],
        GameFamily.Crystal => ["crystal"],
        GameFamily.FireRedLeafGreen => ["firered", "leafgreen"],
        GameFamily.RubySapphireEmerald => ["ruby", "sapphire", "emerald"],
        GameFamily.DiamondPearl => ["diamond", "pearl"],
        GameFamily.Platinum => ["platinum"],
        GameFamily.HeartGoldSoulSilver => ["heartgold", "soulsilver"],
        GameFamily.BlackWhite => ["black", "white"],
        GameFamily.Black2White2 => ["black-2", "white-2"],
        GameFamily.XY => ["x", "y"],
        GameFamily.OmegaRubyAlphaSapphire => ["omega-ruby", "alpha-sapphire"],
        GameFamily.SunMoon => ["sun", "moon"],
        GameFamily.UltraSunUltraMoon => ["ultra-sun", "ultra-moon"],
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, "The game family is not supported.")
    };

    /// <summary>
    /// Gets the generation of the games of a family.
    /// </summary>
    /// <param name="family">The game family.</param>
    /// <returns>The generation number.</returns>
    internal static int GetGeneration(GameFamily family) => family switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => 1,
        GameFamily.GoldSilver or GameFamily.Crystal => 2,
        GameFamily.FireRedLeafGreen or GameFamily.RubySapphireEmerald => 3,
        GameFamily.DiamondPearl or GameFamily.Platinum or GameFamily.HeartGoldSoulSilver => 4,
        GameFamily.BlackWhite or GameFamily.Black2White2 => 5,
        GameFamily.XY or GameFamily.OmegaRubyAlphaSapphire => 6,
        GameFamily.SunMoon or GameFamily.UltraSunUltraMoon => 7,
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, "The game family is not supported.")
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
        GameFamily? game,
        IReadOnlyList<string> languages)
    {
        foreach (var language in languages)
        {
            var inLanguage = descriptions.Where(text => text.Language == language).ToArray();
            var match = game is { } family
                ? GetVersions(family)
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

    private async Task<SpeciesRecord> GetRecordAsync(int speciesId, RegionalForm? form, CancellationToken cancellationToken)
    {
        if (memoryCache.TryGetValue((speciesId, form), out var cachedRecord))
        {
            return cachedRecord;
        }

        var record = await cache.GetAsync(
            $"species-{speciesId}{PokeApiPokemonNames.GetCacheSuffix(form)}",
            async token => Combine(
                await cache.DownloadAsync($"pokemon-species/{speciesId}/", token).ConfigureAwait(false),
                await cache.DownloadAsync($"pokemon/{PokeApiPokemonNames.GetResourceName(speciesId, form)}/", token).ConfigureAwait(false)),
            json => Parse(json, speciesId),
            exception => exception is SpeciesDetailsUnavailableException,
            cancellationToken).ConfigureAwait(false);
        memoryCache[(speciesId, form)] = record;
        return record;
    }

    private static SpeciesRecord Parse(string json, int speciesId)
    {
        var record = Parse(json);
        return record.SpeciesId == speciesId ? record : throw Invalid("The response describes a different species.");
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
