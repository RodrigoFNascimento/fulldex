using System.Globalization;
using FullDex.Application;
using FullDex.Desktop;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Verifies the catch planner goals, which tag each missing species with how to get it, and the choice of the save's game.
/// </summary>
public sealed class CatchPlannerViewTests
{
    private const int Ekans = 23;
    private const int Abra = 63;
    private const int Kadabra = 64;
    private const int Mew = 151;
    private const int Route4 = 4;

    private static readonly SaveIdentity Identity = new(SaveFileKind.GameBoyAdvance, GameFamily.FireRedLeafGreen, "RED", 1);

    private static readonly EvolutionChain AbraFamily = new(
    [
        new EvolutionStage(Abra, 0, []),
        new EvolutionStage(Kadabra, 1, [new EvolutionCondition(EvolutionTrigger.Level, 16)])
    ]);

    /// <summary>Verifies that the planner goals appear once the index is built and tag each missing species.</summary>
    [Fact]
    public async Task Obtainable_goal_lists_missing_species_with_how_to_get_them()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra, Kadabra, Ekans]));
        await viewModel.GameIndexApplied;
        var goal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Obtainable);

        // Act
        viewModel.SelectedGoal = goal;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        Assert.Equal([Ekans, Kadabra], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
        var ekans = viewModel.VisibleSpecies[0];
        Assert.Equal(
            string.Join(UiText.PlanNoteSeparator, UiText.SourceWild, string.Format(culture, UiText.SourceOnlyInFormat, UiText.Get("GameFireRed"))),
            ekans.PlanNote);
        var kadabra = viewModel.VisibleSpecies[1];
        Assert.StartsWith(string.Format(culture, UiText.SourceEvolutionFormat, "Species 63"), kadabra.PlanNote, StringComparison.Ordinal);
        Assert.Equal(string.Format(culture, UiText.GoalObtainableFormat, 2), goal.Label);
        Assert.Equal(string.Format(culture, UiText.PlannerHiddenUnseenFormat, 148), viewModel.PlannerHiddenNote);
    }

    /// <summary>Verifies that species come from elsewhere when the save's game doesn't have them.</summary>
    [Fact]
    public async Task Elsewhere_goal_lists_events()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Mew]));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Elsewhere);

        // Assert
        var row = Assert.Single(viewModel.VisibleSpecies);
        Assert.Equal(Mew, row.SpeciesId);
        Assert.Equal(UiText.SourceEvent, row.PlanNote);
    }

    /// <summary>Verifies that the planner places no missing species whose data is hidden, and counts them once.</summary>
    [Fact]
    public async Task Hidden_species_are_counted_not_placed()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: false);
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra, Kadabra, Ekans]));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Obtainable);

        // Assert
        Assert.Empty(viewModel.VisibleSpecies);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.PlannerHiddenDataFormat, 150), viewModel.PlannerHiddenNote);
    }

    /// <summary>Verifies that a save that doesn't record its game offers its games, and that choosing one is remembered.</summary>
    [Fact]
    public async Task Choosing_the_game_limits_the_planner_and_is_remembered()
    {
        // Arrange
        var store = Substitute.For<IUserPreferencesStore>();
        store.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, ShowAllSpeciesData: true));
        var viewModel = CreateViewModel(CreateProvider(), store);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Ekans]));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedGameChoice = viewModel.GameChoices.Single(choice => choice.Value == SaveGame.LeafGreen);
        await viewModel.GameIndexApplied;
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Elsewhere);

        // Assert
        Assert.Equal([null, SaveGame.FireRed, SaveGame.LeafGreen], viewModel.GameChoices.Select(choice => choice.Value));
        Assert.Equal(SaveGame.LeafGreen, (await viewModel.GameIndex)?.SaveGame);
        var row = Assert.Single(viewModel.VisibleSpecies);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.SourceOnlyInFormat, UiText.Get("GameFireRed")), row.PlanNote);
        store.Received().Save(Arg.Is<UserPreferences>(preferences => preferences.SaveGames[Identity.Key] == SaveGame.LeafGreen));
    }

    /// <summary>Verifies that a remembered game is chosen again when the save opens.</summary>
    [Fact]
    public async Task A_remembered_game_is_chosen_again()
    {
        // Arrange
        var store = Substitute.For<IUserPreferencesStore>();
        store.Load().Returns(new UserPreferences(
            ShowUnseenSpecies: false,
            SaveGames: new Dictionary<string, SaveGame> { [Identity.Key] = SaveGame.FireRed }));
        var viewModel = CreateViewModel(CreateProvider(), store);

        // Act
        viewModel.ShowProgress(CreateResult(caught: [], seen: []));

        // Assert
        Assert.Equal(SaveGame.FireRed, viewModel.SelectedGameChoice?.Value);
        Assert.Equal(SaveGame.FireRed, (await viewModel.GameIndex)?.SaveGame);
    }

    /// <summary>Verifies that a save that records its game offers no choice.</summary>
    [Fact]
    public void A_save_that_records_its_game_offers_no_choice()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: false);

        // Act
        viewModel.ShowProgress(CreateResult(caught: [], seen: []) with { Family = GameFamily.RubySapphireEmerald, Game = SaveGame.Emerald });

        // Assert
        Assert.False(viewModel.HasGameChoices);
    }

    private static ISpeciesGameDataProvider CreateProvider()
    {
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((IReadOnlyList<SpeciesLocation>?)[]);
        provider.GetLocations(Ekans, GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns([new SpeciesLocation("Route 4", EncounterMethod.Walking, 6, 12, ["FireRed"], Route4, [SaveGame.FireRed])]);
        provider.GetLocations(Abra, GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns([new SpeciesLocation("Route 24", EncounterMethod.Walking, 7, 9, [], 24)]);
        provider.GetEvolutionChain(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((EvolutionChain?)null);
        provider.GetEvolutionChain(Arg.Is<int>(speciesId => speciesId == Abra || speciesId == Kadabra), GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns(AbraFamily);
        return provider;
    }

    private static MainWindowViewModel CreateViewModel(ISpeciesGameDataProvider provider, bool showAllSpeciesData)
    {
        var store = Substitute.For<IUserPreferencesStore>();
        store.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, ShowAllSpeciesData: showAllSpeciesData));
        return CreateViewModel(provider, store);
    }

    private static MainWindowViewModel CreateViewModel(ISpeciesGameDataProvider provider, IUserPreferencesStore store)
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        return new MainWindowViewModel(names, preferencesStore: store, gameDataProvider: provider);
    }

    private static SaveFileReadResult CreateResult(int[] caught, int[] seen) => new(
        SaveFileKind.GameBoyAdvance,
        new PokedexProgress(seen.Length, caught.Length, 151, seen.ToHashSet(), caught.ToHashSet()),
        GameFamily.FireRedLeafGreen,
        Identity: Identity);
}
