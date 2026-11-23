using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests;

/// <summary>
/// Tests the evolution families built from the PKHeX.Core evolution tables.
/// </summary>
public sealed class PkhexEvolutionChainTests
{
    /// <summary>Verifies that a later stage returns the whole family from the first stage, with level methods.</summary>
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

    /// <summary>Verifies that item names use the requested language and the generation's item numbering.</summary>
    [Theory]
    [InlineData(GameFamily.RubySapphireEmerald, "en", "Thunder Stone")]
    [InlineData(GameFamily.Black2White2, "es", "Piedra Trueno")]
    public void Item_names_follow_language_and_generation(GameFamily game, string language, string expected)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var chain = provider.GetEvolutionChain(25, game, language);

        // Assert
        var raichu = Assert.Single(chain!.Stages, stage => stage.SpeciesId == 26);
        Assert.Equal([new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: expected)], raichu.Conditions);
    }

    /// <summary>Verifies that Eevee's branches are limited to the save's generation and listed in species order.</summary>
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

    /// <summary>Verifies that methods the save's game can't perform are left out with the species they reach.</summary>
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

    /// <summary>Verifies that a stage reached in two ways lists both conditions.</summary>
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

    /// <summary>Verifies that species-specific conditions name the other species.</summary>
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

    /// <summary>Verifies that a species that doesn't evolve has one stage, and a species outside the game has none.</summary>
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
