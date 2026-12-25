using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Tests the species reference data of Gold, Silver, and Crystal.
/// </summary>
public sealed class GenerationTwoSpeciesDataTests
{
    /// <summary>
    /// Verifies that the cartridge's type numbers become types, including the Steel and Dark types new in Generation
    /// II.
    /// </summary>
    [Fact]
    public void Types_include_steel_and_dark()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var steelix = provider.GetTypes(208, GameFamily.GoldSilver);
        var umbreon = provider.GetTypes(197, GameFamily.Crystal);
        var magnemite = provider.GetTypes(81, GameFamily.Crystal);

        // Assert
        Assert.Equal(new SpeciesTypes(PokemonType.Steel, PokemonType.Ground), steelix);
        Assert.Equal(new SpeciesTypes(PokemonType.Dark), umbreon);
        Assert.Equal(new SpeciesTypes(PokemonType.Electric, PokemonType.Steel), magnemite);
    }

    /// <summary>
    /// Verifies that Generation II stats split Special Attack and Special Defense.
    /// </summary>
    [Fact]
    public void Base_stats_have_two_special_stats()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var stats = provider.GetBaseStats(152, GameFamily.Crystal);

        // Assert
        Assert.Equal(new SpeciesBaseStats(45, 49, 65, 49, 65, 45), stats);
    }

    /// <summary>
    /// Verifies that abilities and EV yield are left out, and that gender, friendship, and breeding are shown.
    /// </summary>
    [Fact]
    public void Abilities_and_effort_values_are_left_out()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var abilities = provider.GetAbilities(25, GameFamily.GoldSilver);
        var gender = provider.GetGenderRatio(25, GameFamily.GoldSilver);
        var training = provider.GetTrainingData(25, GameFamily.GoldSilver);
        var breeding = provider.GetBreedingData(25, GameFamily.GoldSilver);

        // Assert
        Assert.Null(abilities);
        Assert.NotNull(gender);
        Assert.NotNull(training);
        Assert.Null(training.EffortValueYield);
        Assert.Equal(190, training.CatchRate);
        Assert.Equal(70, training.BaseFriendship);
        Assert.Equal(new SpeciesEggGroups(EggGroup.Fairy, EggGroup.Field), breeding?.EggGroups);
        Assert.Equal(2560, breeding?.HatchSteps);
    }

    /// <summary>
    /// Verifies that Crystal lists its move tutors, that Gold and Silver have none, and that Generation II numbers its
    /// own machines.
    /// </summary>
    [Fact]
    public void Crystal_has_move_tutors()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var crystal = provider.GetLearnset(25, GameFamily.Crystal, "en")!;
        var goldSilver = provider.GetLearnset(25, GameFamily.GoldSilver, "en")!;
        var pichu = provider.GetLearnset(172, GameFamily.GoldSilver, "en")!;

        // Assert
        Assert.Contains(crystal.Tutor!, move => move.Name == "Thunderbolt");
        Assert.Empty(goldSilver.Tutor!);
        Assert.Contains(goldSilver.Machines!, move => move.Name == "Thunder" && move.Machine == "TM25");
        Assert.DoesNotContain(goldSilver.Machines!, move => move.Name == "Thunderbolt");
        Assert.Contains(goldSilver.Machines!, move => move.Name == "Flash" && move.Machine == "HM05");
        Assert.NotEmpty(pichu.Egg!);
    }

    /// <summary>
    /// Verifies that Generation II evolutions keep their friendship, time-of-day, held-item, and stat methods.
    /// </summary>
    [Fact]
    public void Evolutions_keep_generation_two_methods()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var eevee = provider.GetEvolutionChain(133, GameFamily.GoldSilver, "en")!;
        var tyrogue = provider.GetEvolutionChain(236, GameFamily.Crystal, "en")!;
        var slowpoke = provider.GetEvolutionChain(79, GameFamily.Crystal, "en")!;
        var marill = provider.GetEvolutionChain(183, GameFamily.Crystal, "en")!;

        // Assert
        Assert.Equal([133, 134, 135, 136, 196, 197], eevee.Stages.Select(stage => stage.SpeciesId).Order());
        Assert.Equal(EvolutionTrigger.FriendshipDay, eevee.Stages.Single(stage => stage.SpeciesId == 196).Conditions.Single().Trigger);
        Assert.Equal(EvolutionTrigger.FriendshipNight, eevee.Stages.Single(stage => stage.SpeciesId == 197).Conditions.Single().Trigger);
        Assert.Equal(EvolutionTrigger.LevelAttackHigher, tyrogue.Stages.Single(stage => stage.SpeciesId == 106).Conditions.Single().Trigger);
        Assert.Contains(slowpoke.Stages, stage => stage.SpeciesId == 199
            && stage.Conditions.Single() == new EvolutionCondition(EvolutionTrigger.TradeHoldingItem, ItemName: "King's Rock", ItemId: 82));
        Assert.Equal([183, 184], marill.Stages.Select(stage => stage.SpeciesId));
    }

    /// <summary>
    /// Verifies the places of trades, roaming Pokémon, and phone-call swarms.
    /// </summary>
    [Fact]
    public void Trades_roaming_pokemon_and_swarms_have_their_places()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var machop = provider.GetLocations(66, GameFamily.GoldSilver, "en")!;
        var raikou = provider.GetLocations(243, GameFamily.Crystal, "en")!;
        var qwilfish = provider.GetLocations(211, GameFamily.GoldSilver, "en")!;

        // Assert
        Assert.Contains(machop, location => location.AreaName == "Goldenrod City" && location.Method == EncounterMethod.Trade);
        Assert.Equal(["Burned Tower"], raikou.Select(location => location.AreaName));
        Assert.Contains(qwilfish, location => location.AreaName == "Route 32" && location.Method == EncounterMethod.Swarm);
        Assert.All(machop.Concat(raikou), location => Assert.NotEqual("(Can't Tell)", location.AreaName));
    }

    /// <summary>
    /// Verifies that an encounter only one of Gold and Silver has names that game.
    /// </summary>
    [Fact]
    public void Version_exclusive_encounters_name_gold_or_silver()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var teddiursa = provider.GetLocations(216, GameFamily.GoldSilver, "en")!;
        var phanpy = provider.GetLocations(231, GameFamily.GoldSilver, "en")!;

        // Assert
        Assert.NotEmpty(teddiursa);
        Assert.All(teddiursa, location => Assert.Equal(["Gold"], location.VersionNames));
        Assert.NotEmpty(phanpy);
        Assert.All(phanpy, location => Assert.Equal(["Silver"], location.VersionNames));
    }
}
