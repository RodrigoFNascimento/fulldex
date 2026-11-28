using System.Net;
using System.Text;
using FullDex.Application;
using FullDex.Domain;
using Xunit;
using Detail = FullDex.Infrastructure.PokeApiEncounterChanceProvider.EncounterDetail;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Verifies retrieval, location matching, combining, and caching of PokéAPI encounter chances.
/// </summary>
public sealed class PokeApiEncounterChanceProviderTests : IDisposable
{
    private const string EncountersJson = """
        [
          {
            "location_area": { "name": "test-route-area", "url": "https://pokeapi.co/api/v2/location-area/7/" },
            "version_details": [
              {
                "version": { "name": "heartgold", "url": "https://pokeapi.co/api/v2/version/15/" },
                "max_chance": 30,
                "encounter_details": [
                  { "chance": 20, "method": { "name": "walk" }, "condition_values": [ { "name": "time-night" } ], "min_level": 2, "max_level": 2 },
                  { "chance": 10, "method": { "name": "walk" }, "condition_values": [ { "name": "time-night" }, { "name": "radio-off" } ], "min_level": 3, "max_level": 3 }
                ]
              },
              {
                "version": { "name": "soulsilver", "url": "https://pokeapi.co/api/v2/version/16/" },
                "max_chance": 20,
                "encounter_details": [
                  { "chance": 20, "method": { "name": "walk" }, "condition_values": [ { "name": "time-night" } ], "min_level": 2, "max_level": 2 }
                ]
              },
              {
                "version": { "name": "sword", "url": "https://pokeapi.co/api/v2/version/33/" },
                "max_chance": 50,
                "encounter_details": [
                  { "chance": 50, "method": { "name": "walk" }, "condition_values": [], "min_level": 9, "max_level": 9 }
                ]
              }
            ]
          }
        ]
        """;

    private const string LocationAreaJson = """
        { "id": 7, "name": "test-route-area", "location": { "name": "test-route", "url": "https://pokeapi.co/api/v2/location/3/" }, "pokemon_encounters": [] }
        """;

    private const string LocationJson = """
        {
          "id": 3,
          "name": "test-route",
          "game_indices": [
            { "game_index": 2, "generation": { "name": "generation-ii" } },
            { "game_index": 177, "generation": { "name": "generation-iv" } }
          ],
          "areas": []
        }
        """;

    private readonly string cacheDirectory = Path.Combine(Path.GetTempPath(), "FullDexTests", Guid.NewGuid().ToString("N"));

    /// <summary>Removes the temporary cache directory.</summary>
    public void Dispose()
    {
        if (Directory.Exists(cacheDirectory))
        {
            Directory.Delete(cacheDirectory, recursive: true);
        }
    }

