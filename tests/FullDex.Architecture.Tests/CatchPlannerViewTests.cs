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
    private const int Route24 = 24;
    private const int Route25 = 25;

    private static readonly RegionMap Kanto = new(
        100,
        50,
        [new RegionMapLine([Route24], [new MapPoint(10, 10), new MapPoint(40, 10)], IsPassage: false)],
        [new RegionMapStop([Route4], new MapPoint(60, 30), IsTown: false), new RegionMapStop([Route25], new MapPoint(80, 30), IsTown: false)]);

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
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.SelectedGoal = goal;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        Assert.Equal([Ekans, Kadabra], viewModel.PlannerSpecies.Select(row => row.SpeciesId));
        var ekans = viewModel.PlannerSpecies[0];
        Assert.Equal(
            string.Join(UiText.PlanNoteSeparator, UiText.SourceWild, string.Format(culture, UiText.SourceOnlyInFormat, UiText.Get("GameFireRed"))),
            ekans.PlanNote);
        var kadabra = viewModel.PlannerSpecies[1];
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
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Elsewhere);

        // Assert
        var row = Assert.Single(viewModel.PlannerSpecies);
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
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Obtainable);

        // Assert
        Assert.Empty(viewModel.PlannerSpecies);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.PlannerHiddenDataFormat, 150), viewModel.PlannerHiddenNote);
    }

    /// <summary>Verifies that the place goal lists each place's missing species with how they're found there.</summary>
    [Fact]
    public async Task Place_goal_lists_the_missing_species_of_the_selected_place()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Abra, Ekans]));
        await viewModel.GameIndexApplied;
        var goal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Place);
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.SelectedGoal = goal;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        Assert.Equal(string.Format(culture, UiText.GoalPlaceFormat, 2), goal.Label);
        Assert.Equal(
            [string.Format(culture, UiText.PlaceOptionFormat, "Route 4", 1), string.Format(culture, UiText.PlaceOptionFormat, "Route 24", 1)],
            viewModel.Places.Select(place => place.Label));
        Assert.Same(viewModel.Places[0], viewModel.SelectedPlace);
        var row = Assert.Single(viewModel.PlannerSpecies);
        Assert.Equal(Ekans, row.SpeciesId);
        Assert.Equal(string.Format(culture, UiText.PlaceEncounterVersionsFormat, UiText.Get("EncounterWalking"), "FireRed"), row.PlanNote);
        var map = Assert.IsType<MissingSpeciesMap>(viewModel.PlannerMap);
        Assert.Equal(RegionMapMark.Few, map.GetMark([Route4]));
        Assert.True(map.IsSelected([Route4]));
        Assert.False(map.IsSelected([Route24]));
    }

    /// <summary>Verifies that clicking a place on the planner map selects it, and that a place without missing species is ignored.</summary>
    [Fact]
    public async Task Clicking_the_planner_map_selects_the_place()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Abra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Place);

        // Act
        var selected = viewModel.SelectPlaceOnMap([Route24]);
        var ignored = viewModel.SelectPlaceOnMap([Route25]);

        // Assert
        Assert.True(selected);
        Assert.False(ignored);
        Assert.Equal("Route 24", viewModel.SelectedPlace?.Place.Name);
        var row = Assert.Single(viewModel.PlannerSpecies);
        Assert.Equal(Abra, row.SpeciesId);
        Assert.Equal(UiText.Get("EncounterWalking"), row.PlanNote);
        Assert.True(viewModel.PlannerMap?.IsSelected([Route24]));
    }

    /// <summary>Verifies that the place goal neither lists nor maps places whose missing species are hidden.</summary>
    [Fact]
    public async Task Place_goal_does_not_place_hidden_species()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: false);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Abra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Place);

        // Assert
        Assert.False(viewModel.HasPlaces);
        Assert.False(viewModel.HasPlannerMap);
        Assert.Empty(viewModel.PlannerSpecies);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.PlannerHiddenDataFormat, 151), viewModel.PlannerHiddenNote);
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
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.SelectedGameChoice = viewModel.GameChoices.Single(choice => choice.Value == SaveGame.LeafGreen);
        await viewModel.GameIndexApplied;
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Elsewhere);

        // Assert
        Assert.Equal([null, SaveGame.FireRed, SaveGame.LeafGreen], viewModel.GameChoices.Select(choice => choice.Value));
        Assert.Equal(SaveGame.LeafGreen, (await viewModel.GameIndex)?.SaveGame);
        var row = Assert.Single(viewModel.PlannerSpecies);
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

    /// <summary>Verifies that the Planner lists its goals in three groups and starts on Ready to evolve.</summary>
    [Fact]
    public async Task Planner_groups_the_goals_and_starts_on_ready_to_evolve()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra, Kadabra, Ekans]));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.ShowsPlanner = true;

        // Assert
        Assert.True(viewModel.HasNavigation);
        Assert.False(viewModel.ShowsPokedex);
        Assert.Equal([SpeciesGoal.Place], viewModel.WhereToCatchGoals.Select(goal => goal.Goal));
        Assert.Equal([SpeciesGoal.ReadyToEvolve, SpeciesGoal.ReadyToBreed, SpeciesGoal.Obtainable, SpeciesGoal.Elsewhere], viewModel.HowToGetGoals.Select(goal => goal.Goal));
        var reward = Assert.Single(viewModel.RewardGoals);
        Assert.True(reward.HasProgressBar);
        Assert.Equal(SpeciesGoal.ReadyToEvolve, viewModel.SelectedGoal?.Goal);
        Assert.Equal(UiText.GoalReadyToEvolve, viewModel.SelectedGoal?.Name);
        Assert.Equal("1", viewModel.SelectedGoal?.Count);
        Assert.Equal([Kadabra], viewModel.PlannerSpecies.Select(row => row.SpeciesId));
    }

    /// <summary>Verifies that the Pokédex screen lists every species and no plan notes, whatever the Planner's goal.</summary>
    [Fact]
    public async Task Pokedex_screen_ignores_the_planner_goal()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra, Kadabra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Place);

        // Act
        viewModel.ShowsPokedex = true;

        // Assert
        Assert.Equal(151, viewModel.VisibleSpecies.Count);
        Assert.Empty(viewModel.PlannerSpecies);
        Assert.False(viewModel.HasPlaces);
        Assert.False(viewModel.ShowsPlannerPlaces);
        Assert.All(viewModel.Species, row => Assert.False(row.HasPlanNote));
        Assert.Equal(SpeciesGoal.Place, viewModel.SelectedGoal?.Goal);
    }

    /// <summary>Verifies that opening a Planner species shows it in the Pokédex screen, clearing a search that hides it.</summary>
    [Fact]
    public async Task Opening_a_planner_species_shows_it_in_the_pokedex()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra, Kadabra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.SearchText = "Species 23";
        viewModel.ShowsPlanner = true;

        // Act
        var opened = viewModel.OpenInPokedex(Kadabra);

        // Assert
        Assert.True(opened);
        Assert.True(viewModel.ShowsPokedex);
        Assert.Equal(string.Empty, viewModel.SearchText);
        Assert.Equal(Kadabra, viewModel.SelectedSpecies?.SpeciesId);
    }

    /// <summary>Verifies that the hidden-species note's button turns on the option that hides them, one option at a time.</summary>
    [Fact]
    public async Task Turn_on_shows_the_species_the_options_hide()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: false);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Abra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.SelectedGoal = viewModel.Goals.Single(option => option.Goal == SpeciesGoal.Obtainable);
        var nameBefore = viewModel.TurnOnHiddenSpeciesAccessibleName;

        // Act
        viewModel.TurnOnHiddenSpecies();

        // Assert
        Assert.Equal(UiText.TurnOnShowAllSpeciesData, nameBefore);
        Assert.True(viewModel.ShowAllSpeciesData);
        Assert.Equal([Ekans, Abra], viewModel.PlannerSpecies.Select(row => row.SpeciesId));
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.PlannerHiddenUnseenFormat, 149), viewModel.PlannerHiddenNote);
        Assert.Equal(UiText.TurnOnShowUnseenSpecies, viewModel.TurnOnHiddenSpeciesAccessibleName);
    }

    /// <summary>
    /// Verifies that a save without goals to plan offers no Planner screen, but keeps the navigation to the Collection
    /// screen.
    /// </summary>
    [Fact]
    public void A_save_without_goals_has_no_planner()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: false);
        viewModel.ShowProgress(CreateResult(caught: [], seen: []) with { Family = null, Identity = null });

        // Act
        viewModel.ShowsPlanner = true;

        // Assert
        Assert.True(viewModel.HasNavigation);
        Assert.False(viewModel.HasPlanner);
        Assert.False(viewModel.ShowsPlanner);
        Assert.True(viewModel.ShowsPokedex);
    }

    private static ISpeciesGameDataProvider CreateProvider()
    {
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((IReadOnlyList<SpeciesLocation>?)[]);
        provider.GetLocations(Ekans, GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns([new SpeciesLocation("Route 4", EncounterMethod.Walking, 6, 12, ["FireRed"], Route4, [SaveGame.FireRed])]);
        provider.GetLocations(Abra, GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns([new SpeciesLocation("Route 24", EncounterMethod.Walking, 7, 9, [], Route24)]);
        provider.GetRegionMap(GameFamily.FireRedLeafGreen).Returns(Kanto);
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
        new PokedexProgress(seen.Length, caught.Length, 151, seen.ToHashSet(), caught.ToHashSet())
        {
            StoredPokemon = [.. caught.Select((speciesId, slot) => new StoredPokemon(speciesId, 0, StoragePlace.Box, Slot: slot))]
        },
        GameFamily.FireRedLeafGreen,
        Identity: Identity);
}
