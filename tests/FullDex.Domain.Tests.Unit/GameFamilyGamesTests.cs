using Xunit;

namespace FullDex.Domain.Tests.Unit;

/// <summary>
/// Tests the games of each <see cref="GameFamily"/> and the Mythical Pokémon list.
/// </summary>
public sealed class GameFamilyGamesTests
{
    /// <summary>
    /// Verifies the games a save may come from when it doesn't record its game.
    /// </summary>
    [Theory]
    [InlineData(GameFamily.RedBlue, new[] { SaveGame.Red, SaveGame.Blue })]
    [InlineData(GameFamily.Yellow, new SaveGame[0])]
    [InlineData(GameFamily.GoldSilver, new[] { SaveGame.Gold, SaveGame.Silver })]
    [InlineData(GameFamily.FireRedLeafGreen, new[] { SaveGame.FireRed, SaveGame.LeafGreen })]
    [InlineData(GameFamily.RubySapphireEmerald, new[] { SaveGame.Ruby, SaveGame.Sapphire })]
    [InlineData(GameFamily.DiamondPearl, new[] { SaveGame.Diamond, SaveGame.Pearl })]
    [InlineData(GameFamily.Platinum, new SaveGame[0])]
    [InlineData(GameFamily.HeartGoldSoulSilver, new[] { SaveGame.HeartGold, SaveGame.SoulSilver })]
    [InlineData(GameFamily.BlackWhite, new SaveGame[0])]
    [InlineData(GameFamily.UltraSunUltraMoon, new SaveGame[0])]
    public void Unrecorded_games_are_the_games_the_player_chooses_between(GameFamily family, SaveGame[] expected)
    {
        // Arrange
        var games = family.GetGames();

        // Act
        var unrecorded = family.GetUnrecordedGames();

        // Assert
        Assert.Equal(expected, unrecorded);
        Assert.All(unrecorded, game => Assert.Contains(game, games));
    }

    /// <summary>
    /// Verifies that every game belongs to one family, and that the single-game families list none.
    /// </summary>
    [Fact]
    public void Every_game_belongs_to_one_family()
    {
        // Arrange
        var families = Enum.GetValues<GameFamily>();

        // Act
        var games = families.SelectMany(family => family.GetGames()).ToArray();

        // Assert
        Assert.Equal(Enum.GetValues<SaveGame>().Order(), games.Order());
        Assert.Empty(GameFamily.Yellow.GetGames());
        Assert.Empty(GameFamily.Crystal.GetGames());
        Assert.Empty(GameFamily.Platinum.GetGames());
    }

    /// <summary>
    /// Verifies the generation of some families.
    /// </summary>
    [Theory]
    [InlineData(GameFamily.Yellow, 1)]
    [InlineData(GameFamily.Crystal, 2)]
    [InlineData(GameFamily.RubySapphireEmerald, 3)]
    [InlineData(GameFamily.HeartGoldSoulSilver, 4)]
    [InlineData(GameFamily.Black2White2, 5)]
    [InlineData(GameFamily.OmegaRubyAlphaSapphire, 6)]
    [InlineData(GameFamily.SunMoon, 7)]
    public void Families_have_their_generation(GameFamily family, int expected)
    {
        // Arrange
        var game = family;

        // Act
        var generation = game.GetGeneration();

        // Assert
        Assert.Equal(expected, generation);
    }

    /// <summary>
    /// Verifies the Mythical Pokémon up to a generation.
    /// </summary>
    [Fact]
    public void Mythical_pokemon_follow_their_generation()
    {
        // Arrange
        int[] expected = [151, 251, 385, 386];

        // Act
        var upToThree = MythicalPokemon.UpTo(3);

        // Assert
        Assert.Equal(expected, upToThree);
        Assert.True(MythicalPokemon.Contains(807));
        Assert.False(MythicalPokemon.Contains(150));
    }

    /// <summary>
    /// Verifies that each generation adds its Mythical Pokémon to those of the earlier ones.
    /// </summary>
    [Theory]
    [InlineData(3, 4, 386)]
    [InlineData(4, 9, 493)]
    [InlineData(5, 13, 649)]
    [InlineData(6, 16, 721)]
    [InlineData(7, 21, 809)]
    public void Mythical_pokemon_include_those_of_the_latest_generation(int latest, int count, int lastSpeciesId)
    {
        // Arrange
        var generation = latest;

        // Act
        var species = MythicalPokemon.UpTo(generation);

        // Assert
        Assert.Equal(count, species.Count);
        Assert.Equal(lastSpeciesId, species[^1]);
    }
}
