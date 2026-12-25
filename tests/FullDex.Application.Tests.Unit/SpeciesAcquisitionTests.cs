using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Application.Tests.Unit;

/// <summary>
/// Tests how the species index works out the way to get each species in the save's game.
/// </summary>
public sealed class SpeciesAcquisitionTests
{
    private const int Pikachu = 25;
    private const int Raichu = 26;
    private const int Ekans = 23;
    private const int Abra = 63;
    private const int Kadabra = 64;
    private const int Alakazam = 65;
    private const int Magnemite = 81;
    private const int Magneton = 82;
    private const int Ditto = 132;
    private const int Mew = 151;
    private const int Pichu = 172;
    private const int Bidoof = 399;
    private const int Route4 = 4;

    private static readonly EvolutionChain AbraFamily = new(
    [
        new EvolutionStage(Abra, 0, []),
        new EvolutionStage(Kadabra, 1, [new EvolutionCondition(EvolutionTrigger.Level, 16)]),
        new EvolutionStage(Alakazam, 2, [new EvolutionCondition(EvolutionTrigger.Trade)])
    ]);

    private static readonly EvolutionChain PikachuFamily = new(
    [
        new EvolutionStage(Pichu, 0, []),
        new EvolutionStage(Pikachu, 1, [new EvolutionCondition(EvolutionTrigger.Friendship)]),
        new EvolutionStage(Raichu, 2, [new EvolutionCondition(EvolutionTrigger.UseItem, ItemName: "Thunder Stone")])
    ]);

    private static readonly EvolutionChain MagnemiteFamily = new(
    [
        new EvolutionStage(Magnemite, 0, []),
        new EvolutionStage(Magneton, 1, [new EvolutionCondition(EvolutionTrigger.Level, 30)])
    ]);

    /// <summary>
    /// Verifies that a species found in an area of the save's game is obtainable in the wild.
    /// </summary>
    [Fact]
    public void A_species_found_in_the_wild_is_obtainable()
    {
        // Arrange
        var provider = CreateProvider();
        provider.GetLocations(Abra, GameFamily.Platinum, "en", null).Returns([CreateLocation(EncounterMethod.Walking)]);

        // Act
        var index = Build(provider, GameFamily.Platinum, [Abra]);

        // Assert
        var acquisition = index.GetAcquisition(Abra);
        Assert.NotNull(acquisition);
        Assert.True(acquisition.IsObtainable);
        Assert.Equal([SpeciesSource.Wild], acquisition.Sources);
        Assert.Empty(acquisition.OnlyIn);
    }

    /// <summary>
    /// Verifies that gifts and in-game trades are their own sources.
    /// </summary>
    [Fact]
    public void Gifts_and_in_game_trades_are_their_own_sources()
    {
        // Arrange
        var provider = CreateProvider();
        provider.GetLocations(Abra, GameFamily.Platinum, "en", null).Returns(
        [
            CreateLocation(EncounterMethod.Trade),
            CreateLocation(EncounterMethod.Special)
        ]);

        // Act
        var index = Build(provider, GameFamily.Platinum, [Abra]);

        // Assert
        Assert.Equal([SpeciesSource.Gift, SpeciesSource.InGameTrade], index.GetAcquisition(Abra)?.Sources);
    }

    /// <summary>
    /// Verifies that later stages of an obtainable species evolve from it, by trade when the method is a trade.
    /// </summary>
    [Fact]
    public void Later_stages_evolve_from_an_obtainable_species()
    {
        // Arrange
        var provider = CreateProvider();
        provider.GetLocations(Abra, GameFamily.Platinum, "en", null).Returns([CreateLocation(EncounterMethod.Walking)]);
        provider.GetEvolutionChain(Arg.Is<int>(speciesId => speciesId >= Abra && speciesId <= Alakazam), GameFamily.Platinum, "en", null)
            .Returns(AbraFamily);

        // Act
        var index = Build(provider, GameFamily.Platinum, [Abra, Kadabra, Alakazam]);

        // Assert
        var kadabra = index.GetAcquisition(Kadabra);
        Assert.Equal([SpeciesSource.Evolution], kadabra?.Sources);
        Assert.Equal(Abra, kadabra?.FromSpeciesId);
        Assert.Equal(AbraFamily.Stages[1].Conditions, kadabra?.EvolutionConditions);
        var alakazam = index.GetAcquisition(Alakazam);
        Assert.Equal([SpeciesSource.TradeEvolution], alakazam?.Sources);
        Assert.Equal(Kadabra, alakazam?.FromSpeciesId);
    }

