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
}
