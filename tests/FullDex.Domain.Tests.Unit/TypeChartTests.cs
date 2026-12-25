using Xunit;

namespace FullDex.Domain.Tests.Unit;

/// <summary>
/// Tests the <see cref="TypeChart"/> rules.
/// </summary>
public sealed class TypeChartTests
{
    /// <summary>
    /// Verifies that the multipliers of a dual-type species multiply, as for Grass and Poison.
    /// </summary>
    [Fact]
    public void Dual_type_multipliers_multiply()
    {
        // Arrange
        var chart = TypeChart.ForGame(GameFamily.FireRedLeafGreen);

        // Act
        var matchups = chart.GetMatchupsAgainst([PokemonType.Grass, PokemonType.Poison]).ToDictionary(matchup => matchup.AttackingType, matchup => matchup.Multiplier);

        // Assert
        Assert.Equal(2, matchups[PokemonType.Fire]);
        Assert.Equal(2, matchups[PokemonType.Psychic]);
        Assert.Equal(1, matchups[PokemonType.Ground]);
        Assert.Equal(0.5, matchups[PokemonType.Water]);
        Assert.Equal(0.25, matchups[PokemonType.Grass]);
    }

    /// <summary>
    /// Verifies that a multiplier of four is reached when both types are weak to the attacking type.
    /// </summary>
    [Fact]
    public void Shared_weakness_quadruples_damage()
    {
        // Arrange
        var chart = TypeChart.ForGame(GameFamily.DiamondPearl);

        // Act
        var matchups = chart.GetMatchupsAgainst([PokemonType.Dragon, PokemonType.Ground]);

        // Assert
        Assert.Equal(4, matchups.Single(matchup => matchup.AttackingType == PokemonType.Ice).Multiplier);
        Assert.Equal(0, matchups.Single(matchup => matchup.AttackingType == PokemonType.Electric).Multiplier);
    }

    /// <summary>
    /// Verifies that Steel resists Ghost and Dark, as it did before Generation VI.
    /// </summary>
    [Fact]
    public void Steel_resists_ghost_and_dark_before_generation_six()
    {
        // Arrange
        var chart = TypeChart.ForGame(GameFamily.Black2White2);

        // Act
        var matchups = chart.GetMatchupsAgainst([PokemonType.Steel]);

        // Assert
        Assert.Equal(0.5, matchups.Single(matchup => matchup.AttackingType == PokemonType.Ghost).Multiplier);
        Assert.Equal(0.5, matchups.Single(matchup => matchup.AttackingType == PokemonType.Dark).Multiplier);
        Assert.Equal(0, matchups.Single(matchup => matchup.AttackingType == PokemonType.Poison).Multiplier);
    }

    /// <summary>
    /// Verifies that the chart lists every type of the supported games once, without Fairy.
    /// </summary>
    [Fact]
    public void Chart_lists_the_seventeen_types_without_fairy()
    {
        // Arrange
        var chart = TypeChart.ForGame(GameFamily.RubySapphireEmerald);

        // Act
        var attackingTypes = chart.GetMatchupsAgainst([PokemonType.Normal]).Select(matchup => matchup.AttackingType).ToArray();

        // Assert
        Assert.Equal(17, attackingTypes.Length);
        Assert.Equal(attackingTypes.Distinct(), attackingTypes);
        Assert.DoesNotContain(PokemonType.Fairy, attackingTypes);
    }

    /// <summary>
    /// Verifies that a type the chart doesn't have is rejected.
    /// </summary>
    [Fact]
    public void Fairy_defender_is_rejected()
    {
        // Arrange
        var chart = TypeChart.ForGame(GameFamily.Black2White2);

        // Act
        var exception = Record.Exception(() => chart.GetMatchupsAgainst([PokemonType.Fairy]));

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }

