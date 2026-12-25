using System.Net;
using System.Text;
using FullDex.Application;
using FullDex.Domain;
using Xunit;
using Detail = FullDex.Infrastructure.PokeApiEncounterChanceProvider.EncounterDetail;

namespace FullDex.Infrastructure.Tests.Integration;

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

    /// <summary>
    /// Removes the temporary cache directory.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(cacheDirectory))
        {
            Directory.Delete(cacheDirectory, recursive: true);
        }
    }

    /// <summary>
    /// Verifies that chances are keyed by the location's game index in the save's generation.
    /// </summary>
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

    /// <summary>
    /// Verifies that a location without a game index in the save's generation has no chances.
    /// </summary>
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

    /// <summary>
    /// Verifies that a save that records its game only gets that game's chances.
    /// </summary>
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

    /// <summary>
    /// Verifies that an X save gets the X chances, matched by the Generation VI game index.
    /// </summary>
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

    /// <summary>
    /// Verifies that an Alpha Sapphire save gets only the Alpha Sapphire chances.
    /// </summary>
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

    /// <summary>
    /// Verifies that a regional form reads that form's encounters and caches them apart from the regular form.
    /// </summary>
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

    /// <summary>
    /// Verifies that an Ultra Moon save gets only the Ultra Moon chances, matched by the Generation VII game index.
    /// </summary>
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

    /// <summary>
    /// Verifies that cached resources are reused by a new provider without a request, keeping only the fields FullDex
    /// uses.
    /// </summary>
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

    /// <summary>
    /// Verifies that a failed request is reported as unavailable chances.
    /// </summary>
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

    /// <summary>
    /// Verifies that slots with conditions or methods FullDex doesn't know are left out.
    /// </summary>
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
