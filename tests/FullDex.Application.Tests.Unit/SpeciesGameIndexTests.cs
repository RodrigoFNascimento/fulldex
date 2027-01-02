using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Application.Tests.Unit;

/// <summary>
/// Tests the index of every species' locations and evolutions in one game.
/// </summary>
public sealed class SpeciesGameIndexTests
{
    private const int Abra = 63;
    private const int Kadabra = 64;
    private const int Alakazam = 65;
    private const int Lapras = 131;
    private const int CeruleanCave = 141;
    private const int SilphCo = 142;

    private static readonly EvolutionChain AbraFamily = new(
    [
        new EvolutionStage(Abra, 0, []),
        new EvolutionStage(Kadabra, 1, [new EvolutionCondition(EvolutionTrigger.Level, 16)]),
        new EvolutionStage(Alakazam, 2, [new EvolutionCondition(EvolutionTrigger.Trade)])
    ]);

    /// <summary>
    /// Verifies that the index lists each species' locations and the species found in each location.
    /// </summary>
    [Fact]
    public void Lists_the_locations_of_each_species_and_the_species_of_each_location()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        var abraInCave = CreateLocation("Cerulean Cave", EncounterMethod.Walking, CeruleanCave);
        var kadabraInCave = CreateLocation("Cerulean Cave", EncounterMethod.Walking, CeruleanCave);
        var laprasGift = CreateLocation("Silph Co.", EncounterMethod.Special, SilphCo);
        provider.GetLocations(Abra, GameFamily.FireRedLeafGreen, "en", null).Returns([abraInCave]);
        provider.GetLocations(Kadabra, GameFamily.FireRedLeafGreen, "en", null).Returns([kadabraInCave]);
        provider.GetLocations(Lapras, GameFamily.FireRedLeafGreen, "en", null).Returns([laprasGift]);

        // Act
        var index = SpeciesGameIndex.Build(provider, [Lapras, Kadabra, Abra], GameFamily.FireRedLeafGreen, "en", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([abraInCave], index.GetLocations(Abra));
        Assert.Equal([laprasGift], index.GetLocations(Lapras));
        Assert.Equal([Abra, Kadabra], index.GetSpeciesAt(CeruleanCave));
        Assert.Equal([Lapras], index.GetSpeciesAt(SilphCo));
        Assert.Equal([CeruleanCave, SilphCo], index.LocationIds);
        Assert.Empty(index.GetSpeciesAt(1));
    }

    /// <summary>
    /// Verifies that the index knows the species that can't be shiny in the save's single game.
    /// </summary>
    [Fact]
    public void Shiny_locks_are_those_of_the_single_game_of_the_save()
    {
        // Arrange
        const int Reshiram = 643;
        const int Zekrom = 644;
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.IsShinyLocked(Reshiram, GameFamily.BlackWhite, SaveGame.Black).Returns(true);
        provider.IsShinyLocked(Zekrom, GameFamily.BlackWhite, SaveGame.White).Returns(true);

        // Act
        var index = SpeciesGameIndex.Build(provider, [Reshiram, Zekrom], GameFamily.BlackWhite, "en", SaveGame.Black, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(index.IsShinyLocked(Reshiram));
        Assert.False(index.IsShinyLocked(Zekrom));
    }

    /// <summary>
    /// Verifies that the places group the location numbers that share a name, in the game's location order.
    /// </summary>
    [Fact]
    public void Places_group_locations_by_name_in_location_order()
    {
        // Arrange
        const int CeruleanCaveDepths = 150;
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Abra, GameFamily.FireRedLeafGreen, "en", null).Returns(
            [CreateLocation("Cerulean Cave", EncounterMethod.Walking, CeruleanCaveDepths)]);
        provider.GetLocations(Kadabra, GameFamily.FireRedLeafGreen, "en", null).Returns(
            [CreateLocation("Cerulean Cave", EncounterMethod.Walking, CeruleanCave)]);
        provider.GetLocations(Lapras, GameFamily.FireRedLeafGreen, "en", null).Returns(
            [CreateLocation("Silph Co.", EncounterMethod.Special, SilphCo)]);

        // Act
        var index = SpeciesGameIndex.Build(provider, [Abra, Kadabra, Lapras], GameFamily.FireRedLeafGreen, "en", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Collection(
            index.Places,
            place =>
            {
                Assert.Equal("Cerulean Cave", place.Name);
                Assert.Equal([CeruleanCave, CeruleanCaveDepths], place.LocationIds);
                Assert.Equal([Abra, Kadabra], place.SpeciesIds);
            },
            place =>
            {
                Assert.Equal("Silph Co.", place.Name);
                Assert.Equal([Lapras], place.SpeciesIds);
            });
    }

    /// <summary>
    /// Verifies that the places leave out the encounters of the other game of the pair.
    /// </summary>
    [Fact]
    public void Places_follow_the_save_game()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Lapras, GameFamily.FireRedLeafGreen, "en", null).Returns(
            [CreateLocation("Silph Co.", EncounterMethod.Special, SilphCo) with { Games = [SaveGame.FireRed] }]);

