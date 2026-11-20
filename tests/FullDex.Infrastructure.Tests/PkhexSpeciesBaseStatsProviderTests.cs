using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Tests the PKHeX-backed base stats provider.
/// </summary>
public sealed class PkhexSpeciesBaseStatsProviderTests
{
    /// <summary>Verifies that a Generation V game returns that generation's stats, before later games changed them.</summary>
    [Fact]
    public void Returns_generation_five_stats_for_unova_save()
    {
        // Arrange
        var provider = new PkhexSpeciesBaseStatsProvider();

        // Act
        var stats = provider.GetBaseStats(25, RegionalPokedex.UpdatedUnova);

        // Assert
        Assert.Equal(new SpeciesBaseStats(35, 55, 30, 50, 40, 90), stats);
        Assert.Equal(300, stats?.Total);
    }

    /// <summary>Verifies that a species the game doesn't have returns no stats.</summary>
    [Fact]
    public void Returns_null_for_species_outside_the_game()
    {
        // Arrange
        var provider = new PkhexSpeciesBaseStatsProvider();

        // Act
        var stats = provider.GetBaseStats(494, RegionalPokedex.Hoenn);

        // Assert
        Assert.Null(stats);
    }

    /// <summary>Verifies that stats are left out when the games sharing a regional Pokédex disagree, as for Deoxys in FireRed and LeafGreen.</summary>
    [Fact]
    public void Returns_null_when_games_sharing_the_pokedex_disagree()
    {
        // Arrange
        var provider = new PkhexSpeciesBaseStatsProvider();

        // Act
        var stats = provider.GetBaseStats(386, RegionalPokedex.Kanto);

        // Assert
        Assert.Null(stats);
    }

    /// <summary>Verifies that stats are returned when the games sharing a regional Pokédex agree.</summary>
    [Fact]
    public void Returns_stats_when_games_sharing_the_pokedex_agree()
    {
        // Arrange
        var provider = new PkhexSpeciesBaseStatsProvider();

        // Act
        var stats = provider.GetBaseStats(1, RegionalPokedex.Kanto);

        // Assert
        Assert.Equal(new SpeciesBaseStats(45, 49, 49, 65, 65, 45), stats);
    }

    /// <summary>Verifies that an invalid species identifier has no stats.</summary>
    [Fact]
    public void Returns_null_for_invalid_species_identifier()
    {
        // Arrange
        var provider = new PkhexSpeciesBaseStatsProvider();

        // Act
        var stats = provider.GetBaseStats(0, RegionalPokedex.OriginalSinnoh);

        // Assert
        Assert.Null(stats);
    }
}
