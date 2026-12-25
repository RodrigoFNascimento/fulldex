using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Tests the schematic region maps drawn for FullDex. Every game with a map runs the same checks.
/// </summary>
public sealed class SchematicRegionMapTests
{
    // Generation IV numbers its special locations, such as in-game trades, from 2000 and Generation V from 30000.
    private const int FirstSpecialLocation = 2000;

    /// <summary>
    /// Gets each game that has a map, with the location numbers of the places with encounters that the map leaves out
    /// on purpose because the in-game town map doesn't show them.
    /// </summary>
    public static TheoryData<GameFamily, int[]> MappedGames => new()
    {
        // Every place with encounters in Red, Blue, and Yellow is on the map.
        { GameFamily.RedBlue, [] },
        { GameFamily.Yellow, [] },

        // Every place with encounters in Gold, Silver, and Crystal is on the map.
        { GameFamily.GoldSilver, [] },
        { GameFamily.Crystal, [] },

        // Navel Rock and Birth Island, which no town map has a square for, and the in-game trades, which Generation III
        // gives the location number 254.
        { GameFamily.FireRedLeafGreen, [174, 187, 254] },

        // Birth Island, Faraway Island, and Navel Rock, which the town map has no square for; Marine Cave and Terra Cave,
        // which move between routes; and the in-game trades.
        { GameFamily.RubySapphireEmerald, [200, 201, 203, 205, 211, 254] },

        // Every place with encounters in Diamond, Pearl, and Platinum is on the town map.
        { GameFamily.DiamondPearl, [] },
        { GameFamily.Platinum, [] },

        // Sinjoh Ruins and Embedded Tower, which neither town map has a square for.
        { GameFamily.HeartGoldSoulSilver, [231, 232] },

        // Liberty Garden, which the town map has no square for.
        { GameFamily.BlackWhite, [62] },

        // Hidden Grotto and Nature Preserve.
        { GameFamily.Black2White2, [143, 147] },

        // Every place with encounters in X and Y is on the town map or lights up where it's entered from.
        { GameFamily.XY, [] },

        // The Mirage spots, which move from day to day or are reached only by soaring, and soaring in the sky.
        { GameFamily.OmegaRubyAlphaSapphire, [326, 328, 330, 332, 334, 336, 338, 340, 342, 344, 348] },

        // Every place with encounters in Sun and Moon is on the town map; Poké Pelago and the event encounters are
        // special locations.
        { GameFamily.SunMoon, [] },

        // Ultra Deep Sea, Ultra Megalopolis, Megalo Tower, and the Ultra Space worlds, which are reached through
        // Ultra Wormholes and aren't on the town map.
        { GameFamily.UltraSunUltraMoon, [190, 206, 208, 210, 212, 214, 216, 218, 220, 222] }
    };

    /// <summary>
    /// Gets each game that has a map.
    /// </summary>
    public static TheoryData<GameFamily> GamesWithMap => new(MappedGames.Select(row => row.Data.Item1));

    /// <summary>
    /// Verifies that every game that has a map is listed in <see cref="MappedGames"/>, so its map is checked.
    /// </summary>
    [Fact]
    public void Every_game_with_a_map_is_checked()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();
        var listed = GamesWithMap.Select(row => row.Data).ToHashSet();

        // Act
        var withMap = Enum.GetValues<GameFamily>().Where(game => provider.GetRegionMap(game) is not null).ToHashSet();