        // Act
        var index = SpeciesGameIndex.Build(provider, [Lapras], GameFamily.FireRedLeafGreen, "en", SaveGame.LeafGreen, TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(index.Places);
    }

    /// <summary>
    /// Verifies that a species found several ways in one location is listed there once.
    /// </summary>
    [Fact]
    public void Lists_a_species_once_per_location()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Lapras, GameFamily.FireRedLeafGreen, "en", null).Returns(
        [
            CreateLocation("Cerulean Cave", EncounterMethod.Surfing, CeruleanCave),
            CreateLocation("Cerulean Cave", EncounterMethod.SuperRod, CeruleanCave)
        ]);

        // Act
        var index = SpeciesGameIndex.Build(provider, [Lapras], GameFamily.FireRedLeafGreen, "en", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([Lapras], index.GetSpeciesAt(CeruleanCave));
        Assert.Equal(2, index.GetLocations(Lapras).Count);
    }

    /// <summary>
    /// Verifies that each evolution family is read once and shared by its stages.
    /// </summary>
    [Fact]
    public void Reads_each_evolution_family_once()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetEvolutionChain(Arg.Is<int>(speciesId => speciesId >= Abra && speciesId <= Alakazam), GameFamily.FireRedLeafGreen, "en", null)
            .Returns(AbraFamily);

        // Act
        var index = SpeciesGameIndex.Build(provider, [Abra, Kadabra, Alakazam], GameFamily.FireRedLeafGreen, "en", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Same(AbraFamily, index.GetEvolutionChain(Abra));
        Assert.Same(AbraFamily, index.GetEvolutionChain(Kadabra));
        Assert.Same(AbraFamily, index.GetEvolutionChain(Alakazam));
        provider.Received(1).GetEvolutionChain(Arg.Any<int>(), GameFamily.FireRedLeafGreen, "en", null);
    }

    /// <summary>
    /// Verifies that a species the game doesn't have has no locations and no evolution family.
    /// </summary>
    [Fact]
    public void Leaves_out_species_the_game_does_not_have()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((IReadOnlyList<SpeciesLocation>?)null);
        provider.GetEvolutionChain(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((EvolutionChain?)null);

        // Act
        var index = SpeciesGameIndex.Build(provider, [400], GameFamily.FireRedLeafGreen, "en", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(index.GetLocations(400));
        Assert.Null(index.GetEvolutionChain(400));
        Assert.Empty(index.LocationIds);
    }

    /// <summary>
    /// Verifies that the index reads every game's locations and the evolutions of the single game it was built for.
    /// </summary>
    [Fact]
    public void Reads_the_data_of_the_saves_game_and_language()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();

        // Act
        var index = SpeciesGameIndex.Build(provider, [Abra], GameFamily.BlackWhite, "fr", SaveGame.White, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(GameFamily.BlackWhite, index.Game);
        Assert.Equal(SaveGame.White, index.SaveGame);
        Assert.Equal("fr", index.LanguageCode);
        provider.Received(1).GetLocations(Abra, GameFamily.BlackWhite, "fr", null);
        provider.Received(1).GetEvolutionChain(Abra, GameFamily.BlackWhite, "fr", SaveGame.White);
    }

    /// <summary>
    /// Verifies that the index lists only the locations of the save's single game.
    /// </summary>
    [Fact]
    public void Lists_only_the_locations_of_the_saves_game()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        var inBoth = CreateLocation("Cerulean Cave", EncounterMethod.Walking, CeruleanCave);
        var onlyInFireRed = CreateLocation("Silph Co.", EncounterMethod.Special, SilphCo) with { Games = [SaveGame.FireRed] };
        provider.GetLocations(Abra, GameFamily.FireRedLeafGreen, "en", null).Returns([inBoth, onlyInFireRed]);

        // Act
        var index = SpeciesGameIndex.Build(provider, [Abra], GameFamily.FireRedLeafGreen, "en", SaveGame.LeafGreen, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([inBoth], index.GetLocations(Abra));
        Assert.Equal([CeruleanCave], index.LocationIds);
    }

    /// <summary>
    /// Verifies that a canceled build stops before reading the next species.
    /// </summary>
    [Fact]
    public void Stops_when_the_build_is_canceled()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        // Act
        var exception = Record.Exception(() =>
            SpeciesGameIndex.Build(provider, [Abra, Kadabra], GameFamily.FireRedLeafGreen, "en", cancellationToken: cancellation.Token));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
        provider.DidNotReceive().GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>());
    }

    /// <summary>
    /// Verifies that the index lists each move's learners by every learn method the games agree on.
    /// </summary>
    [Fact]
    public void Lists_the_species_that_learn_each_move()
    {
        // Arrange
        const int Teleport = 100;
        const int Psychic = 94;
        const int FirePunch = 7;
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLearnset(Abra, GameFamily.FireRedLeafGreen, "en").Returns(new SpeciesLearnset(
            [new LearnableMove(Teleport, "Teleport", PokemonType.Psychic, Level: 1)],
            [new LearnableMove(Psychic, "Psychic", PokemonType.Psychic, Machine: "TM29")],
            [],
            null));
        provider.GetLearnset(Kadabra, GameFamily.FireRedLeafGreen, "en").Returns(new SpeciesLearnset(
            [new LearnableMove(Teleport, "Teleport", PokemonType.Psychic, Level: 1)],
            null,
            [],
            [new LearnableMove(FirePunch, "Fire Punch", PokemonType.Fire)]));

        // Act
        var index = SpeciesGameIndex.Build(provider, [Abra, Kadabra, Lapras], GameFamily.FireRedLeafGreen, "en", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            [new GameObjectName(FirePunch, "Fire Punch"), new GameObjectName(Psychic, "Psychic"), new GameObjectName(Teleport, "Teleport")],
            index.Moves);
        Assert.Equal([Abra, Kadabra], index.GetSpeciesWithMove(Teleport).Order());
        Assert.Equal([Abra], index.GetSpeciesWithMove(Psychic));
        Assert.Equal([Kadabra], index.GetSpeciesWithMove(FirePunch));
        Assert.Empty(index.GetSpeciesWithMove(1));
    }

    /// <summary>
    /// Verifies that the index lists each ability's species, hidden abilities included, with its name.
    /// </summary>
    [Fact]
    public void Lists_the_species_that_have_each_ability()
    {
        // Arrange
        const int Synchronize = 28;
        const int InnerFocus = 39;
        const int MagicGuard = 98;
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetAbilities(Abra, GameFamily.BlackWhite).Returns(new SpeciesAbilities([Synchronize, InnerFocus], MagicGuard));
        provider.GetAbilities(Kadabra, GameFamily.BlackWhite).Returns(new SpeciesAbilities([Synchronize, InnerFocus], null));
        provider.GetAbilityName(Synchronize, "en").Returns("Synchronize");
        provider.GetAbilityName(InnerFocus, "en").Returns("Inner Focus");
        provider.GetAbilityName(MagicGuard, "en").Returns("Magic Guard");

        // Act
        var index = SpeciesGameIndex.Build(provider, [Abra, Kadabra, Lapras], GameFamily.BlackWhite, "en", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            [new GameObjectName(Synchronize, "Synchronize"), new GameObjectName(InnerFocus, "Inner Focus"), new GameObjectName(MagicGuard, "Magic Guard")],
            index.Abilities);
        Assert.Equal([Abra, Kadabra], index.GetSpeciesWithAbility(Synchronize).Order());
        Assert.Equal([Abra], index.GetSpeciesWithAbility(MagicGuard));
    }

    /// <summary>
    /// Verifies that a game without abilities has no abilities to filter by.
    /// </summary>
    [Fact]
    public void Game_without_abilities_lists_none()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetAbilities(Arg.Any<int>(), GameFamily.RedBlue).Returns((SpeciesAbilities?)null);

        // Act
        var index = SpeciesGameIndex.Build(provider, [Abra, Kadabra], GameFamily.RedBlue, "en", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(index.Abilities);
        Assert.Empty(index.GetSpeciesWithAbility(28));
    }

    private static SpeciesLocation CreateLocation(string areaName, EncounterMethod method, int locationId) =>
        new(areaName, method, 5, 10, [], locationId);
}
