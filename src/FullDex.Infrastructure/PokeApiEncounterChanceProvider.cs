using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Infrastructure;

/// <summary>
/// Retrieves encounter chances and conditions from PokéAPI and caches them in memory and on disk.
/// </summary>
/// <remarks>
/// Each species needs the PokéAPI <c>pokemon/{id}/encounters</c> resource, and each of its areas needs the
/// <c>location-area</c> and <c>location</c> resources, whose game indices match the location numbers of PKHeX.Core. Only
/// the fields FullDex uses are kept, in one cache file per resource, reused without expiry as the PokéAPI fair use
/// policy asks. Delete the cache directory to refresh it.
/// </remarks>
public sealed class PokeApiEncounterChanceProvider : IEncounterChanceProvider
{
    // A few requests at a time keep the first visit quick without flooding PokéAPI.
    private const int RequestLimit = 4;

    // The earlier encounters-<number> files kept only the Game Boy Advance and Nintendo DS games, and the
    // encounters-v2-<number> files didn't keep the Game Boy games, so the files that keep every supported game have a
    // name of their own.
    private const string EncountersCacheName = "encounters-v3";

    private static readonly string[] SupportedVersions =
    [
        "red", "blue", "yellow", "gold", "silver", "crystal", "ruby", "sapphire", "emerald", "firered", "leafgreen", "diamond", "pearl", "platinum", "heartgold", "soulsilver",
        "black", "white", "black-2", "white-2", "x", "y", "omega-ruby", "alpha-sapphire", "sun", "moon", "ultra-sun",
        "ultra-moon"
    ];

    private static readonly HashSet<string> DefaultStates = new(StringComparer.Ordinal)
    {
        "swarm-no", "radar-off", "slot2-none", "radio-off", "bug-catching-contest-no", "johto-safari-blocks-inactive"
    };

    // Conditions that pick one of several separate tables, such as the tree group, the story progress, or the weekday.
    private static readonly string[] PartitionPrefixes = ["headbutt-tree-", "honey-tree-group-", "story-progress-", "weekday-"];

    private static readonly EncounterCondition[] Times = [EncounterCondition.Morning, EncounterCondition.Day, EncounterCondition.Night];

    private static readonly HashSet<string> GenerationSevenVersions = new(StringComparer.Ordinal) { "sun", "moon", "ultra-sun", "ultra-moon" };

    private readonly PokeApiResourceCache cache;
    private readonly ConcurrentDictionary<(int SpeciesId, RegionalForm? Form), IReadOnlyList<EncounterRecord>> encounterCache = new();
    private readonly ConcurrentDictionary<int, int> areaLocationCache = new();
    private readonly ConcurrentDictionary<int, IReadOnlyDictionary<string, IReadOnlyList<int>>> locationIndexCache = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PokeApiEncounterChanceProvider"/> class.
    /// </summary>
    /// <param name="httpClient">The client used to call PokéAPI. Configure its timeout before passing it.</param>
    /// <param name="cacheDirectory">The directory that stores cached encounters and locations.</param>
    public PokeApiEncounterChanceProvider(HttpClient httpClient, string cacheDirectory)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        cache = new PokeApiResourceCache(
            httpClient,
            cacheDirectory,
            (message, inner) => inner is null
                ? new EncounterChanceUnavailableException(message)
                : new EncounterChanceUnavailableException(message, inner));
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>> GetChancesAsync(
        int speciesId,
        GameFamily game,
        SaveGame? saveGame,
        RegionalForm? form = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(speciesId);

        var versions = GetVersionNames(game, saveGame);
        var generation = GetGenerationName(game);
        var records = (await GetEncountersAsync(speciesId, form, cancellationToken).ConfigureAwait(false))
            .Where(record => versions.Contains(record.Version))
            .ToArray();

        var areaIds = records.Select(record => record.AreaId).Distinct().ToArray();
        var gameIndices = new ConcurrentDictionary<int, IReadOnlyList<int>>();
        using var throttle = new SemaphoreSlim(RequestLimit);
        await Task.WhenAll(areaIds.Select(async areaId =>
        {
            await throttle.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var locationId = await GetAreaLocationAsync(areaId, cancellationToken).ConfigureAwait(false);
                var indices = await GetLocationIndicesAsync(locationId, cancellationToken).ConfigureAwait(false);
                gameIndices[areaId] = indices.TryGetValue(generation, out var index) ? index : [];
            }
            finally
            {
                throttle.Release();
            }
        })).ConfigureAwait(false);

