using FullDex.Application;
using Xunit;
using Detail = FullDex.Infrastructure.PokeApiEncounterChanceProvider.EncounterDetail;

namespace FullDex.Infrastructure.Tests.Unit;

/// <summary>
/// Verifies parsing and combining of PokéAPI encounter chances.
/// </summary>
public sealed class PokeApiEncounterChanceProviderTests
{
    private const string LocationAreaJson = """
        { "id": 7, "name": "test-route-area", "location": { "name": "test-route", "url": "https://pokeapi.co/api/v2/location/3/" }, "pokemon_encounters": [] }
        """;

    /// <summary>
    /// Verifies that a location with several game indices in one generation has chances under each of them.
    /// </summary>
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

    /// <summary>
    /// Verifies that an invalid encounter document is reported as unavailable chances.
    /// </summary>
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

    /// <summary>
    /// Verifies that a location area document of another area is rejected.
    /// </summary>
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

    /// <summary>
    /// Verifies that slots without a time of day count toward every time, as in Diamond, Pearl, and Platinum.
    /// </summary>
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

    /// <summary>
    /// Verifies that timed slots add up and default states are ignored, as in HeartGold and SoulSilver.
    /// </summary>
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

    /// <summary>
    /// Verifies that a chance that's the same at every time of day has no conditions.
    /// </summary>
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

    /// <summary>
    /// Verifies that a game without conditions, such as FireRed, gets one chance.
    /// </summary>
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

    /// <summary>
    /// Verifies that slots that need the Poké Radar, a swarm, or a GBA cartridge are separate chances after the base
    /// chance.
    /// </summary>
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

    /// <summary>
    /// Verifies that the chances of several games, areas, and tree groups become a range that leaves out the ones
    /// without the encounter.
    /// </summary>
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

    /// <summary>
    /// Verifies that the Bug-Catching Contest and Generation V spots map to the methods FullDex shows.
    /// </summary>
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

    /// <summary>
    /// Verifies that X and Y hordes, ambushes, flowers, and rough terrain map to the methods FullDex shows.
    /// </summary>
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

    /// <summary>
    /// Verifies that Sun and Moon walking, surfing, fishing, and bubbling spots are chances of one wild encounter.
    /// </summary>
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

    private static Detail Walk(string version, int chance, params string[] conditions) =>
        new(1, 10, version, "walk", chance, conditions);
}
