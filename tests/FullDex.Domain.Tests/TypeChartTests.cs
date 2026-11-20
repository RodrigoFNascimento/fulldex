using Xunit;

namespace FullDex.Domain.Tests;

/// <summary>
/// Tests the <see cref="TypeChart"/> rules.
/// </summary>
public sealed class TypeChartTests
{
    /// <summary>Verifies that the multipliers of a dual-type species multiply, as for Grass and Poison.</summary>
    [Fact]
    public void Dual_type_multipliers_multiply()
    {
        // Arrange
        var chart = TypeChart.ForGame(RegionalPokedex.Kanto);

        // Act
        var matchups = chart.GetMatchupsAgainst([PokemonType.Grass, PokemonType.Poison]).ToDictionary(matchup => matchup.AttackingType, matchup => matchup.Multiplier);

        // Assert
        Assert.Equal(2, matchups[PokemonType.Fire]);
        Assert.Equal(2, matchups[PokemonType.Psychic]);
        Assert.Equal(1, matchups[PokemonType.Ground]);
        Assert.Equal(0.5, matchups[PokemonType.Water]);
        Assert.Equal(0.25, matchups[PokemonType.Grass]);
    }

    /// <summary>Verifies that a multiplier of four is reached when both types are weak to the attacking type.</summary>
    [Fact]
    public void Shared_weakness_quadruples_damage()
    {
        // Arrange
        var chart = TypeChart.ForGame(RegionalPokedex.OriginalSinnoh);

        // Act
        var matchups = chart.GetMatchupsAgainst([PokemonType.Dragon, PokemonType.Ground]);

        // Assert
        Assert.Equal(4, matchups.Single(matchup => matchup.AttackingType == PokemonType.Ice).Multiplier);
        Assert.Equal(0, matchups.Single(matchup => matchup.AttackingType == PokemonType.Electric).Multiplier);
    }

    /// <summary>Verifies that Steel resists Ghost and Dark, as it did before Generation VI.</summary>
    [Fact]
    public void Steel_resists_ghost_and_dark_before_generation_six()
    {
        // Arrange
        var chart = TypeChart.ForGame(RegionalPokedex.UpdatedUnova);

        // Act
        var matchups = chart.GetMatchupsAgainst([PokemonType.Steel]);

        // Assert
        Assert.Equal(0.5, matchups.Single(matchup => matchup.AttackingType == PokemonType.Ghost).Multiplier);
        Assert.Equal(0.5, matchups.Single(matchup => matchup.AttackingType == PokemonType.Dark).Multiplier);
        Assert.Equal(0, matchups.Single(matchup => matchup.AttackingType == PokemonType.Poison).Multiplier);
    }

    /// <summary>Verifies that the chart lists every type of the supported games once, without Fairy.</summary>
    [Fact]
    public void Chart_lists_the_seventeen_types_without_fairy()
    {
        // Arrange
        var chart = TypeChart.ForGame(RegionalPokedex.Hoenn);

        // Act
        var attackingTypes = chart.GetMatchupsAgainst([PokemonType.Normal]).Select(matchup => matchup.AttackingType).ToArray();

        // Assert
        Assert.Equal(17, attackingTypes.Length);
        Assert.Equal(attackingTypes.Distinct(), attackingTypes);
        Assert.DoesNotContain(PokemonType.Fairy, attackingTypes);
    }

    /// <summary>Verifies that a type the chart doesn't have is rejected.</summary>
    [Fact]
    public void Fairy_defender_is_rejected()
    {
        // Arrange
        var chart = TypeChart.ForGame(RegionalPokedex.UpdatedUnova);

        // Act
        var exception = Record.Exception(() => chart.GetMatchupsAgainst([PokemonType.Fairy]));

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }
}
