using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Tests the species reference data of Red, Blue, and Yellow.
/// </summary>
public sealed class GenerationOneSpeciesDataTests
{
    /// <summary>
    /// Verifies that Generation I stats have one Special stat, which the total counts once.
    /// </summary>
    [Fact]
    public void Base_stats_have_a_single_special_stat()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var stats = provider.GetBaseStats(150, GameFamily.RedBlue);

        // Assert
        Assert.Equal(new SpeciesBaseStats(106, 110, 90, 154, 154, 130, HasSingleSpecial: true), stats);
        Assert.Equal(590, stats?.Total);
    }

    /// <summary>
    /// Verifies that the cartridge's type numbers become types, with Generation I types such as pure Electric
    /// Magnemite.
    /// </summary>
    [Fact]
    public void Types_use_the_generation_one_types()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var charmander = provider.GetTypes(4, GameFamily.RedBlue);
        var gengar = provider.GetTypes(94, GameFamily.Yellow);
        var magnemite = provider.GetTypes(81, GameFamily.RedBlue);

        // Assert
        Assert.Equal(new SpeciesTypes(PokemonType.Fire), charmander);
        Assert.Equal(new SpeciesTypes(PokemonType.Ghost, PokemonType.Poison), gengar);
        Assert.Equal(new SpeciesTypes(PokemonType.Electric), magnemite);
    }

    /// <summary>
    /// Verifies that the data Generation I games don't have is left out instead of showing placeholder values.
    /// </summary>
    [Fact]
    public void Data_the_games_do_not_have_is_left_out()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var abilities = provider.GetAbilities(25, GameFamily.RedBlue);
        var gender = provider.GetGenderRatio(25, GameFamily.RedBlue);
        var breeding = provider.GetBreedingData(25, GameFamily.RedBlue);
        var training = provider.GetTrainingData(25, GameFamily.RedBlue);

        // Assert
        Assert.Null(abilities);
        Assert.Null(gender);
        Assert.Null(breeding);
        Assert.NotNull(training);
        Assert.Equal(190, training.CatchRate);
        Assert.Null(training.EffortValueYield);
        Assert.Null(training.BaseFriendship);
    }

    /// <summary>
    /// Verifies that Yellow reads its own table, in which Pikachu is harder to catch than in Red and Blue.
    /// </summary>
    [Fact]
    public void Yellow_reads_its_own_table()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var yellow = provider.GetTrainingData(25, GameFamily.Yellow);

        // Assert
        Assert.Equal(163, yellow?.CatchRate);
    }

    /// <summary>
    /// Verifies that Generation I learnsets number their machines from TM01 to TM50 and HM01 to HM05.
    /// </summary>
    [Fact]
    public void Learnsets_number_generation_one_machines()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var learnset = provider.GetLearnset(25, GameFamily.RedBlue, "en")!;
        var yellow = provider.GetLearnset(25, GameFamily.Yellow, "en")!;

        // Assert
        Assert.Contains(learnset.Machines!, move => move.Name == "Thunderbolt" && move.Machine == "TM24");
        Assert.Contains(learnset.Machines!, move => move.Name == "Flash" && move.Machine == "HM05");
        Assert.DoesNotContain(learnset.LevelUp!, move => move.Name == "Thunderbolt");
        Assert.Contains(yellow.LevelUp!, move => move.Name == "Thunderbolt" && move.Level == 26);
        Assert.Empty(learnset.Egg!);
        Assert.Empty(learnset.Tutor!);
    }

    /// <summary>
    /// Verifies that Generation I evolutions have only that generation's species and methods.
    /// </summary>
    [Fact]
    public void Evolutions_have_only_generation_one_species()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var eevee = provider.GetEvolutionChain(133, GameFamily.RedBlue, "en")!;
        var pikachu = provider.GetEvolutionChain(25, GameFamily.Yellow, "en")!;

        // Assert
        Assert.Equal([133, 134, 135, 136], eevee.Stages.Select(stage => stage.SpeciesId).Order());
        Assert.Contains(eevee.Stages, stage => stage.SpeciesId == 136
            && stage.Conditions.Single() == new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: "Fire Stone", ItemId: 32));
        Assert.Equal([25, 26], pikachu.Stages.Select(stage => stage.SpeciesId));
    }

    /// <summary>
    /// Verifies that gifts, one-time encounters, and trades list the place where the game gives them.
    /// </summary>
    [Fact]
    public void Gifts_one_time_encounters_and_trades_have_their_places()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var snorlax = provider.GetLocations(143, GameFamily.RedBlue, "en")!;
        var mrMime = provider.GetLocations(122, GameFamily.Yellow, "en")!;
        var bulbasaur = provider.GetLocations(1, GameFamily.RedBlue, "en")!;

        // Assert
        Assert.Equal(["Route 12", "Route 16"], snorlax.Where(location => location.Method == EncounterMethod.Special).Select(location => location.AreaName));
        Assert.Contains(mrMime, location => location.AreaName == "Route 2" && location.Method == EncounterMethod.Trade);
        Assert.Equal(["Pallet Town"], bulbasaur.Select(location => location.AreaName));
        Assert.All(snorlax.Concat(mrMime), location => Assert.NotEqual(0, location.LocationId));
    }

    /// <summary>
    /// Verifies that an encounter only one of Red and Blue has names that game, without the Japanese Green label.
    /// </summary>
    [Fact]
    public void Version_exclusive_encounters_name_red_or_blue()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var ekans = provider.GetLocations(23, GameFamily.RedBlue, "en")!;
        var sandshrew = provider.GetLocations(27, GameFamily.RedBlue, "en")!;

        // Assert
        Assert.NotEmpty(ekans);
        Assert.All(ekans, location => Assert.Equal(["Red"], location.VersionNames));
        Assert.NotEmpty(sandshrew);
        Assert.All(sandshrew, location => Assert.Equal(["Blue"], location.VersionNames));
    }
}