    /// <summary>
    /// Verifies that the first stage of a family can be bred from an obtainable later stage.
    /// </summary>
    [Fact]
    public void The_first_stage_is_bred_from_an_obtainable_later_stage()
    {
        // Arrange
        var provider = CreateProvider();
        provider.GetLocations(Pikachu, GameFamily.Platinum, "en", null).Returns([CreateLocation(EncounterMethod.Walking)]);
        provider.GetEvolutionChain(Arg.Is<int>(speciesId => speciesId == Pichu || speciesId == Pikachu || speciesId == Raichu), GameFamily.Platinum, "en", null)
            .Returns(PikachuFamily);
        provider.GetBreedingData(Pikachu, GameFamily.Platinum).Returns(new SpeciesBreedingData(new SpeciesEggGroups(EggGroup.Field, EggGroup.Fairy), 2560));
        provider.GetGenderRatio(Pikachu, GameFamily.Platinum).Returns(new GenderRatio(0.5m));

        // Act
        var index = Build(provider, GameFamily.Platinum, [Pikachu, Raichu, Pichu]);

        // Assert
        var pichu = index.GetAcquisition(Pichu);
        Assert.Equal([SpeciesSource.Breeding], pichu?.Sources);
        Assert.Equal(Pikachu, pichu?.FromSpeciesId);
        Assert.Equal([SpeciesSource.Evolution], index.GetAcquisition(Raichu)?.Sources);
    }

    /// <summary>
    /// Verifies that Generation I games have no breeding.
    /// </summary>
    [Fact]
    public void Generation_one_games_have_no_breeding()
    {
        // Arrange
        var provider = CreateProvider();
        provider.GetLocations(Pikachu, GameFamily.Yellow, "en", null).Returns([CreateLocation(EncounterMethod.Special)]);
        provider.GetEvolutionChain(Arg.Is<int>(speciesId => speciesId == Pichu || speciesId == Pikachu), GameFamily.Yellow, "en", null)
            .Returns(PikachuFamily);
        provider.GetBreedingData(Pikachu, GameFamily.Yellow).Returns(new SpeciesBreedingData(new SpeciesEggGroups(EggGroup.Field), 2560));
        provider.GetGenderRatio(Pikachu, GameFamily.Yellow).Returns(new GenderRatio(0.5m));

        // Act
        var index = Build(provider, GameFamily.Yellow, [Pikachu, Pichu]);

        // Assert
        Assert.False(index.GetAcquisition(Pichu)?.IsObtainable);
    }

    /// <summary>
    /// Verifies that a genderless parent needs an obtainable Ditto to breed.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_genderless_parent_needs_Ditto(bool hasDitto)
    {
        // Arrange
        var provider = CreateProvider();
        provider.GetLocations(Magneton, GameFamily.Platinum, "en", null).Returns([CreateLocation(EncounterMethod.Walking)]);
        provider.GetLocations(Ditto, GameFamily.Platinum, "en", null).Returns(hasDitto ? [CreateLocation(EncounterMethod.Walking)] : []);
        provider.GetEvolutionChain(Arg.Is<int>(speciesId => speciesId == Magnemite || speciesId == Magneton), GameFamily.Platinum, "en", null)
            .Returns(MagnemiteFamily);
        provider.GetBreedingData(Magneton, GameFamily.Platinum).Returns(new SpeciesBreedingData(new SpeciesEggGroups(EggGroup.Mineral), 5120));
        provider.GetGenderRatio(Magneton, GameFamily.Platinum).Returns(GenderRatio.Genderless);

        // Act
        var index = Build(provider, GameFamily.Platinum, [Magnemite, Magneton, Ditto]);

        // Assert
        Assert.Equal(hasDitto, index.GetAcquisition(Magnemite)?.IsObtainable);
    }

    /// <summary>
    /// Verifies that a species only the other game of the pair has is a version exclusive of that game.
    /// </summary>
    [Fact]
    public void A_species_of_the_other_game_is_a_version_exclusive()
    {
        // Arrange
        var provider = CreateProvider();
        provider.GetLocations(Ekans, GameFamily.FireRedLeafGreen, "en", null)
            .Returns([CreateLocation(EncounterMethod.Walking, [SaveGame.FireRed])]);

        // Act
        var index = Build(provider, GameFamily.FireRedLeafGreen, [Ekans], SaveGame.LeafGreen);

        // Assert
        var acquisition = index.GetAcquisition(Ekans);
        Assert.False(acquisition?.IsObtainable);
        Assert.Equal([SpeciesSource.VersionExclusive], acquisition?.Sources);
        Assert.Equal([SaveGame.FireRed], acquisition?.OnlyIn);
        Assert.Empty(index.GetLocations(Ekans));
    }