    /// <summary>
    /// Verifies that the Nintendo 3DS games use the Generation VI chart, with the Fairy type.
    /// </summary>
    /// <param name="game">The Nintendo 3DS game family.</param>
    [Theory]
    [InlineData(GameFamily.XY)]
    [InlineData(GameFamily.OmegaRubyAlphaSapphire)]
    [InlineData(GameFamily.SunMoon)]
    [InlineData(GameFamily.UltraSunUltraMoon)]
    public void Nintendo_3ds_games_use_the_generation_six_chart(GameFamily game)
    {
        // Arrange
        var chart = TypeChart.ForGame(game);

        // Act
        var matchups = chart.GetMatchupsAgainst([PokemonType.Dragon]);

        // Assert
        Assert.Same(TypeChart.ForGeneration(6), chart);
        Assert.Equal(2, matchups.Single(matchup => matchup.AttackingType == PokemonType.Fairy).Multiplier);
    }

    /// <summary>
    /// Verifies that Steel takes regular damage from Ghost and Dark from Generation VI on.
    /// </summary>
    [Fact]
    public void Steel_takes_regular_damage_from_ghost_and_dark_in_generation_six()
    {
        // Arrange
        var chart = TypeChart.ForGeneration(6);

        // Act
        var matchups = chart.GetMatchupsAgainst([PokemonType.Steel]);

        // Assert
        Assert.Equal(1, matchups.Single(matchup => matchup.AttackingType == PokemonType.Ghost).Multiplier);
        Assert.Equal(1, matchups.Single(matchup => matchup.AttackingType == PokemonType.Dark).Multiplier);
        Assert.Equal(0.5, matchups.Single(matchup => matchup.AttackingType == PokemonType.Fairy).Multiplier);
    }

    /// <summary>
    /// Verifies the damage the Fairy type takes in the Generation VI chart.
    /// </summary>
    [Fact]
    public void Fairy_defender_matchups_follow_generation_six()
    {
        // Arrange
        var chart = TypeChart.ForGeneration(6);

        // Act
        var matchups = chart.GetMatchupsAgainst([PokemonType.Fairy]).ToDictionary(matchup => matchup.AttackingType, matchup => matchup.Multiplier);

        // Assert
        Assert.Equal(0, matchups[PokemonType.Dragon]);
        Assert.Equal(2, matchups[PokemonType.Poison]);
        Assert.Equal(2, matchups[PokemonType.Steel]);
        Assert.Equal(0.5, matchups[PokemonType.Fighting]);
        Assert.Equal(0.5, matchups[PokemonType.Bug]);
        Assert.Equal(0.5, matchups[PokemonType.Dark]);
        Assert.Equal(1, matchups[PokemonType.Fairy]);
    }

    /// <summary>
    /// Verifies the damage Fairy attacks deal in the Generation VI chart, as against Dragon and Dark.
    /// </summary>
    [Fact]
    public void Fairy_attacks_follow_generation_six()
    {
        // Arrange
        var chart = TypeChart.ForGeneration(6);

        // Act
        var againstDragonDark = chart.GetMatchupsAgainst([PokemonType.Dragon, PokemonType.Dark]);
        var againstFireSteel = chart.GetMatchupsAgainst([PokemonType.Fire, PokemonType.Steel]);
        var againstPoison = chart.GetMatchupsAgainst([PokemonType.Poison]);

        // Assert
        Assert.Equal(4, againstDragonDark.Single(matchup => matchup.AttackingType == PokemonType.Fairy).Multiplier);
        Assert.Equal(0.25, againstFireSteel.Single(matchup => matchup.AttackingType == PokemonType.Fairy).Multiplier);
        Assert.Equal(0.5, againstPoison.Single(matchup => matchup.AttackingType == PokemonType.Fairy).Multiplier);
        Assert.Equal(2, chart.GetMatchupsAgainst([PokemonType.Fighting]).Single(matchup => matchup.AttackingType == PokemonType.Fairy).Multiplier);
    }

    /// <summary>
    /// Verifies that the Generation VI chart lists the eighteen types once, with Fairy last.
    /// </summary>
    [Fact]
    public void Generation_six_chart_lists_eighteen_types_with_fairy_last()
    {
        // Arrange
        var chart = TypeChart.ForGeneration(6);

        // Act
        var attackingTypes = chart.GetMatchupsAgainst([PokemonType.Normal]).Select(matchup => matchup.AttackingType).ToArray();

        // Assert
        Assert.Equal(Enum.GetValues<PokemonType>(), attackingTypes);
        Assert.Equal(PokemonType.Fairy, attackingTypes[^1]);
    }