        // Assert
        Assert.Equal(listed.Order(), withMap.Order());
    }

    /// <summary>
    /// Verifies that every line has a start and an end, and every point is inside the map.
    /// </summary>
    /// <param name="game">The game whose map is checked.</param>
    [Theory]
    [MemberData(nameof(GamesWithMap))]
    public void Map_points_are_inside_the_map(GameFamily game)
    {
        // Arrange
        var map = new PkhexSpeciesGameDataProvider().GetRegionMap(game)!;

        // Act
        var points = map.Lines.SelectMany(line => line.Points).Concat(map.Stops.Select(stop => stop.Position)).ToArray();

        // Assert
        Assert.All(map.Lines, line => Assert.True(line.Points.Count >= 2));
        Assert.All(points, point => Assert.InRange(point.X, 0, map.Width));
        Assert.All(points, point => Assert.InRange(point.Y, 0, map.Height));
        Assert.Contains(map.Stops, stop => stop.IsTown);
    }

    /// <summary>
    /// Verifies that the map shows exactly the places with encounters, apart from the ones left out on purpose and the
    /// trades that have no place. Towns are always shown, with or without encounters.
    /// </summary>
    /// <param name="game">The game whose map is checked.</param>
    /// <param name="leftOut">The places with encounters that the map leaves out on purpose.</param>
    [Theory]
    [MemberData(nameof(MappedGames))]
    public void Map_shows_exactly_the_places_with_encounters(GameFamily game, int[] leftOut)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();
        var map = provider.GetRegionMap(game)!;
        var mappedPlaces = map.Lines.SelectMany(line => line.LocationIds)
            .Concat(map.Stops.Where(stop => !stop.IsTown).SelectMany(stop => stop.LocationIds))
            .ToHashSet();
        var mappedTowns = map.Stops.Where(stop => stop.IsTown).SelectMany(stop => stop.LocationIds);

        // Act
        var encounterPlaces = Enumerable.Range(1, 1025)
            .Select(speciesId => provider.GetLocations(speciesId, game, "en"))
            .TakeWhile(locations => locations is not null)
            .SelectMany(locations => locations!)
            .Select(location => location.LocationId)
            .Where(id => !leftOut.Contains(id) && id < FirstSpecialLocation)
            .ToHashSet();

        // Assert
        Assert.Empty(encounterPlaces.Except(mappedPlaces).Except(mappedTowns));
        Assert.Empty(mappedPlaces.Except(encounterPlaces));
    }

    /// <summary>
    /// Verifies that Black 2 and White 2 show every town of Unova.
    /// </summary>
    [Fact]
    public void Updated_unova_has_every_town()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var map = provider.GetRegionMap(GameFamily.Black2White2)!;

        // Assert
        Assert.Equal(19, map.Stops.Count(stop => stop.IsTown));
    }

    /// <summary>
    /// Verifies that FireRed and LeafGreen show every town of Kanto and the Sevii Islands.
    /// </summary>
    [Fact]
    public void Kanto_and_the_sevii_islands_have_every_town()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var map = provider.GetRegionMap(GameFamily.FireRedLeafGreen)!;

        // Assert
        Assert.Equal(18, map.Stops.Count(stop => stop.IsTown));
    }

    /// <summary>
    /// Verifies that Black and White show every town of Unova.
    /// </summary>
    [Fact]
    public void Original_unova_has_every_town()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var map = provider.GetRegionMap(GameFamily.BlackWhite)!;

        // Assert
        Assert.Equal(14, map.Stops.Count(stop => stop.IsTown));
    }

    /// <summary>
    /// Verifies that Diamond, Pearl, and Platinum show every town of Sinnoh, the Pokémon League, and the three Battle
    /// Zone areas.
    /// </summary>
    /// <param name="game">The game whose map is checked.</param>
    [Theory]
    [InlineData(GameFamily.DiamondPearl)]
    [InlineData(GameFamily.Platinum)]
    public void Sinnoh_has_every_town(GameFamily game)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var map = provider.GetRegionMap(game)!;

        // Assert
        Assert.Equal(18, map.Stops.Count(stop => stop.IsTown));
    }

    /// <summary>
    /// Verifies that HeartGold and SoulSilver show every town of Johto and Kanto, and Indigo Plateau.
    /// </summary>
    [Fact]
    public void Johto_and_kanto_have_every_town()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var map = provider.GetRegionMap(GameFamily.HeartGoldSoulSilver)!;

        // Assert
        Assert.Equal(21, map.Stops.Count(stop => stop.IsTown));
    }
}
