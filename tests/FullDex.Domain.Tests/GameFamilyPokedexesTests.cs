using Xunit;

namespace FullDex.Domain.Tests;

/// <summary>
/// Tests the regional Pokédexes of each <see cref="GameFamily"/>.
/// </summary>
public sealed class GameFamilyPokedexesTests
{
    /// <summary>Verifies the regional Pokédex of each game family.</summary>
    [Fact]
    public void Each_game_family_has_its_regional_pokedex()
    {
        // Arrange
        var expected = new Dictionary<GameFamily, RegionalPokedex>
        {
            [GameFamily.FireRedLeafGreen] = RegionalPokedex.Kanto,
            [GameFamily.RubySapphireEmerald] = RegionalPokedex.Hoenn,
            [GameFamily.DiamondPearl] = RegionalPokedex.OriginalSinnoh,
            [GameFamily.Platinum] = RegionalPokedex.ExtendedSinnoh,
            [GameFamily.HeartGoldSoulSilver] = RegionalPokedex.UpdatedJohto,
            [GameFamily.BlackWhite] = RegionalPokedex.OriginalUnova,
            [GameFamily.Black2White2] = RegionalPokedex.UpdatedUnova
        };

        // Act
        var pokedexes = Enum.GetValues<GameFamily>().ToDictionary(family => family, family => family.GetRegionalPokedex());

        // Assert
        Assert.Equal(expected, pokedexes);
    }
}