    /// <summary>Verifies that chances are keyed by the location's game index in the save's generation.</summary>
    [Fact]
    public async Task Returns_chances_by_game_index()
    {
        // Arrange
        var handler = new RoutingHandler(EncountersJson, LocationAreaJson, LocationJson);
        var provider = new PokeApiEncounterChanceProvider(new HttpClient(handler), cacheDirectory);

        // Act
        var chances = await provider.GetChancesAsync(163, GameFamily.HeartGoldSoulSilver, null, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new EncounterChance(20, 30, [EncounterCondition.Night])], chances[(177, EncounterMethod.Walking)]);
        Assert.Single(chances);
        Assert.Equal(
            [
                "https://pokeapi.co/api/v2/pokemon/163/encounters",
                "https://pokeapi.co/api/v2/location-area/7/",
                "https://pokeapi.co/api/v2/location/3/"
            ],
            handler.RequestedUris.Select(uri => uri.ToString()));
    }

    /// <summary>Verifies that a location without a game index in the save's generation has no chances.</summary>
    [Fact]
    public async Task Location_without_game_index_has_no_chances()
    {
        // Arrange
        var handler = new RoutingHandler(EncountersJson.Replace("heartgold", "platinum", StringComparison.Ordinal), LocationAreaJson, LocationJson);
        var provider = new PokeApiEncounterChanceProvider(new HttpClient(handler), cacheDirectory);
        var json = PokeApiEncounterChanceProvider.ReduceLocation(LocationJson.Replace("generation-iv", "generation-iii", StringComparison.Ordinal));
        await File.WriteAllTextAsync(Path.Combine(Directory.CreateDirectory(cacheDirectory).FullName, "location-3.json"), json, TestContext.Current.CancellationToken);

        // Act
        var chances = await provider.GetChancesAsync(163, GameFamily.Platinum, null, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(chances);
    }

    /// <summary>Verifies that a location with several game indices in one generation has chances under each of them.</summary>
    [Fact]
    public void Location_lists_every_game_index_of_a_generation()
    {
        // Arrange
        var json = PokeApiEncounterChanceProvider.ReduceLocation("""
            { "id": 9, "game_indices": [ { "game_index": 37, "generation": { "name": "generation-v" } }, { "game_index": 85, "generation": { "name": "generation-v" } } ] }
            """);

        // Act
        var indices = PokeApiEncounterChanceProvider.ParseLocation(json, 9);

        // Assert
        Assert.Equal([37, 85], indices["generation-v"]);
    }

    /// <summary>Verifies that a save that records its game only gets that game's chances.</summary>
    [Fact]
    public async Task Single_game_save_uses_only_its_game()
    {
        // Arrange
        var json = EncountersJson
            .Replace("heartgold", "black", StringComparison.Ordinal)
            .Replace("soulsilver", "white", StringComparison.Ordinal)
            .Replace("time-night", "radar-off", StringComparison.Ordinal);
        var location = LocationJson.Replace("generation-iv", "generation-v", StringComparison.Ordinal);
        var provider = new PokeApiEncounterChanceProvider(new HttpClient(new RoutingHandler(json, LocationAreaJson, location)), cacheDirectory);

        // Act
        var chances = await provider.GetChancesAsync(163, GameFamily.BlackWhite, SaveGame.White, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new EncounterChance(20, 20, [])], chances[(177, EncounterMethod.Walking)]);
    }

    /// <summary>Verifies that an X save gets the X chances, matched by the Generation VI game index.</summary>
    [Fact]
    public async Task X_save_uses_generation_six_game_indices()
    {
        // Arrange
        var json = EncountersJson
            .Replace("heartgold", "x", StringComparison.Ordinal)
            .Replace("soulsilver", "y", StringComparison.Ordinal)
            .Replace("time-night", "time-day", StringComparison.Ordinal);
        var location = LocationJson.Replace("generation-iv", "generation-vi", StringComparison.Ordinal);
        var provider = new PokeApiEncounterChanceProvider(new HttpClient(new RoutingHandler(json, LocationAreaJson, location)), cacheDirectory);

        // Act
        var chances = await provider.GetChancesAsync(163, GameFamily.XY, SaveGame.X, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new EncounterChance(30, 30, [EncounterCondition.Day])], chances[(177, EncounterMethod.Walking)]);
    }

    /// <summary>Verifies that an Alpha Sapphire save gets only the Alpha Sapphire chances.</summary>
    [Fact]
    public async Task Alpha_sapphire_save_uses_only_its_game()
    {
        // Arrange
        var json = EncountersJson
            .Replace("heartgold", "omega-ruby", StringComparison.Ordinal)
            .Replace("soulsilver", "alpha-sapphire", StringComparison.Ordinal)
            .Replace("time-night", "radar-off", StringComparison.Ordinal);
        var location = LocationJson.Replace("generation-iv", "generation-vi", StringComparison.Ordinal);
        var provider = new PokeApiEncounterChanceProvider(new HttpClient(new RoutingHandler(json, LocationAreaJson, location)), cacheDirectory);

        // Act
        var chances = await provider.GetChancesAsync(163, GameFamily.OmegaRubyAlphaSapphire, SaveGame.AlphaSapphire, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new EncounterChance(20, 20, [])], chances[(177, EncounterMethod.Walking)]);
    }

    /// <summary>Verifies that a regional form reads that form's encounters and caches them apart from the regular form.</summary>
    [Fact]
    public async Task Regional_form_reads_its_own_encounters()
    {
        // Arrange
        var handler = new RoutingHandler(EncountersJson, LocationAreaJson, LocationJson);
        var provider = new PokeApiEncounterChanceProvider(new HttpClient(handler), cacheDirectory);

        // Act
        await provider.GetChancesAsync(19, GameFamily.SunMoon, SaveGame.Sun, RegionalForm.Alolan, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains(handler.RequestedUris, uri => uri.AbsolutePath.EndsWith("/pokemon/rattata-alola/encounters", StringComparison.Ordinal));
        Assert.True(File.Exists(Path.Combine(cacheDirectory, "encounters-v3-19-alola.json")));
    }

    /// <summary>Verifies that an Ultra Moon save gets only the Ultra Moon chances, matched by the Generation VII game index.</summary>
    [Fact]
    public async Task Ultra_moon_save_uses_only_its_game()
    {
        // Arrange
        var json = EncountersJson
            .Replace("heartgold", "ultra-sun", StringComparison.Ordinal)
            .Replace("soulsilver", "ultra-moon", StringComparison.Ordinal)
            .Replace("time-night", "time-day", StringComparison.Ordinal);
        var location = LocationJson.Replace("generation-iv", "generation-vii", StringComparison.Ordinal);
        var provider = new PokeApiEncounterChanceProvider(new HttpClient(new RoutingHandler(json, LocationAreaJson, location)), cacheDirectory);

        // Act
        var chances = await provider.GetChancesAsync(163, GameFamily.UltraSunUltraMoon, SaveGame.UltraMoon, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new EncounterChance(20, 20, [EncounterCondition.Day, EncounterCondition.Walking])], chances[(177, EncounterMethod.Wild)]);
    }

    /// <summary>Verifies that cached resources are reused by a new provider without a request, keeping only the fields FullDex uses.</summary>
    [Fact]
    public async Task Reuses_disk_cache_without_request()
    {
        // Arrange
        var first = new PokeApiEncounterChanceProvider(new HttpClient(new RoutingHandler(EncountersJson, LocationAreaJson, LocationJson)), cacheDirectory);
        await first.GetChancesAsync(163, GameFamily.HeartGoldSoulSilver, null, null, TestContext.Current.CancellationToken);
        var handler = new RoutingHandler(EncountersJson, LocationAreaJson, LocationJson);
        var second = new PokeApiEncounterChanceProvider(new HttpClient(handler), cacheDirectory);

        // Act
        var chances = await second.GetChancesAsync(163, GameFamily.HeartGoldSoulSilver, null, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(chances);
        Assert.Empty(handler.RequestedUris);
        Assert.DoesNotContain(
            "min_level",
            await File.ReadAllTextAsync(Path.Combine(cacheDirectory, "encounters-v3-163.json"), TestContext.Current.CancellationToken),
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "\"sword\"",
            await File.ReadAllTextAsync(Path.Combine(cacheDirectory, "encounters-v3-163.json"), TestContext.Current.CancellationToken),
            StringComparison.Ordinal);
    }

    /// <summary>Verifies that a failed request is reported as unavailable chances.</summary>
    [Fact]
    public async Task Failed_request_throws_unavailable()
    {
        // Arrange
        var provider = new PokeApiEncounterChanceProvider(new HttpClient(new RoutingHandler(EncountersJson, LocationAreaJson, LocationJson, HttpStatusCode.ServiceUnavailable)), cacheDirectory);

        // Act
        var exception = await Record.ExceptionAsync(() => provider.GetChancesAsync(163, GameFamily.HeartGoldSoulSilver, null, null, TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.IsType<EncounterChanceUnavailableException>(exception);
    }

    /// <summary>Verifies that an invalid encounter document is reported as unavailable chances.</summary>
    [Fact]
    public void Invalid_encounter_throws_unavailable()
    {
        // Arrange
        const string json = """[ { "area": 7, "version": "heartgold", "method": "walk", "chance": 150, "conditions": [] } ]""";

        // Act
        var exception = Record.Exception(() => PokeApiEncounterChanceProvider.ParseEncounters(json));

        // Assert
        Assert.IsType<EncounterChanceUnavailableException>(exception);
    }

    /// <summary>Verifies that a location area document of another area is rejected.</summary>
    [Fact]
    public void Location_area_of_another_area_throws_unavailable()
    {
        // Arrange
        var json = PokeApiEncounterChanceProvider.ReduceLocationArea(LocationAreaJson);

        // Act
        var exception = Record.Exception(() => PokeApiEncounterChanceProvider.ParseLocationArea(json, 8));

        // Assert
        Assert.IsType<EncounterChanceUnavailableException>(exception);
    }

    /// <summary>Verifies that slots without a time of day count toward every time, as in Diamond, Pearl, and Platinum.</summary>
    [Fact]
    public void Untimed_slots_count_toward_every_time()
    {
        // Arrange
        Detail[] details =
        [
            Walk("platinum", 20),
            Walk("platinum", 10, "time-night")
        ];

        // Act
        var chances = PokeApiEncounterChanceProvider.Combine(details);

        // Assert
        Assert.Equal(
            [
                new EncounterChance(20, 20, [EncounterCondition.Morning, EncounterCondition.Day]),
                new EncounterChance(30, 30, [EncounterCondition.Night])
            ],
            chances[(1, EncounterMethod.Walking)]);
    }

    /// <summary>Verifies that timed slots add up and default states are ignored, as in HeartGold and SoulSilver.</summary>
    [Fact]
    public void Night_slots_add_up_and_ignore_default_states()
    {
        // Arrange
        Detail[] details =
        [
            Walk("heartgold", 20, "time-night"),
            Walk("heartgold", 20, "time-night"),
            Walk("heartgold", 10, "time-night", "radio-off"),
            Walk("heartgold", 10, "time-night", "radio-off"),
            Walk("heartgold", 10, "time-night", "radio-off"),
            Walk("heartgold", 10, "time-night", "radio-off"),
            Walk("heartgold", 4, "time-night"),
            Walk("heartgold", 1, "time-night")
        ];

        // Act
        var chances = PokeApiEncounterChanceProvider.Combine(details);

        // Assert
        Assert.Equal([new EncounterChance(85, 85, [EncounterCondition.Night])], chances[(1, EncounterMethod.Walking)]);
    }

    /// <summary>Verifies that a chance that's the same at every time of day has no conditions.</summary>
    [Fact]
    public void Same_chance_at_every_time_has_no_conditions()
    {
        // Arrange
        Detail[] details =
        [
            Walk("heartgold", 30, "time-morning"),
            Walk("heartgold", 30, "time-day"),
            Walk("heartgold", 30, "time-night")
        ];

        // Act
        var chances = PokeApiEncounterChanceProvider.Combine(details);

        // Assert
        Assert.Equal([new EncounterChance(30, 30, [])], chances[(1, EncounterMethod.Walking)]);
    }

    /// <summary>Verifies that a game without conditions, such as FireRed, gets one chance.</summary>
    [Fact]
    public void Slots_without_conditions_add_up()
    {
        // Arrange
        Detail[] details = [Walk("firered", 20), Walk("firered", 10), Walk("firered", 5)];

        // Act
        var chances = PokeApiEncounterChanceProvider.Combine(details);

        // Assert
        Assert.Equal([new EncounterChance(35, 35, [])], chances[(1, EncounterMethod.Walking)]);
    }

    /// <summary>Verifies that slots that need the Poké Radar, a swarm, or a GBA cartridge are separate chances after the base chance.</summary>
    [Fact]
    public void Special_slots_are_separate_chances()
    {
        // Arrange
        Detail[] details =
        [
            Walk("diamond", 10, "swarm-no", "radar-off", "slot2-none"),
            Walk("diamond", 4, "slot2-ruby"),
            Walk("diamond", 4, "slot2-ruby"),
            Walk("diamond", 10, "radar-on"),
            Walk("diamond", 20, "swarm-yes")
        ];

        // Act
        var chances = PokeApiEncounterChanceProvider.Combine(details);

        // Assert
        Assert.Equal(
            [
                new EncounterChance(10, 10, []),
                new EncounterChance(20, 20, [EncounterCondition.Swarm]),
                new EncounterChance(10, 10, [EncounterCondition.PokeRadar]),
                new EncounterChance(8, 8, [EncounterCondition.RubyInserted])
            ],
            chances[(1, EncounterMethod.Walking)]);
    }

    /// <summary>Verifies that the chances of several games, areas, and tree groups become a range that leaves out the ones without the encounter.</summary>
    [Fact]
    public void Games_areas_and_tables_merge_into_ranges()
    {
        // Arrange
        Detail[] details =
        [
            Walk("firered", 30),
            Walk("leafgreen", 20),
            new(1, 11, "firered", "walk", 45, []),
            new(1, 10, "firered", "headbutt", 50, ["headbutt-tree-common"]),
            new(1, 10, "firered", "headbutt", 80, ["headbutt-tree-rare"]),
            new(2, 10, "leafgreen", "walk", 5, ["time-night"])
        ];

        // Act
        var chances = PokeApiEncounterChanceProvider.Combine(details);

        // Assert
        Assert.Equal([new EncounterChance(20, 45, [])], chances[(1, EncounterMethod.Walking)]);
        Assert.Equal([new EncounterChance(50, 80, [])], chances[(1, EncounterMethod.Headbutt)]);
        Assert.Equal([new EncounterChance(5, 5, [EncounterCondition.Night])], chances[(2, EncounterMethod.Walking)]);
    }

    /// <summary>Verifies that the Bug-Catching Contest and Generation V spots map to the methods FullDex shows.</summary>
    [Fact]
    public void Contest_and_spots_map_to_methods()
    {
        // Arrange
        Detail[] details =
        [
            new(1, 10, "heartgold", "walk", 20, ["bug-catching-contest-yes", "story-progress-national-dex", "weekday-tuesday"]),
            new(2, 10, "black", "cave-spots", 100, []),
            new(3, 10, "black", "super-rod-spots", 15, []),
            new(3, 10, "black", "super-rod", 5, [])
        ];

        // Act
        var chances = PokeApiEncounterChanceProvider.Combine(details);

        // Assert
        Assert.Equal([new EncounterChance(20, 20, [])], chances[(1, EncounterMethod.BugContest)]);
        Assert.Equal([new EncounterChance(100, 100, [EncounterCondition.DustCloud])], chances[(2, EncounterMethod.Walking)]);
        Assert.Equal(
            [new EncounterChance(5, 5, []), new EncounterChance(15, 15, [EncounterCondition.RipplingWater])],
            chances[(3, EncounterMethod.SuperRod)]);
    }

    /// <summary>Verifies that X and Y hordes, ambushes, flowers, and rough terrain map to the methods FullDex shows.</summary>
    [Fact]
    public void X_and_y_methods_map_to_methods()
    {
        // Arrange
        Detail[] details =
        [
            new(1, 10, "x", "horde", 5, []),
            new(2, 10, "x", "ceiling-ambush", 15, []),
            new(2, 11, "x", "rustling-bush-ambush", 10, []),
            new(3, 10, "x", "walk", 4, []),
            new(3, 10, "x", "yellow-flowers", 10, []),
            new(3, 10, "x", "rough-terrain", 20, []),
            new(4, 10, "x", "walk", 33, ["friend-safari-slot-1"])
        ];

        // Act
        var chances = PokeApiEncounterChanceProvider.Combine(details);

        // Assert
        Assert.Equal([new EncounterChance(5, 5, [])], chances[(1, EncounterMethod.Horde)]);
        Assert.Equal([new EncounterChance(10, 15, [])], chances[(2, EncounterMethod.Ambush)]);
        Assert.Equal(
            [
                new EncounterChance(4, 4, []),
                new EncounterChance(10, 10, [EncounterCondition.YellowFlowers]),
                new EncounterChance(20, 20, [EncounterCondition.RoughTerrain])
            ],
            chances[(3, EncounterMethod.Walking)]);
        Assert.False(chances.ContainsKey((4, EncounterMethod.Walking)));
    }

    /// <summary>Verifies that Sun and Moon walking, surfing, fishing, and bubbling spots are chances of one wild encounter.</summary>
    [Fact]
    public void Sun_and_moon_tables_are_chances_of_one_wild_encounter()
    {
        // Arrange
        Detail[] details =
        [
            new(1, 10, "sun", "walk", 50, []),
            new(1, 10, "sun", "surf", 20, []),
            new(1, 10, "sun", "super-rod", 79, []),
            new(1, 10, "sun", "bubbling-spots", 60, []),
            new(1, 10, "sun", "sos", 10, []),
            new(2, 10, "sun", "island-scan", 100, [])
        ];

        // Act
        var chances = PokeApiEncounterChanceProvider.Combine(details);

        // Assert
        Assert.Equal(
            [
                new EncounterChance(50, 50, [EncounterCondition.Walking]),
                new EncounterChance(20, 20, [EncounterCondition.Surfing]),
                new EncounterChance(79, 79, [EncounterCondition.Fishing]),
                new EncounterChance(60, 60, [EncounterCondition.BubblingSpot])
            ],
            chances[(1, EncounterMethod.Wild)]);
        Assert.Equal([new EncounterChance(10, 10, [])], chances[(1, EncounterMethod.Sos)]);
        Assert.Equal([new EncounterChance(100, 100, [])], chances[(2, EncounterMethod.IslandScan)]);
    }

    /// <summary>Verifies that slots with conditions or methods FullDex doesn't know are left out.</summary>
    [Fact]
    public void Unknown_conditions_and_methods_are_left_out()
    {
        // Arrange
        Detail[] details =
        [
            Walk("diamond", 10, "great-marsh-daily-slot-3-of-32"),
            new(1, 10, "diamond", "gift", 100, [])
        ];

        // Act
        var chances = PokeApiEncounterChanceProvider.Combine(details);

        // Assert
        Assert.Empty(chances);
    }

    private static Detail Walk(string version, int chance, params string[] conditions) =>
        new(1, 10, version, "walk", chance, conditions);

    private sealed class RoutingHandler(string encounters, string locationArea, string location, HttpStatusCode statusCode = HttpStatusCode.OK) : HttpMessageHandler
    {
        public List<Uri> RequestedUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestedUris.Add(request.RequestUri!);
            var path = request.RequestUri!.AbsolutePath;
            var body = path.Contains("/encounters", StringComparison.Ordinal)
                ? encounters
                : path.Contains("/location-area/", StringComparison.Ordinal) ? locationArea : location;
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(statusCode == HttpStatusCode.OK ? body : string.Empty, Encoding.UTF8, "application/json")
            });
        }
    }
}