    /// <summary>
    /// Verifies that a save that doesn't record its game counts a version exclusive as obtainable in the game that has
    /// it.
    /// </summary>
    [Fact]
    public void An_unknown_game_names_the_game_of_a_version_exclusive()
    {
        // Arrange
        var provider = CreateProvider();
        provider.GetLocations(Ekans, GameFamily.FireRedLeafGreen, "en", null)
            .Returns([CreateLocation(EncounterMethod.Walking, [SaveGame.FireRed])]);

        // Act
        var index = Build(provider, GameFamily.FireRedLeafGreen, [Ekans]);

        // Assert
        var acquisition = index.GetAcquisition(Ekans);
        Assert.True(acquisition?.IsObtainable);
        Assert.Equal([SpeciesSource.Wild], acquisition?.Sources);
        Assert.Equal([SaveGame.FireRed], acquisition?.OnlyIn);
    }

    /// <summary>
    /// Verifies that a Mythical Pokémon the game doesn't have comes from an event.
    /// </summary>
    [Fact]
    public void A_mythical_species_comes_from_an_event()
    {
        // Arrange
        var provider = CreateProvider();

        // Act
        var index = Build(provider, GameFamily.FireRedLeafGreen, [Mew]);

        // Assert
        var acquisition = index.GetAcquisition(Mew);
        Assert.Equal([SpeciesSource.Event], acquisition?.Sources);
        Assert.False(acquisition?.NeedsEndedOnlineService);
    }

    /// <summary>
    /// Verifies that a species found only at a place an event item opens comes from an event.
    /// </summary>
    [Fact]
    public void A_place_an_event_item_opens_is_an_event()
    {
        // Arrange
        var provider = CreateProvider();
        provider.GetLocations(Ekans, GameFamily.FireRedLeafGreen, "en", null).Returns([CreateLocation(EncounterMethod.EventItem)]);

        // Act
        var index = Build(provider, GameFamily.FireRedLeafGreen, [Ekans]);

        // Assert
        Assert.Equal([SpeciesSource.Event], index.GetAcquisition(Ekans)?.Sources);
        Assert.Single(index.GetLocations(Ekans));
    }

    /// <summary>
    /// Verifies that Generation IV and later events needed an online service that has ended.
    /// </summary>
    [Fact]
    public void Later_events_need_an_ended_online_service()
    {
        // Arrange
        var provider = CreateProvider();
        provider.HasEvent(Pikachu, GameFamily.Platinum, null).Returns(true);

        // Act
        var index = Build(provider, GameFamily.Platinum, [Pikachu]);

        // Assert
        var acquisition = index.GetAcquisition(Pikachu);
        Assert.Equal([SpeciesSource.Event], acquisition?.Sources);
        Assert.True(acquisition?.NeedsEndedOnlineService);
    }

    /// <summary>
    /// Verifies that a species the family doesn't have and no event gives comes from another game.
    /// </summary>
    [Fact]
    public void A_species_without_an_event_comes_from_another_game_when_the_family_lacks_it()
    {
        // Arrange
        var provider = CreateProvider();

        // Act
        var index = Build(provider, GameFamily.HeartGoldSoulSilver, [Bidoof]);

        // Assert
        var acquisition = index.GetAcquisition(Bidoof);
        Assert.Equal([SpeciesSource.AnotherGame], acquisition?.Sources);
        Assert.False(acquisition?.IsObtainable);
        provider.Received(1).HasEvent(Bidoof, GameFamily.HeartGoldSoulSilver, null);
    }

    private static ISpeciesGameDataProvider CreateProvider()
    {
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((IReadOnlyList<SpeciesLocation>?)[]);
        provider.GetEvolutionChain(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((EvolutionChain?)null);
        return provider;
    }

    private static SpeciesGameIndex Build(ISpeciesGameDataProvider provider, GameFamily game, int[] speciesIds, SaveGame? saveGame = null) =>
        SpeciesGameIndex.Build(provider, speciesIds, game, "en", saveGame, TestContext.Current.CancellationToken);

    private static SpeciesLocation CreateLocation(EncounterMethod method, IReadOnlyList<SaveGame>? games = null) =>
        new("Route 4", method, 5, 10, [], Route4, games);
}
