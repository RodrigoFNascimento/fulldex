using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Tests the PKHeX-backed species game data provider.
/// </summary>
public sealed class PkhexSpeciesGameDataProviderTests
{
    /// <summary>
    /// Verifies that a Generation V game returns that generation's stats, before later games changed them.
    /// </summary>
    [Fact]
    public void Returns_generation_five_stats_for_unova_save()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var stats = provider.GetBaseStats(25, GameFamily.Black2White2);

        // Assert
        Assert.Equal(new SpeciesBaseStats(35, 55, 30, 50, 40, 90), stats);
        Assert.Equal(300, stats?.Total);
    }

    /// <summary>
    /// Verifies that a species the game doesn't have returns no stats.
    /// </summary>
    [Fact]
    public void Returns_null_for_species_outside_the_game()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var stats = provider.GetBaseStats(494, GameFamily.RubySapphireEmerald);

        // Assert
        Assert.Null(stats);
    }

    /// <summary>
    /// Verifies that stats are left out when the games of a family disagree, as for Deoxys in FireRed and LeafGreen.
    /// </summary>
    [Fact]
    public void Returns_null_when_games_sharing_the_pokedex_disagree()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var stats = provider.GetBaseStats(386, GameFamily.FireRedLeafGreen);

        // Assert
        Assert.Null(stats);
    }

    /// <summary>
    /// Verifies that stats are returned when the games of a family agree.
    /// </summary>
    [Fact]
    public void Returns_stats_when_games_sharing_the_pokedex_agree()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var stats = provider.GetBaseStats(1, GameFamily.FireRedLeafGreen);

        // Assert
        Assert.Equal(new SpeciesBaseStats(45, 49, 49, 65, 65, 45), stats);
    }

    /// <summary>
    /// Verifies that a dual-type species returns both types, primary type first.
    /// </summary>
    [Fact]
    public void Returns_both_types_of_dual_type_species()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var types = provider.GetTypes(1, GameFamily.FireRedLeafGreen);

        // Assert
        Assert.Equal(new SpeciesTypes(PokemonType.Grass, PokemonType.Poison), types);
    }

    /// <summary>
    /// Verifies that a single-type species returns no secondary type.
    /// </summary>
    [Fact]
    public void Returns_single_type_without_secondary_type()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var types = provider.GetTypes(25, GameFamily.BlackWhite);

        // Assert
        Assert.Equal(new SpeciesTypes(PokemonType.Electric), types);
    }

    /// <summary>
    /// Verifies that types come from the save's generation, before the Fairy type was added.
    /// </summary>
    [Fact]
    public void Returns_types_of_the_save_generation()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var types = provider.GetTypes(35, GameFamily.Black2White2);

        // Assert
        Assert.Equal(new SpeciesTypes(PokemonType.Normal), types);
    }

    /// <summary>
    /// Verifies that X and Y types include the Fairy type the generation added.
    /// </summary>
    [Fact]
    public void Returns_fairy_type_in_x_and_y()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var clefairy = provider.GetTypes(35, GameFamily.XY);
        var sylveon = provider.GetTypes(700, GameFamily.XY);

        // Assert
        Assert.Equal(new SpeciesTypes(PokemonType.Fairy), clefairy);
        Assert.Equal(new SpeciesTypes(PokemonType.Fairy), sylveon);
    }

    /// <summary>
    /// Verifies that X and Y return the hidden ability.
    /// </summary>
    [Fact]
    public void Returns_hidden_ability_in_x_and_y()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var abilities = provider.GetAbilities(650, GameFamily.XY);

        // Assert
        Assert.Equal(new SpeciesAbilities([65], 171), abilities);
    }

    /// <summary>
    /// Verifies that ability names come from the bundled text of the requested language.
    /// </summary>
    [Theory]
    [InlineData("en", "Static")]
    [InlineData("es", "Elec. Estática")]
    public void Names_abilities_in_the_requested_language(string languageCode, string expected)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var name = provider.GetAbilityName(9, languageCode);

        // Assert
        Assert.Equal(expected, name);
    }

    /// <summary>
    /// Verifies that an identifier without an ability has no name.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(10_000)]
    public void Unknown_ability_has_no_name(int abilityId)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var name = provider.GetAbilityName(abilityId, "en");

        // Assert
        Assert.Null(name);
    }

    /// <summary>
    /// Verifies that the Alola games use the Alolan form of the species native to Alola, and only those games do.
    /// </summary>
    [Fact]
    public void Sun_and_moon_use_alolan_forms()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var alolan = Enumerable.Range(1, 802).Where(species => provider.GetRegionalForm(species, GameFamily.SunMoon) is not null).ToArray();
        var ultraAlolan = Enumerable.Range(1, 807).Where(species => provider.GetRegionalForm(species, GameFamily.UltraSunUltraMoon) is not null).ToArray();
        var xyRattata = provider.GetRegionalForm(19, GameFamily.XY);

        // Assert
        Assert.Equal([19, 20, 26, 27, 28, 37, 38, 50, 51, 52, 53, 74, 75, 76, 88, 89, 103, 105], alolan);
        Assert.Equal(alolan, ultraAlolan);
        Assert.All(alolan, species => Assert.Equal(RegionalForm.Alolan, provider.GetRegionalForm(species, GameFamily.SunMoon)));
        Assert.Null(xyRattata);
    }

    /// <summary>
    /// Verifies that the Sun and Moon data of an Alolan species is the Alolan form's.
    /// </summary>
    [Fact]
    public void Sun_and_moon_data_is_the_alolan_forms()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var rattata = provider.GetTypes(19, GameFamily.SunMoon);
        var vulpix = provider.GetAbilities(37, GameFamily.SunMoon);
        var xyVulpix = provider.GetTypes(37, GameFamily.XY);

        // Assert
        Assert.Equal(new SpeciesTypes(PokemonType.Dark, PokemonType.Normal), rattata);
        Assert.Equal(new SpeciesAbilities([81], 117), vulpix);
        Assert.Equal(new SpeciesTypes(PokemonType.Fire), xyVulpix);
    }

    /// <summary>
    /// Verifies that types are returned for Deoxys when the games of a family agree on them.
    /// </summary>
    [Fact]
    public void Returns_types_when_only_stats_disagree()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var types = provider.GetTypes(386, GameFamily.FireRedLeafGreen);

        // Assert
        Assert.Equal(new SpeciesTypes(PokemonType.Psychic), types);
    }

    /// <summary>
    /// Verifies that a Generation V game returns the hidden ability.
    /// </summary>
    [Fact]
    public void Returns_hidden_ability_in_generation_five()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var abilities = provider.GetAbilities(1, GameFamily.BlackWhite);

        // Assert
        Assert.Equal(new SpeciesAbilities([65], 34), abilities);
    }

    /// <summary>
    /// Verifies that a Generation IV game has no hidden ability and lists two regular abilities once each.
    /// </summary>
    [Fact]
    public void Returns_regular_abilities_without_hidden_ability_before_generation_five()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var abilities = provider.GetAbilities(25, GameFamily.Platinum);
        var singleAbility = provider.GetAbilities(1, GameFamily.Platinum);

        // Assert
        Assert.Equal(new SpeciesAbilities([9], null), abilities);
        Assert.Equal(new SpeciesAbilities([65], null), singleAbility);
    }

    /// <summary>
    /// Verifies that the catching and training values come from the save's game.
    /// </summary>
    [Fact]
    public void Returns_training_data_of_the_game()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var data = provider.GetTrainingData(1, GameFamily.DiamondPearl);

        // Assert
        Assert.Equal(
            new SpeciesTrainingData(45, new EffortValueYield(0, 0, 0, 1, 0, 0), 64, LevelingRate.MediumSlow, 70),
            data);
    }

    /// <summary>
    /// Verifies that training values are returned for Deoxys in FireRed and LeafGreen, where only its base stats
    /// disagree.
    /// </summary>
    [Fact]
    public void Returns_training_data_when_only_stats_disagree()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var data = provider.GetTrainingData(386, GameFamily.FireRedLeafGreen);

        // Assert
        Assert.Equal(
            new SpeciesTrainingData(3, new EffortValueYield(0, 1, 0, 1, 0, 1), 215, LevelingRate.Slow, 0),
            data);
    }

    /// <summary>
    /// Verifies that a species the game doesn't have has no training data.
    /// </summary>
    [Fact]
    public void Returns_no_training_data_for_species_outside_the_game()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var data = provider.GetTrainingData(494, GameFamily.RubySapphireEmerald);

        // Assert
        Assert.Null(data);
    }

    /// <summary>
    /// Verifies that the gender ratio comes from the game's value.
    /// </summary>
    [Fact]
    public void Returns_gender_ratio_of_the_game()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var starter = provider.GetGenderRatio(1, GameFamily.HeartGoldSoulSilver);
        var genderless = provider.GetGenderRatio(81, GameFamily.HeartGoldSoulSilver);

        // Assert
        Assert.Equal(new GenderRatio(0.125m), starter);
        Assert.Equal(GenderRatio.Genderless, genderless);
    }

    /// <summary>
    /// Verifies that the hatch time uses the step count of the save's generation.
    /// </summary>
    [Theory]
    [InlineData(GameFamily.RubySapphireEmerald, 5120)]
    [InlineData(GameFamily.Platinum, 5100)]
    [InlineData(GameFamily.BlackWhite, 5140)]
    [InlineData(GameFamily.XY, 5140)]
    [InlineData(GameFamily.OmegaRubyAlphaSapphire, 5140)]
    [InlineData(GameFamily.SunMoon, 5140)]
    [InlineData(GameFamily.UltraSunUltraMoon, 5140)]
    public void Hatch_steps_follow_the_generation(GameFamily game, int expectedSteps)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var data = provider.GetBreedingData(1, game);

        // Assert
        Assert.Equal(new SpeciesBreedingData(new SpeciesEggGroups(EggGroup.Monster, EggGroup.Grass), expectedSteps), data);
    }

    /// <summary>
    /// Verifies that a species in one egg group has no second group.
    /// </summary>
    [Fact]
    public void Returns_single_egg_group_without_second_group()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var data = provider.GetBreedingData(150, GameFamily.FireRedLeafGreen);

        // Assert
        Assert.Equal(new SpeciesEggGroups(EggGroup.Undiscovered), data?.EggGroups);
    }

    /// <summary>
    /// Verifies that an invalid species identifier has no stats.
    /// </summary>
    [Fact]
    public void Returns_null_for_invalid_species_identifier()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var stats = provider.GetBaseStats(0, GameFamily.DiamondPearl);

        // Assert
        Assert.Null(stats);
    }
}