        // A location can have several game indices in one generation, such as Chargestone Cave in Black and White.
        return Combine(records
            .SelectMany(record => gameIndices[record.AreaId], (record, locationId) => new EncounterDetail(
                locationId,
                record.AreaId,
                record.Version,
                record.Method,
                record.Chance,
                record.Conditions)));
    }

    /// <summary>
    /// Combines encounter details into the chances of each area and encounter method.
    /// </summary>
    /// <param name="details">The encounter details of the save's games, with the PKHeX.Core location number of each area.</param>
    /// <returns>The chances of each area and encounter method.</returns>
    /// <remarks>
    /// Each game, PokéAPI area, and separate table (a tree group, the story progress, or the weekday) adds up its slots
    /// on its own. The chance at a time of day is the slots without a time plus the slots of that time, and times with
    /// the same chance share one entry. Slots that need a swarm, the Poké Radar, a GBA cartridge, the radio, a season,
    /// a Generation V spot, or X and Y flowers or rough terrain are separate chances. Generation VII walking, surfing,
    /// fishing, and bubbling spots are separate chances of one wild encounter, because the PKHeX.Core tables don't
    /// tell them apart. The chances of the games, areas, and tables are then merged into
    /// ranges, leaving out the ones without the encounter. Details with conditions FullDex doesn't know are left out.
    /// </remarks>
    internal static IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>> Combine(
        IEnumerable<EncounterDetail> details)
    {
        var result = new Dictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>();
        var classified = details
            .Select(detail => (Detail: detail, Slot: Classify(detail)))
            .Where(item => item.Slot is not null)
            .Select(item => (item.Detail, Slot: item.Slot!.Value));
        foreach (var row in classified.GroupBy(item => (item.Detail.LocationId, item.Slot.Method)))
        {
            var sources = row
                .GroupBy(item => (item.Detail.Version, item.Detail.AreaId, item.Slot.Partition))
                .Select(source => source.Select(item => item.Slot).ToArray())
                .ToArray();
            var timed = sources.Any(source => source.Any(slot => slot.Special is null && slot.Time is not null));
            var baseValues = new List<(EncounterCondition? Time, int Chance)>();
            var specialValues = new List<(EncounterCondition Special, EncounterCondition? Time, int Chance)>();
            foreach (var source in sources)
            {
                var untimed = source.Where(slot => slot.Special is null && slot.Time is null).Sum(slot => slot.Chance);
                if (timed)
                {
                    baseValues.AddRange(Times.Select(time => ((EncounterCondition?)time,
                        untimed + source.Where(slot => slot.Special is null && slot.Time == time).Sum(slot => slot.Chance))));
                }
                else
                {
                    baseValues.Add((null, untimed));
                }

                specialValues.AddRange(source
                    .Where(slot => slot.Special is not null)
                    .GroupBy(slot => (Special: slot.Special!.Value, slot.Time))
                    .Select(group => (group.Key.Special, group.Key.Time, group.Sum(slot => slot.Chance))));
            }

            // A game, area, or tree group without the encounter doesn't lower the range of the others.
            var chances = new List<EncounterChance>();
            var ranges = baseValues
                .Where(value => value.Chance > 0)
                .GroupBy(value => value.Time)
                .Select(group => (Time: group.Key, Min: group.Min(value => value.Chance), Max: group.Max(value => value.Chance)))
                .ToArray();
            if (ranges.Length == Times.Length && ranges.Select(range => (range.Min, range.Max)).Distinct().Count() == 1)
            {
                chances.Add(new EncounterChance(ranges[0].Min, ranges[0].Max, []));
            }
            else
            {
                chances.AddRange(ranges
                    .GroupBy(range => (range.Min, range.Max))
                    .Select(group => new EncounterChance(
                        group.Key.Min,
                        group.Key.Max,
                        group.Where(range => range.Time is not null).Select(range => range.Time!.Value).Order().ToArray()))
                    .OrderBy(chance => chance.Conditions.Count == 0 ? -1 : (int)chance.Conditions[0]));
            }

            chances.AddRange(specialValues
                .Where(value => value.Chance > 0)
                .GroupBy(value => (value.Special, value.Time))
                .OrderBy(group => group.Key.Special)
                .ThenBy(group => group.Key.Time)
                .Select(group => new EncounterChance(
                    group.Min(value => value.Chance),
                    group.Max(value => value.Chance),
                    group.Key.Time is { } time ? [time, group.Key.Special] : [group.Key.Special])));

            if (chances.Count > 0)
            {
                result[row.Key] = chances;
            }
        }

        return result;
    }

    /// <summary>
    /// Reduces a PokéAPI <c>pokemon/{id}/encounters</c> response to the cached form, which keeps only the encounters of the
    /// to VII encounters and the fields FullDex uses.
    /// </summary>
    /// <param name="json">The response body.</param>
    /// <returns>The reduced JSON document.</returns>
    /// <exception cref="EncounterChanceUnavailableException">Thrown when the response is not a valid JSON array.</exception>
    internal static string ReduceEncounters(string json)
    {
        try
        {
            var reduced = new JsonArray();
            foreach (var area in JsonNode.Parse(json)?.AsArray() ?? throw Invalid("The response is empty."))
            {
                var areaUrl = area?["location_area"]?["url"]?.GetValue<string>();
                foreach (var versionDetail in area?["version_details"]?.AsArray() ?? [])
                {
                    var version = versionDetail?["version"]?["name"]?.GetValue<string>();
                    if (version is null || !SupportedVersions.Contains(version, StringComparer.Ordinal))
                    {
                        continue;
                    }

                    foreach (var detail in versionDetail?["encounter_details"]?.AsArray() ?? [])
                    {
                        var conditions = new JsonArray();
                        foreach (var condition in detail?["condition_values"]?.AsArray() ?? [])
                        {
                            conditions.Add(condition?["name"]?.DeepClone());
                        }

                        reduced.Add(new JsonObject
                        {
                            ["area"] = areaUrl is null ? null : GetIdFromUrl(areaUrl),
                            ["version"] = version,
                            ["method"] = detail?["method"]?["name"]?.DeepClone(),
                            ["chance"] = detail?["chance"]?.DeepClone(),
                            ["conditions"] = conditions
                        });
                    }
                }
            }

            return reduced.ToJsonString();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            throw new EncounterChanceUnavailableException("The PokéAPI response is not a valid encounter list.", exception);
        }
    }

    /// <summary>
    /// Parses and validates a reduced encounter document.
    /// </summary>
    /// <param name="json">The reduced document created by <see cref="ReduceEncounters"/>.</param>
    /// <returns>The encounters.</returns>
    /// <exception cref="EncounterChanceUnavailableException">Thrown when the document is invalid.</exception>
    internal static IReadOnlyList<EncounterRecord> ParseEncounters(string json) => ParseDocument(json, root =>
        root.EnumerateArray()
            .Select(item =>
            {
                var chance = item.GetProperty("chance").GetInt32();
                var areaId = item.GetProperty("area").GetInt32();
                if (chance is < 0 or > 100 || areaId <= 0)
                {
                    throw Invalid("The response has an invalid encounter.");
                }

                return new EncounterRecord(
                    areaId,
                    item.GetProperty("version").GetString() ?? throw Invalid("The response has an encounter without a version."),
                    item.GetProperty("method").GetString() ?? throw Invalid("The response has an encounter without a method."),
                    chance,
                    item.GetProperty("conditions").EnumerateArray()
                        .Select(condition => condition.GetString() ?? throw Invalid("The response has an unnamed condition."))
                        .ToArray());
            })
            .ToArray());

    /// <summary>
    /// Reduces a PokéAPI <c>location-area</c> response to the cached form, which keeps only the area and location identifiers.
    /// </summary>
    /// <param name="json">The response body.</param>
    /// <returns>The reduced JSON document.</returns>
    /// <exception cref="EncounterChanceUnavailableException">Thrown when the response is not a valid JSON object.</exception>
    internal static string ReduceLocationArea(string json)
    {
        try
        {
            var area = JsonNode.Parse(json)?.AsObject() ?? throw Invalid("The response is empty.");
            var locationUrl = area["location"]?["url"]?.GetValue<string>() ?? throw Invalid("The response has no location.");
            return new JsonObject
            {
                ["id"] = area["id"]?.DeepClone(),
                ["location"] = GetIdFromUrl(locationUrl)
            }.ToJsonString();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            throw new EncounterChanceUnavailableException("The PokéAPI response is not a valid location area.", exception);
        }
    }

    /// <summary>
    /// Parses and validates a reduced location area document.
    /// </summary>
    /// <param name="json">The reduced document created by <see cref="ReduceLocationArea"/>.</param>
    /// <param name="areaId">The expected area identifier.</param>
    /// <returns>The PokéAPI identifier of the area's location.</returns>
    /// <exception cref="EncounterChanceUnavailableException">Thrown when the document is invalid or describes another area.</exception>
    internal static int ParseLocationArea(string json, int areaId) => ParseDocument(json, root =>
        root.GetProperty("id").GetInt32() == areaId
            ? root.GetProperty("location").GetInt32()
            : throw Invalid("The response describes a different location area."));

    /// <summary>
    /// Reduces a PokéAPI <c>location</c> response to the cached form, which keeps only the identifier and game indices.
    /// </summary>
    /// <param name="json">The response body.</param>
    /// <returns>The reduced JSON document.</returns>
    /// <exception cref="EncounterChanceUnavailableException">Thrown when the response is not a valid JSON object.</exception>
    internal static string ReduceLocation(string json)
    {
        try
        {
            var location = JsonNode.Parse(json)?.AsObject() ?? throw Invalid("The response is empty.");
            var indices = new JsonArray();
            foreach (var index in location["game_indices"]?.AsArray() ?? [])
            {
                indices.Add(new JsonObject
                {
                    ["generation"] = index?["generation"]?["name"]?.DeepClone(),
                    ["game_index"] = index?["game_index"]?.DeepClone()
                });
            }

            return new JsonObject
            {
                ["id"] = location["id"]?.DeepClone(),
                ["game_indices"] = indices
            }.ToJsonString();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            throw new EncounterChanceUnavailableException("The PokéAPI response is not a valid location.", exception);
        }
    }

    /// <summary>
    /// Parses and validates a reduced location document.
    /// </summary>
    /// <param name="json">The reduced document created by <see cref="ReduceLocation"/>.</param>
    /// <param name="locationId">The expected location identifier.</param>
    /// <returns>The location's game indices in each generation, keyed by PokéAPI generation name.</returns>
    /// <exception cref="EncounterChanceUnavailableException">Thrown when the document is invalid or describes another location.</exception>
    internal static IReadOnlyDictionary<string, IReadOnlyList<int>> ParseLocation(string json, int locationId) => ParseDocument(json, root =>
        root.GetProperty("id").GetInt32() == locationId
            ? root.GetProperty("game_indices").EnumerateArray()
                .Select(index => (
                    Generation: index.GetProperty("generation").GetString() ?? throw Invalid("The response has an unnamed generation."),
                    Index: index.GetProperty("game_index").GetInt32()))
                .GroupBy(index => index.Generation, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => (IReadOnlyList<int>)group.Select(index => index.Index).ToArray(),
                    StringComparer.Ordinal)
            : throw Invalid("The response describes a different location."));

    private async Task<IReadOnlyList<EncounterRecord>> GetEncountersAsync(int speciesId, RegionalForm? form, CancellationToken cancellationToken)
    {
        if (!encounterCache.TryGetValue((speciesId, form), out var records))
        {
            var resource = PokeApiPokemonNames.GetResourceName(speciesId, form);
            records = await cache.GetAsync(
                $"{EncountersCacheName}-{speciesId}{PokeApiPokemonNames.GetCacheSuffix(form)}",
                async token => ReduceEncounters(await cache.DownloadAsync($"pokemon/{resource}/encounters", token).ConfigureAwait(false)),
                ParseEncounters,
                IsInvalid,
                cancellationToken).ConfigureAwait(false);
            encounterCache[(speciesId, form)] = records;
        }

        return records;
    }

    private async Task<int> GetAreaLocationAsync(int areaId, CancellationToken cancellationToken)
    {
        if (!areaLocationCache.TryGetValue(areaId, out var locationId))
        {
            locationId = await cache.GetAsync(
                "location-area",
                areaId,
                ReduceLocationArea,
                json => ParseLocationArea(json, areaId),
                IsInvalid,
                cancellationToken).ConfigureAwait(false);
            areaLocationCache[areaId] = locationId;
        }

        return locationId;
    }

    private async Task<IReadOnlyDictionary<string, IReadOnlyList<int>>> GetLocationIndicesAsync(int locationId, CancellationToken cancellationToken)
    {
        if (!locationIndexCache.TryGetValue(locationId, out var indices))
        {
            indices = await cache.GetAsync(
                "location",
                locationId,
                ReduceLocation,
                json => ParseLocation(json, locationId),
                IsInvalid,
                cancellationToken).ConfigureAwait(false);
            locationIndexCache[locationId] = indices;
        }

        return indices;
    }

    private static Slot? Classify(EncounterDetail detail)
    {
        EncounterMethod? method;
        EncounterCondition? special = null;
        if (GenerationSevenVersions.Contains(detail.Version))
        {
            (method, special) = ClassifyGenerationSeven(detail.Method);
            if (method is null)
            {
                return null;
            }
        }
        else
        {
            switch (detail.Method)
            {
                case "walk":
                    method = EncounterMethod.Walking;
                    break;
                case "surf":
                    method = EncounterMethod.Surfing;
                    break;
                case "old-rod":
                    method = EncounterMethod.OldRod;
                    break;
                case "good-rod":
                    method = EncounterMethod.GoodRod;
                    break;
                case "super-rod":
                    method = EncounterMethod.SuperRod;
                    break;
                case "rock-smash":
                    method = EncounterMethod.RockSmash;
                    break;
                case "headbutt":
                    method = EncounterMethod.Headbutt;
                    break;
                case "honey-tree":
                    method = EncounterMethod.HoneyTree;
                    break;
                case "dark-grass":
                    (method, special) = (EncounterMethod.Walking, EncounterCondition.DarkGrass);
                    break;
                case "grass-spots":
                    (method, special) = (EncounterMethod.Walking, EncounterCondition.ShakingGrass);
                    break;
                case "cave-spots":
                    (method, special) = (EncounterMethod.Walking, EncounterCondition.DustCloud);
                    break;
                case "bridge-spots":
                    (method, special) = (EncounterMethod.Walking, EncounterCondition.BridgeShadow);
                    break;
                case "surf-spots":
                    (method, special) = (EncounterMethod.Surfing, EncounterCondition.RipplingWater);
                    break;
                case "super-rod-spots":
                    (method, special) = (EncounterMethod.SuperRod, EncounterCondition.RipplingWater);
                    break;
                case "yellow-flowers":
                    (method, special) = (EncounterMethod.Walking, EncounterCondition.YellowFlowers);
                    break;
                case "purple-flowers":
                    (method, special) = (EncounterMethod.Walking, EncounterCondition.PurpleFlowers);
                    break;
                case "red-flowers":
                    (method, special) = (EncounterMethod.Walking, EncounterCondition.RedFlowers);
                    break;
                case "rough-terrain":
                    (method, special) = (EncounterMethod.Walking, EncounterCondition.RoughTerrain);
                    break;
                case "horde":
                    method = EncounterMethod.Horde;
                    break;
                case "trash-can-ambush" or "rustling-bush-ambush" or "ceiling-ambush" or "ground-ambush" or "sky-ambush":
                    method = EncounterMethod.Ambush;
                    break;
                default:
                    return null;
            }
        }

        EncounterCondition? time = null;
        var partition = string.Empty;
        foreach (var condition in detail.Conditions)
        {
            if (DefaultStates.Contains(condition))
            {
                continue;
            }

            if (PartitionPrefixes.Any(prefix => condition.StartsWith(prefix, StringComparison.Ordinal)))
            {
                partition += $"{condition} ";
                continue;
            }

            if (condition == "bug-catching-contest-yes" && method == EncounterMethod.Walking)
            {
                method = EncounterMethod.BugContest;
                continue;
            }

            EncounterCondition? parsed = condition switch
            {
                "time-morning" => EncounterCondition.Morning,
                "time-day" => EncounterCondition.Day,
                "time-night" => EncounterCondition.Night,
                _ => null
            };
            if (parsed is not null)
            {
                if (time is not null)
                {
                    return null;
                }

                time = parsed;
                continue;
            }

            parsed = condition switch
            {
                "season-spring" => EncounterCondition.Spring,
                "season-summer" => EncounterCondition.Summer,
                "season-autumn" => EncounterCondition.Autumn,
                "season-winter" => EncounterCondition.Winter,
                "swarm-yes" => EncounterCondition.Swarm,
                "radar-on" => EncounterCondition.PokeRadar,
                "slot2-ruby" => EncounterCondition.RubyInserted,
                "slot2-sapphire" => EncounterCondition.SapphireInserted,
                "slot2-emerald" => EncounterCondition.EmeraldInserted,
                "slot2-firered" => EncounterCondition.FireRedInserted,
                "slot2-leafgreen" => EncounterCondition.LeafGreenInserted,
                "radio-hoenn" => EncounterCondition.HoennSound,
                "radio-sinnoh" => EncounterCondition.SinnohSound,
                _ => null
            };
            if (parsed is null || special is not null)
            {
                return null;
            }

            special = parsed;
        }

        return new Slot(method.Value, time, special, partition, detail.Chance);
    }

    private static (EncounterMethod? Method, EncounterCondition? Special) ClassifyGenerationSeven(string method) => method switch
    {
        "walk" => (EncounterMethod.Wild, EncounterCondition.Walking),
        "surf" => (EncounterMethod.Wild, EncounterCondition.Surfing),
        "old-rod" or "good-rod" or "super-rod" => (EncounterMethod.Wild, EncounterCondition.Fishing),
        "bubbling-spots" => (EncounterMethod.Wild, EncounterCondition.BubblingSpot),
        "sos" => (EncounterMethod.Sos, null),
        "sos-from-bubbling-spot" => (EncounterMethod.Sos, EncounterCondition.BubblingSpot),
        "island-scan" => (EncounterMethod.IslandScan, null),
        _ => (null, null)
    };

    private static string[] GetVersionNames(GameFamily game, SaveGame? saveGame)
    {
        if (saveGame is { } single)
        {
            var name = single switch
            {
                SaveGame.Emerald => "emerald",
                SaveGame.Black => "black",
                SaveGame.White => "white",
                SaveGame.Black2 => "black-2",
                SaveGame.White2 => "white-2",
                SaveGame.X => "x",
                SaveGame.Y => "y",
                SaveGame.OmegaRuby => "omega-ruby",
                SaveGame.AlphaSapphire => "alpha-sapphire",
                SaveGame.Sun => "sun",
                SaveGame.Moon => "moon",
                SaveGame.UltraSun => "ultra-sun",
                SaveGame.UltraMoon => "ultra-moon",
                SaveGame.Red => "red",
                SaveGame.Blue => "blue",
                SaveGame.Gold => "gold",
                SaveGame.Silver => "silver",
                SaveGame.Ruby => "ruby",
                SaveGame.Sapphire => "sapphire",
                SaveGame.FireRed => "firered",
                SaveGame.LeafGreen => "leafgreen",
                SaveGame.Diamond => "diamond",
                SaveGame.Pearl => "pearl",
                SaveGame.HeartGold => "heartgold",
                SaveGame.SoulSilver => "soulsilver",
                _ => throw new ArgumentOutOfRangeException(nameof(saveGame), saveGame, "The game is not supported.")
            };
            if (GetVersionNames(game).Contains(name, StringComparer.Ordinal))
            {
                return [name];
            }
        }

        return GetVersionNames(game);
    }

    private static string[] GetVersionNames(GameFamily game) => game switch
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
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "The game family is not supported.")
    };

    private static string GetGenerationName(GameFamily game) => game switch
    {
        // PKHeX.Core numbers the Red, Blue, and Yellow areas like FireRed and LeafGreen, so their Generation III game
        // indices match.
        GameFamily.RedBlue or GameFamily.Yellow or GameFamily.FireRedLeafGreen or GameFamily.RubySapphireEmerald => "generation-iii",
        GameFamily.GoldSilver or GameFamily.Crystal => "generation-ii",
        GameFamily.DiamondPearl or GameFamily.Platinum or GameFamily.HeartGoldSoulSilver => "generation-iv",
        GameFamily.BlackWhite or GameFamily.Black2White2 => "generation-v",
        GameFamily.XY or GameFamily.OmegaRubyAlphaSapphire => "generation-vi",
        _ => "generation-vii"
    };

    private static int GetIdFromUrl(string url)
    {
        var segment = url.TrimEnd('/').Split('/')[^1];
        return int.TryParse(segment, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : throw new FormatException($"The URL '{url}' doesn't end with an identifier.");
    }

    private static T ParseDocument<T>(string json, Func<JsonElement, T> parse)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return parse(document.RootElement);
        }
        catch (JsonException exception)
        {
            throw new EncounterChanceUnavailableException("The PokéAPI response is not valid JSON.", exception);
        }
        catch (Exception exception) when (exception is InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw new EncounterChanceUnavailableException("The PokéAPI response has an unexpected shape.", exception);
        }
    }

    private static bool IsInvalid(Exception exception) => exception is EncounterChanceUnavailableException;

    private static EncounterChanceUnavailableException Invalid(string message) => new(message);

    /// <summary>
    /// Holds one encounter slot as PokéAPI lists it.
    /// </summary>
    /// <param name="AreaId">The PokéAPI identifier of the location area.</param>
    /// <param name="Version">The PokéAPI version name, for example <c>heartgold</c>.</param>
    /// <param name="Method">The PokéAPI encounter method name, for example <c>walk</c>.</param>
    /// <param name="Chance">The slot's chance, in percent.</param>
    /// <param name="Conditions">The PokéAPI condition value names, for example <c>time-night</c>.</param>
    internal sealed record EncounterRecord(int AreaId, string Version, string Method, int Chance, IReadOnlyList<string> Conditions);

    /// <summary>
    /// Holds one encounter slot with the PKHeX.Core location number of its area.
    /// </summary>
    /// <param name="LocationId">The game's location number of the area, as PKHeX.Core numbers it.</param>
    /// <param name="AreaId">The PokéAPI identifier of the location area.</param>
    /// <param name="Version">The PokéAPI version name.</param>
    /// <param name="Method">The PokéAPI encounter method name.</param>
    /// <param name="Chance">The slot's chance, in percent.</param>
    /// <param name="Conditions">The PokéAPI condition value names.</param>
    internal sealed record EncounterDetail(int LocationId, int AreaId, string Version, string Method, int Chance, IReadOnlyList<string> Conditions);

    private readonly record struct Slot(EncounterMethod Method, EncounterCondition? Time, EncounterCondition? Special, string Partition, int Chance);
}
