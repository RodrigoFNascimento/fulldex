using FullDex.Domain;
using PKHeX.Core;
using Xunit;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Verifies which regional Pokédex each supported save family uses.
/// </summary>
public sealed class RegionalPokedexMappingTests
{
    /// <summary>Verifies the regional Pokédex of each supported game.</summary>
    [Fact]
    public void Each_supported_game_maps_to_its_regional_pokedex()
    {
        // Arrange
        var saves = new (SaveFile Save, RegionalPokedex Expected)[]
        {
            (new SAV3FRLG(), RegionalPokedex.Kanto),
            (new SAV3RS(), RegionalPokedex.Hoenn),
            (new SAV3E(), RegionalPokedex.Hoenn),
            (new SAV4DP(), RegionalPokedex.OriginalSinnoh),
            (new SAV4Pt(), RegionalPokedex.ExtendedSinnoh),
            (new SAV4HGSS(), RegionalPokedex.UpdatedJohto),
            (new SAV5BW(), RegionalPokedex.OriginalUnova),
            (new SAV5B2W2(), RegionalPokedex.UpdatedUnova)
        };

        // Act
        var mapped = saves.Select(item => PkhexSaveFileParser.GetRegionalPokedex(item.Save)).ToArray();

        // Assert
        Assert.Equal(saves.Select(item => (RegionalPokedex?)item.Expected), mapped);
    }

    /// <summary>
    /// Verifies that Emerald and the Generation V games are told apart from the other games of their regional
    /// Pokédex, and that the other paired games aren't.
    /// </summary>
    [Fact]
    public void Single_game_is_known_only_when_the_save_records_it()
    {
        // Arrange
        var saves = new (SaveFile Save, SaveGame? Expected)[]
        {
            (new SAV3FRLG(), null),
            (new SAV3RS(), null),
            (new SAV3E(), SaveGame.Emerald),
            (new SAV4DP(), null),
            (new SAV4HGSS(), null),
            (new SAV5BW { Version = GameVersion.B }, SaveGame.Black),
            (new SAV5BW { Version = GameVersion.W }, SaveGame.White),
            (new SAV5B2W2 { Version = GameVersion.B2 }, SaveGame.Black2),
            (new SAV5B2W2 { Version = GameVersion.W2 }, SaveGame.White2)
        };

        // Act
        var games = saves.Select(item => PkhexSaveFileParser.GetGame(item.Save)).ToArray();

        // Assert
        Assert.Equal(saves.Select(item => item.Expected), games);
    }
}
