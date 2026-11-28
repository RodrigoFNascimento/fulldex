using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Infrastructure;

/// <summary>
/// Retrieves move power and category from PokéAPI and caches them in memory and on disk.
/// </summary>
/// <remarks>
/// Each move needs the PokéAPI <c>move</c> resource. Only the identifier, power, category, and earlier power values are
/// kept, in one cache file per move, reused without expiry as the PokéAPI fair use policy asks. Delete the cache
/// directory to refresh it.
/// </remarks>
public sealed class PokeApiMoveDataProvider : IMoveDataProvider
{
    private readonly PokeApiResourceCache cache;
    private readonly ConcurrentDictionary<int, MoveRecord> memoryCache = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PokeApiMoveDataProvider"/> class.
    /// </summary>
    /// <param name="httpClient">The client used to call PokéAPI. Configure its timeout before passing it.</param>
    /// <param name="cacheDirectory">The directory that stores cached moves.</param>
    public PokeApiMoveDataProvider(HttpClient httpClient, string cacheDirectory)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        cache = new PokeApiResourceCache(
            httpClient,
            cacheDirectory,
            (message, inner) => inner is null ? new MoveDataUnavailableException(message) : new MoveDataUnavailableException(message, inner));
    }

    /// <inheritdoc />
    public async ValueTask<MoveBattleData> GetMoveAsync(int moveId, GameFamily game, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(moveId);

        if (!memoryCache.TryGetValue(moveId, out var record))
        {
            record = await cache.GetAsync(
                "move",
                moveId,
                Reduce,
                json => Parse(json, moveId),
                exception => exception is MoveDataUnavailableException,
                cancellationToken).ConfigureAwait(false);
            memoryCache[moveId] = record;
        }

        return Select(record, game);
    }

    /// <summary>
    /// Reduces a PokéAPI <c>move</c> response to the cached form, which keeps only the fields FullDex uses.
    /// </summary>
    /// <param name="json">The response body.</param>
    /// <returns>The reduced JSON document.</returns>
    /// <exception cref="MoveDataUnavailableException">Thrown when the response is not a valid JSON object.</exception>
    internal static string Reduce(string json)
    {
        try
        {
            var move = JsonNode.Parse(json)?.AsObject() ?? throw Invalid("The response is empty.");
            var pastPowers = new JsonArray();
            foreach (var past in move["past_values"]?.AsArray() ?? [])
            {
                pastPowers.Add(new JsonObject
                {
                    ["power"] = past?["power"]?.DeepClone(),
                    ["version_group"] = past?["version_group"]?.DeepClone()
                });
            }

            return new JsonObject
            {
                ["id"] = move["id"]?.DeepClone(),
                ["power"] = move["power"]?.DeepClone(),
                ["damage_class"] = move["damage_class"]?.DeepClone(),
                ["past_values"] = pastPowers
            }.ToJsonString();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            throw new MoveDataUnavailableException("The PokéAPI response is not a valid JSON object.", exception);
        }
    }

    /// <summary>
    /// Parses and validates a reduced move document.
    /// </summary>
    /// <param name="json">The reduced document created by <see cref="Reduce"/>.</param>
    /// <param name="moveId">The expected move identifier.</param>
    /// <returns>The move's current values and earlier powers.</returns>
    /// <exception cref="MoveDataUnavailableException">Thrown when the document is invalid or describes another move.</exception>
    internal static MoveRecord Parse(string json, int moveId)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.GetProperty("id").GetInt32() != moveId)
            {
                throw Invalid("The response describes a different move.");
            }

            var damageClass = root.GetProperty("damage_class").GetProperty("name").GetString() switch
            {
                "physical" => MoveCategory.Physical,
                "special" => MoveCategory.Special,
                "status" => MoveCategory.Status,
                var name => throw Invalid($"The response has an unknown damage class '{name}'.")
            };
            var pastPowers = root.GetProperty("past_values").EnumerateArray()
                .Where(past => past.GetProperty("power").ValueKind == JsonValueKind.Number)
                .Select(past => new PastPower(
                    GetVersionGroupId(past.GetProperty("version_group")),
                    past.GetProperty("power").GetInt32()))
                .OrderBy(past => past.VersionGroupId)
                .ToArray();
            return new MoveRecord(GetPower(root.GetProperty("power")), damageClass, pastPowers);
        }
        catch (JsonException exception)
        {
            throw new MoveDataUnavailableException("The PokéAPI response is not valid JSON.", exception);
        }
        catch (Exception exception) when (exception is InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw new MoveDataUnavailableException("The PokéAPI response has an unexpected shape.", exception);
        }
    }

    /// <summary>
    /// Selects the power a move has in the save's game.
    /// </summary>
    /// <param name="record">The move's current values and earlier powers.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <returns>The move's power and category in that game.</returns>
    /// <remarks>
    /// PokéAPI lists each earlier power with the version group that changed it, so the power a game used is the first
    /// change after that game's version group. When the games of a family used different powers, the
    /// power is left out.
    /// </remarks>
    internal static MoveBattleData Select(MoveRecord record, GameFamily game)
    {
        var powers = GetVersionGroupIds(game)
            .Select(versionGroup => record.PastPowers.FirstOrDefault(past => past.VersionGroupId > versionGroup)?.Power ?? record.Power)
            .Distinct()
            .ToArray();
        return new MoveBattleData(powers.Length == 1 ? powers[0] : null, record.DamageClass);
    }

    // PokéAPI version group identifiers, which follow release order for the supported games.
    private static int[] GetVersionGroupIds(GameFamily game) => game switch
    {
        GameFamily.RedBlue => [1],
        GameFamily.Yellow => [2],
        GameFamily.GoldSilver => [3],
        GameFamily.Crystal => [4],
        GameFamily.FireRedLeafGreen => [7],
        GameFamily.RubySapphireEmerald => [5, 6],
        GameFamily.DiamondPearl => [8],
        GameFamily.Platinum => [9],
        GameFamily.HeartGoldSoulSilver => [10],
        GameFamily.BlackWhite => [11],
        GameFamily.Black2White2 => [14],
        GameFamily.XY => [15],
        GameFamily.OmegaRubyAlphaSapphire => [16],
        GameFamily.SunMoon => [17],
        GameFamily.UltraSunUltraMoon => [18],
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The game family is not supported.")
    };

    private static int? GetPower(JsonElement power) =>
        power.ValueKind == JsonValueKind.Number ? power.GetInt32() : null;

    private static int GetVersionGroupId(JsonElement versionGroup)
    {
        var url = versionGroup.GetProperty("url").GetString() ?? throw Invalid("The response has a version group without a URL.");
        var segment = url.TrimEnd('/').Split('/')[^1];
        return int.TryParse(segment, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id)
            ? id
            : throw Invalid($"The response has an invalid version group URL '{url}'.");
    }

    private static MoveDataUnavailableException Invalid(string message) => new(message);

    /// <summary>
    /// Holds the move values PokéAPI provides.
    /// </summary>
    /// <param name="Power">The current power, or <see langword="null"/> for a move without fixed power.</param>
    /// <param name="DamageClass">The move's category.</param>
    /// <param name="PastPowers">The earlier powers, in version group order.</param>
    internal sealed record MoveRecord(int? Power, MoveCategory DamageClass, IReadOnlyList<PastPower> PastPowers);

    /// <summary>
    /// Holds a power that a move had before a version group changed it.
    /// </summary>
    /// <param name="VersionGroupId">The PokéAPI identifier of the version group that changed the power.</param>
    /// <param name="Power">The power before that version group.</param>
    internal sealed record PastPower(int VersionGroupId, int Power);
}
