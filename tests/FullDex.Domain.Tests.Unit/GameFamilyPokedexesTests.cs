using Xunit;

namespace FullDex.Domain.Tests.Unit;

/// <summary>
/// Tests the regional Pokédexes of each <see cref="GameFamily"/>.
/// </summary>
public sealed class GameFamilyPokedexesTests
{
    /// <summary>
    /// Verifies the regional Pokédexes of each game family.
    /// </summary>
    [Fact]
    public void Each_game_family_has_its_regional_pokedexes()
    {
        // Arrange
        var expected = new Dictionary<GameFamily, RegionalPokedex[]>
        {
            [GameFamily.RedBlue] = [],
            [GameFamily.Yellow] = [],
            [GameFamily.GoldSilver] = [RegionalPokedex.OriginalJohto],
            [GameFamily.Crystal] = [RegionalPokedex.OriginalJohto],
            [GameFamily.FireRedLeafGreen] = [RegionalPokedex.Kanto],
            [GameFamily.RubySapphireEmerald] = [RegionalPokedex.Hoenn],
            [GameFamily.DiamondPearl] = [RegionalPokedex.OriginalSinnoh],
            [GameFamily.Platinum] = [RegionalPokedex.ExtendedSinnoh],
            [GameFamily.HeartGoldSoulSilver] = [RegionalPokedex.UpdatedJohto],
            [GameFamily.BlackWhite] = [RegionalPokedex.OriginalUnova],
            [GameFamily.Black2White2] = [RegionalPokedex.UpdatedUnova],
            [GameFamily.XY] = [RegionalPokedex.CentralKalos, RegionalPokedex.CoastalKalos, RegionalPokedex.MountainKalos],
            [GameFamily.OmegaRubyAlphaSapphire] = [RegionalPokedex.UpdatedHoenn],
            [GameFamily.SunMoon] =
            [
                RegionalPokedex.OriginalAlola,
                RegionalPokedex.OriginalMelemele,
                RegionalPokedex.OriginalAkala,
                RegionalPokedex.OriginalUlaula,
                RegionalPokedex.OriginalPoni
            ],
            [GameFamily.UltraSunUltraMoon] =
            [
                RegionalPokedex.UpdatedAlola,
                RegionalPokedex.UpdatedMelemele,
                RegionalPokedex.UpdatedAkala,
                RegionalPokedex.UpdatedUlaula,
                RegionalPokedex.UpdatedPoni
            ]
        };

        // Act
        var pokedexes = Enum.GetValues<GameFamily>().ToDictionary(family => family, family => family.GetRegionalPokedexes().ToArray());

        // Assert
        Assert.Equal(expected, pokedexes);
    }
}
