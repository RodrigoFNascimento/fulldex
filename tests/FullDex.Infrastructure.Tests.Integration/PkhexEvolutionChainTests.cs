using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Tests the evolution families built from the PKHeX.Core evolution tables.
/// </summary>
public sealed class PkhexEvolutionChainTests
{
    /// <summary>
    /// Verifies that a later stage returns the whole family from the first stage, with level methods.
    /// </summary>
    [Fact]
    public void Later_stage_returns_family_from_first_stage()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var chain = provider.GetEvolutionChain(3, GameFamily.FireRedLeafGreen, "en");

        // Assert
        Assert.NotNull(chain);
        Assert.Equal([(1, 0), (2, 1), (3, 2)], chain.Stages.Select(stage => (stage.SpeciesId, stage.Depth)));
        Assert.Empty(chain.Stages[0].Conditions);
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.Level, 16)], chain.Stages[1].Conditions);
    }

    /// <summary>
    /// Verifies that item names use the requested language and the generation's item numbering.
    /// </summary>
    [Theory]
    [InlineData(GameFamily.RubySapphireEmerald, "en", "Thunder Stone", 96)]
    [InlineData(GameFamily.Black2White2, "es", "Piedra Trueno", 83)]
    public void Item_names_follow_language_and_generation(GameFamily game, string language, string expected, int expectedId)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var chain = provider.GetEvolutionChain(25, game, language);

        // Assert
        var raichu = Assert.Single(chain!.Stages, stage => stage.SpeciesId == 26);
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: expected, ItemId: expectedId)], raichu.Conditions);
    }

    /// <summary>
    /// Verifies that item identifiers follow the save's game, so Gold, Silver, and Crystal, which read the Generation III
    /// table, number the Metal Coat as their bags do.
    /// </summary>
    [Theory]
    [InlineData(GameFamily.Crystal, 143)]
    [InlineData(GameFamily.FireRedLeafGreen, 199)]
    [InlineData(GameFamily.HeartGoldSoulSilver, 233)]
    public void Item_identifiers_follow_the_save_game(GameFamily game, int expectedId)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var chain = provider.GetEvolutionChain(95, game, "en");

        // Assert
        var steelix = Assert.Single(chain!.Stages, stage => stage.SpeciesId == 208);
        var condition = Assert.Single(steelix.Conditions);
        Assert.Equal(EvolutionTrigger.TradeHoldingItem, condition.Trigger);
        Assert.Equal(expectedId, condition.ItemId);
    }

    /// <summary>
    /// Verifies that Eevee's branches are limited to the save's generation and listed in species order.
    /// </summary>
    [Fact]
    public void Branches_are_limited_to_the_generation()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var generationThree = provider.GetEvolutionChain(133, GameFamily.RubySapphireEmerald, "en");
        var platinum = provider.GetEvolutionChain(133, GameFamily.Platinum, "en");

        // Assert
        Assert.Equal([133, 134, 135, 136, 196, 197], generationThree!.Stages.Select(stage => stage.SpeciesId));
        Assert.Equal([133, 134, 135, 136, 196, 197, 470, 471], platinum!.Stages.Select(stage => stage.SpeciesId));
    }

    /// <summary>
    /// Verifies that methods the save's game can't perform are left out with the species they reach.
    /// </summary>
    [Fact]
    public void Methods_the_game_lacks_are_left_out()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var heartGoldEevee = provider.GetEvolutionChain(133, GameFamily.HeartGoldSoulSilver, "en");
        var heartGoldMagnemite = provider.GetEvolutionChain(81, GameFamily.HeartGoldSoulSilver, "en");
        var fireRedFeebas = provider.GetEvolutionChain(349, GameFamily.FireRedLeafGreen, "en");

        // Assert
        Assert.DoesNotContain(heartGoldEevee!.Stages, stage => stage.SpeciesId is 470 or 471);
        Assert.DoesNotContain(heartGoldMagnemite!.Stages, stage => stage.SpeciesId == 462);
        Assert.Equal([349], fireRedFeebas!.Stages.Select(stage => stage.SpeciesId));
    }

    /// <summary>
    /// Verifies that a stage reached in two ways lists both conditions.
    /// </summary>
    [Fact]
    public void Stage_reached_in_two_ways_lists_both_conditions()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var chain = provider.GetEvolutionChain(349, GameFamily.BlackWhite, "en");

        // Assert
        var milotic = Assert.Single(chain!.Stages, stage => stage.SpeciesId == 350);
        Assert.Equal(
            [EvolutionTrigger.TradeHoldingItem, EvolutionTrigger.Beauty],
            milotic.Conditions.Select(condition => condition.Trigger));
    }

    /// <summary>
    /// Verifies that species-specific conditions name the other species.
    /// </summary>
    [Fact]
    public void Species_conditions_name_the_other_species()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var karrablast = provider.GetEvolutionChain(588, GameFamily.BlackWhite, "en");
        var mantyke = provider.GetEvolutionChain(458, GameFamily.BlackWhite, "en");

        // Assert
        Assert.Equal(new EvolutionCondition(EvolutionTrigger.TradeForSpecies, OtherSpeciesId: 616), karrablast!.Stages[1].Conditions.Single());
        Assert.Equal(new EvolutionCondition(EvolutionTrigger.LevelWithPartySpecies, OtherSpeciesId: 223), mantyke!.Stages[1].Conditions.Single());
    }

    /// <summary>
    /// Verifies the evolution methods Generation VI added, as X and Y define them.
    /// </summary>
    /// <param name="speciesId">The species that evolves.</param>
    /// <param name="evolutionId">The species it evolves into.</param>
    /// <param name="trigger">The expected trigger.</param>
    /// <param name="level">The expected minimum level, or 0 for none.</param>
    [Theory]
    [InlineData(674, 675, EvolutionTrigger.LevelWithDarkTypeInParty, 32)]
    [InlineData(686, 687, EvolutionTrigger.LevelUpsideDown, 30)]
    [InlineData(705, 706, EvolutionTrigger.LevelInRain, 50)]
    [InlineData(696, 697, EvolutionTrigger.LevelDay, 39)]
    [InlineData(698, 699, EvolutionTrigger.LevelNight, 39)]
    public void Generation_six_methods_follow_x_and_y(int speciesId, int evolutionId, EvolutionTrigger trigger, int level)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var chain = provider.GetEvolutionChain(speciesId, GameFamily.XY, "en");

        // Assert
        var evolution = Assert.Single(chain!.Stages, stage => stage.SpeciesId == evolutionId);
        Assert.Equal([new EvolutionCondition(trigger, level)], evolution.Conditions);
    }

    /// <summary>
    /// Verifies that Sylveon needs affection and a Fairy-type move, and that Eevee has every X and Y branch.
    /// </summary>
    [Fact]
    public void Sylveon_needs_affection_and_a_fairy_move()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var chain = provider.GetEvolutionChain(133, GameFamily.XY, "en");

        // Assert
        Assert.Equal([133, 134, 135, 136, 196, 197, 470, 471, 700], chain!.Stages.Select(stage => stage.SpeciesId));
        var sylveon = chain.Stages.Single(stage => stage.SpeciesId == 700);
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.AffectionKnowingMoveType, MoveType: PokemonType.Fairy)], sylveon.Conditions);
    }

    /// <summary>
    /// Verifies that both of Espurr's evolution methods are listed, by gender.
    /// </summary>
    [Fact]
    public void Espurr_evolves_by_gender()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var chain = provider.GetEvolutionChain(677, GameFamily.XY, "en");

        // Assert
        var meowstic = Assert.Single(chain!.Stages, stage => stage.SpeciesId == 678);
        Assert.Equal(
            [new EvolutionCondition(EvolutionTrigger.LevelMale, 25), new EvolutionCondition(EvolutionTrigger.LevelFemale, 25)],
            meowstic.Conditions);
    }

    /// <summary>
    /// Verifies that Cosmoem and Rockruff evolve as the save's game of the pair defines.
    /// </summary>
    /// <param name="saveGame">The Sun, Moon, Ultra Sun, or Ultra Moon game that created the save.</param>
    /// <param name="legendaryId">The species Cosmoem evolves into in that game.</param>
    /// <param name="rockruffTrigger">The time Rockruff evolves at in that game.</param>
    [Theory]
    [InlineData(SaveGame.Sun, 791, EvolutionTrigger.LevelDay)]
    [InlineData(SaveGame.Moon, 792, EvolutionTrigger.LevelNight)]
    [InlineData(SaveGame.UltraSun, 791, EvolutionTrigger.LevelDay)]
    [InlineData(SaveGame.UltraMoon, 792, EvolutionTrigger.LevelNight)]
    public void Alola_evolutions_follow_the_save_game(SaveGame saveGame, int legendaryId, EvolutionTrigger rockruffTrigger)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();
        var game = saveGame is SaveGame.Sun or SaveGame.Moon ? GameFamily.SunMoon : GameFamily.UltraSunUltraMoon;

        // Act
        var cosmog = provider.GetEvolutionChain(789, game, "en", saveGame);
        var rockruff = provider.GetEvolutionChain(744, game, "en", saveGame);

        // Assert
        Assert.Equal([789, 790, legendaryId], cosmog!.Stages.Select(stage => stage.SpeciesId));
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.Level, 53)], cosmog.Stages[2].Conditions);
        Assert.Equal([new EvolutionCondition(rockruffTrigger, 25)], rockruff!.Stages[1].Conditions);
    }

    /// <summary>
    /// Verifies that Alolan forms evolve as Sun and Moon define them, without Ultra Space's regular forms.
    /// </summary>
    [Fact]
    public void Alolan_forms_evolve_as_sun_and_moon_define()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var meowth = provider.GetEvolutionChain(52, GameFamily.SunMoon, "en", SaveGame.Sun);
        var cubone = provider.GetEvolutionChain(104, GameFamily.SunMoon, "en", SaveGame.Sun);
        var pikachu = provider.GetEvolutionChain(25, GameFamily.SunMoon, "en", SaveGame.Sun);
        var vulpix = provider.GetEvolutionChain(38, GameFamily.SunMoon, "en", SaveGame.Sun);

        // Assert
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.Friendship)], meowth!.Stages[1].Conditions);
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.LevelNight, 28)], cubone!.Stages[1].Conditions);
        var raichu = Assert.Single(pikachu!.Stages, stage => stage.SpeciesId == 26);
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: "Thunder Stone", ItemId: 83)], raichu.Conditions);
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: "Ice Stone", ItemId: 849)], vulpix!.Stages[1].Conditions);
    }

    /// <summary>
    /// Verifies that Ultra Space's evolutions into regular forms are left out of Ultra Sun and Ultra Moon.
    /// </summary>
    [Fact]
    public void Ultra_space_evolutions_into_regular_forms_are_left_out()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var cubone = provider.GetEvolutionChain(104, GameFamily.UltraSunUltraMoon, "en", SaveGame.UltraMoon);

        // Assert
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.LevelNight, 28)], cubone!.Stages[1].Conditions);
    }

    /// <summary>
    /// Verifies the methods Sun and Moon add or change: Mount Lanakila, and rain without the Generation VI fix.
    /// </summary>
    [Fact]
    public void Sun_and_moon_methods_have_their_conditions()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var crabrawler = provider.GetEvolutionChain(739, GameFamily.SunMoon, "en", SaveGame.Moon);
        var goomy = provider.GetEvolutionChain(704, GameFamily.SunMoon, "en", SaveGame.Moon);

        // Assert
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.LevelAtMountLanakila)], crabrawler!.Stages[1].Conditions);
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.LevelInRain, 50)], goomy!.Stages[2].Conditions);
    }

    /// <summary>
    /// Verifies that a species that doesn't evolve has one stage, and a species outside the game has none.
    /// </summary>
    [Fact]
    public void Single_stage_and_missing_species()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var tauros = provider.GetEvolutionChain(128, GameFamily.FireRedLeafGreen, "en");
        var outside = provider.GetEvolutionChain(494, GameFamily.RubySapphireEmerald, "en");

        // Assert
        Assert.Equal([128], tauros!.Stages.Select(stage => stage.SpeciesId));
        Assert.Null(outside);
    }
}