    /// <summary>
    /// Verifies that Generation VII uses the Generation VI chart and the DS games keep the earlier one.
    /// </summary>
    [Fact]
    public void Generation_seven_shares_the_generation_six_chart()
    {
        // Arrange
        var generationSix = TypeChart.ForGeneration(6);

        // Act
        var generationSeven = TypeChart.ForGeneration(7);
        var generationFive = TypeChart.ForGeneration(5);

        // Assert
        Assert.Same(generationSix, generationSeven);
        Assert.Same(TypeChart.ForGame(GameFamily.Black2White2), generationFive);
    }

    /// <summary>
    /// Verifies that Red, Blue, and Yellow use the Generation I chart, which has no Steel or Dark types.
    /// </summary>
    /// <param name="game">The Generation I game family.</param>
    [Theory]
    [InlineData(GameFamily.RedBlue)]
    [InlineData(GameFamily.Yellow)]
    public void Game_boy_games_use_the_generation_one_chart(GameFamily game)
    {
        // Arrange
        var chart = TypeChart.ForGame(game);

        // Act
        var attackingTypes = chart.GetMatchupsAgainst([PokemonType.Normal]).Select(matchup => matchup.AttackingType).ToArray();

        // Assert
        Assert.Same(TypeChart.ForGeneration(1), chart);
        Assert.Equal(15, attackingTypes.Length);
        Assert.DoesNotContain(PokemonType.Steel, attackingTypes);
        Assert.DoesNotContain(PokemonType.Dark, attackingTypes);
    }

    /// <summary>
    /// Verifies that Gold, Silver, and Crystal use the Generation II chart, which adds Steel and Dark.
    /// </summary>
    /// <param name="game">The Generation II game family.</param>
    [Theory]
    [InlineData(GameFamily.GoldSilver)]
    [InlineData(GameFamily.Crystal)]
    public void Game_boy_color_games_use_the_generation_two_chart(GameFamily game)
    {
        // Arrange
        var chart = TypeChart.ForGame(game);

        // Act
        var matchups = chart.GetMatchupsAgainst([PokemonType.Psychic]);

        // Assert
        Assert.Same(TypeChart.ForGeneration(2), chart);
        Assert.Equal(2, matchups.Single(matchup => matchup.AttackingType == PokemonType.Ghost).Multiplier);
        Assert.Equal(2, matchups.Single(matchup => matchup.AttackingType == PokemonType.Dark).Multiplier);
    }

    /// <summary>
    /// Verifies the matchups that Generation I has and later generations changed.
    /// </summary>
    [Fact]
    public void Generation_one_matchups_differ_from_generation_two()
    {
        // Arrange
        var chart = TypeChart.ForGeneration(1);

        // Act
        var againstPoison = chart.GetMatchupsAgainst([PokemonType.Poison]);
        var againstBug = chart.GetMatchupsAgainst([PokemonType.Bug]);
        var againstPsychic = chart.GetMatchupsAgainst([PokemonType.Psychic]);
        var againstFire = chart.GetMatchupsAgainst([PokemonType.Fire]);

        // Assert
        Assert.Equal(2, againstPoison.Single(matchup => matchup.AttackingType == PokemonType.Bug).Multiplier);
        Assert.Equal(2, againstBug.Single(matchup => matchup.AttackingType == PokemonType.Poison).Multiplier);
        Assert.Equal(0, againstPsychic.Single(matchup => matchup.AttackingType == PokemonType.Ghost).Multiplier);
        Assert.Equal(1, againstFire.Single(matchup => matchup.AttackingType == PokemonType.Ice).Multiplier);
    }

    /// <summary>
    /// Verifies that the Generation I chart rejects a Steel-type species, because the type didn't exist yet.
    /// </summary>
    [Fact]
    public void Generation_one_rejects_steel_defender()
    {
        // Arrange
        var chart = TypeChart.ForGeneration(1);

        // Act
        var exception = Record.Exception(() => chart.GetMatchupsAgainst([PokemonType.Steel]));

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }

    /// <summary>
    /// Verifies that a generation without a supported chart is rejected.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void Unsupported_generation_is_rejected(int generation)
    {
        // Arrange
        var getChart = () => TypeChart.ForGeneration(generation);

        // Act
        var exception = Record.Exception(getChart);

        // Assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
    }
}
