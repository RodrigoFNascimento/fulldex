using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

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

    /// <summary>
    /// Verifies that the planner goals appear once the index is built and tag each missing species.
    /// </summary>
    [Fact]
    public async Task Obtainable_goal_lists_missing_species_with_how_to_get_them()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra, Kadabra, Ekans]));
        await viewModel.GameIndexApplied;
        var goal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Obtainable);
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.Planner.SelectedGoal = goal;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        Assert.Equal([Ekans, Kadabra], viewModel.Planner.Species.Select(row => row.SpeciesId));
        var ekans = viewModel.Planner.Species[0];
        Assert.Equal(
            string.Join(UiText.PlanNoteSeparator, UiText.SourceWild, string.Format(culture, UiText.SourceOnlyInFormat, UiText.Get("GameFireRed"))),
            ekans.PlanNote);
        var kadabra = viewModel.Planner.Species[1];
        Assert.StartsWith(string.Format(culture, UiText.SourceEvolutionFormat, "Species 63"), kadabra.PlanNote, StringComparison.Ordinal);
        Assert.Equal(string.Format(culture, UiText.GoalObtainableFormat, 2), goal.Label);
        Assert.False(viewModel.Planner.HasHiddenNote);
    }

    /// <summary>
    /// Verifies that species come from elsewhere when the save's game doesn't have them.
    /// </summary>
    [Fact]
    public async Task Elsewhere_goal_lists_species_the_saves_game_does_not_have()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Mew]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Elsewhere);

        // Assert
        var row = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(Mew, row.SpeciesId);
        Assert.Equal(UiText.SourceEvent, row.PlanNote);
    }

    /// <summary>
    /// Verifies that the planner places no missing species whose data is hidden, and counts them once.
    /// </summary>
    [Fact]
    public async Task Hidden_species_are_counted_not_placed()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: false);
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra, Kadabra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Obtainable);

        // Assert
        Assert.Empty(viewModel.Planner.Species);
        Assert.Equal("2", viewModel.Planner.SelectedGoal?.Count);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.PlannerHiddenFormat, 2), viewModel.Planner.HiddenNote);
        Assert.Equal(UiText.PlannerAllHidden, viewModel.Planner.NoSpeciesText);
        Assert.True(viewModel.Planner.ShowsNoSpeciesMessage);
        Assert.False(viewModel.Planner.ShowsHiddenNote);
        Assert.False(viewModel.Planner.ShowsHiddenCountInMessage);
    }

    /// <summary>
    /// Verifies that the place goal lists each place's missing species with how they're found there.
    /// </summary>
    [Fact]
    public async Task Place_goal_lists_the_missing_species_of_the_selected_place()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Abra, Ekans]));
        await viewModel.GameIndexApplied;
        var goal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Place);
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.Planner.SelectedGoal = goal;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        Assert.Equal(string.Format(culture, UiText.GoalPlaceFormat, 2), goal.Label);
        Assert.Equal(
            [string.Format(culture, UiText.PlaceOptionFormat, "Route 4", 1), string.Format(culture, UiText.PlaceOptionFormat, "Route 24", 1)],
            viewModel.Planner.Places.Select(place => place.Label));
        Assert.Same(viewModel.Planner.Places[0], viewModel.Planner.SelectedPlace);
        var row = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(Ekans, row.SpeciesId);
        Assert.Equal(string.Format(culture, UiText.PlaceEncounterVersionsFormat, UiText.Get("EncounterWalking"), "FireRed"), row.PlanNote);
        var map = Assert.IsType<MissingSpeciesMap>(viewModel.Planner.Map);
        Assert.Equal(RegionMapMark.Few, map.GetMark([Route4]));
        Assert.True(map.IsSelected([Route4]));
        Assert.False(map.IsSelected([Route24]));
    }

    /// <summary>
    /// Verifies that clicking a place on the planner map selects it, and that a place without missing species is
    /// ignored.
    /// </summary>
    [Fact]
    public async Task Clicking_the_planner_map_selects_the_place()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Abra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Place);

        // Act
        var selected = viewModel.Planner.SelectPlaceOnMap([Route24]);
        var ignored = viewModel.Planner.SelectPlaceOnMap([Route25]);

        // Assert
        Assert.True(selected);
        Assert.False(ignored);
        Assert.Equal("Route 24", viewModel.Planner.SelectedPlace?.Place.Name);
        var row = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(Abra, row.SpeciesId);
        Assert.Equal(UiText.Get("EncounterWalking"), row.PlanNote);
        Assert.True(viewModel.Planner.Map?.IsSelected([Route24]));
    }

    /// <summary>
    /// Verifies that the place goal neither lists nor maps places whose missing species are hidden.
    /// </summary>
    [Fact]
    public async Task Place_goal_does_not_place_hidden_species()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: false);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Abra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Place);

        // Assert
        Assert.False(viewModel.Planner.HasPlaces);
        Assert.False(viewModel.Planner.HasMap);
        Assert.Empty(viewModel.Planner.Species);
        Assert.Equal("2", viewModel.Planner.SelectedGoal?.Count);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.PlannerHiddenFormat, 2), viewModel.Planner.HiddenNote);
    }

    /// <summary>
    /// Verifies that a save that doesn't record its game offers its games, and that choosing one is remembered.
    /// </summary>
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
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Elsewhere);

        // Assert
        Assert.Equal([null, SaveGame.FireRed, SaveGame.LeafGreen], viewModel.GameChoices.Select(choice => choice.Value));
        Assert.Equal(SaveGame.LeafGreen, (await viewModel.GameIndex)?.SaveGame);
        var row = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.SourceOnlyInFormat, UiText.Get("GameFireRed")), row.PlanNote);
        store.Received().Save(Arg.Is<UserPreferences>(preferences => preferences.SaveGames[Identity.Key] == SaveGame.LeafGreen));
    }

    /// <summary>
    /// Verifies that a remembered game is chosen again when the save opens.
    /// </summary>
    [Fact]
    public async Task A_remembered_game_is_chosen_again_when_the_save_opens()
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

    /// <summary>
    /// Verifies that a save that records its game offers no choice.
    /// </summary>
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

    /// <summary>
    /// Verifies that the Planner lists its goals in three groups and starts on Ready to evolve.
    /// </summary>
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
        Assert.Equal([SpeciesGoal.Place], viewModel.Planner.WhereToCatchGoals.Select(goal => goal.Goal));
        Assert.Equal([SpeciesGoal.ReadyToEvolve, SpeciesGoal.ReadyToBreed, SpeciesGoal.Obtainable, SpeciesGoal.Elsewhere], viewModel.Planner.HowToGetGoals.Select(goal => goal.Goal));
        var reward = Assert.Single(viewModel.Planner.RewardGoals);
        Assert.True(reward.HasProgressBar);
        Assert.Equal(SpeciesGoal.ReadyToEvolve, viewModel.Planner.SelectedGoal?.Goal);
        Assert.Equal(UiText.GoalReadyToEvolve, viewModel.Planner.SelectedGoal?.Name);
        Assert.Equal("1", viewModel.Planner.SelectedGoal?.Count);
        Assert.Equal([Kadabra], viewModel.Planner.Species.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that the Pokédex screen lists every species and no plan notes, whatever the Planner's goal.
    /// </summary>
    [Fact]
    public async Task Pokedex_screen_ignores_the_planner_goal()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra, Kadabra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Place);

        // Act
        viewModel.ShowsPokedex = true;

        // Assert
        Assert.Equal(151, viewModel.VisibleSpecies.Count);
        Assert.Empty(viewModel.Planner.Species);
        Assert.False(viewModel.Planner.HasPlaces);
        Assert.False(viewModel.Planner.ShowsPlaces);
        Assert.All(viewModel.Species, row => Assert.False(row.HasPlanNote));
        Assert.Equal(SpeciesGoal.Place, viewModel.Planner.SelectedGoal?.Goal);
    }

    /// <summary>
    /// Verifies that searching and filtering the Pokédex screen's list leaves the Planner's list as it is.
    /// </summary>
    [Fact]
    public async Task Pokedex_search_does_not_refresh_the_planner()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra, Kadabra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Obtainable);
        var listed = viewModel.Planner.Species;
        var changes = new List<string?>();
        viewModel.Planner.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        // Act
        viewModel.Filters.SearchText = "Species 23";
        viewModel.Filters.SelectedStateFilter = viewModel.Filters.StateFilters.Single(option => option.Filter == SpeciesStateFilter.Seen);

        // Assert
        Assert.Equal([Ekans], viewModel.VisibleSpecies.Select(row => row.SpeciesId));
        Assert.NotEmpty(listed);
        Assert.Same(listed, viewModel.Planner.Species);
        Assert.Empty(changes);
    }

    /// <summary>
    /// Verifies that opening a Planner species shows it in the Pokédex screen, clearing a search that hides it.
    /// </summary>
    [Fact]
    public async Task Opening_a_planner_species_shows_it_in_the_pokedex()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(caught: [Abra], seen: [Abra, Kadabra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.Filters.SearchText = "Species 23";
        viewModel.ShowsPlanner = true;

        // Act
        var opened = viewModel.OpenInPokedex(Kadabra);

        // Assert
        Assert.True(opened);
        Assert.True(viewModel.ShowsPokedex);
        Assert.Equal(string.Empty, viewModel.Filters.SearchText);
        Assert.Equal(Kadabra, viewModel.SelectedSpecies?.SpeciesId);
    }

    /// <summary>
    /// Verifies that the hidden-species note's button shows the seen species first, without revealing unseen names.
    /// </summary>
    [Fact]
    public async Task Showing_hidden_species_shows_the_seen_ones_first()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: false);
        viewModel.ShowProgress(CreateResult(caught: [], seen: [Abra, Ekans]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Obtainable);
        var textBefore = viewModel.Planner.ShowHiddenText;

        // Act
        viewModel.ShowHiddenPlannerSpecies();

        // Assert
        Assert.Equal(UiText.ShowHiddenSeenSpecies, textBefore);
        Assert.True(viewModel.ShowAllSpeciesData);
        Assert.False(viewModel.ShowUnseenSpecies);
        Assert.Equal([Ekans, Abra], viewModel.Planner.Species.Select(row => row.SpeciesId));
        Assert.Equal("3", viewModel.Planner.SelectedGoal?.Count);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.PlannerHiddenFormat, 1), viewModel.Planner.HiddenNote);
        Assert.Equal(UiText.ShowHiddenUnseenSpecies, viewModel.Planner.ShowHiddenText);
        Assert.True(viewModel.Planner.ShowsHiddenNote);
    }

    /// <summary>
    /// Verifies that the note's button turns on both options when only unseen species are hidden.
    /// </summary>
    [Fact]
    public async Task Showing_hidden_species_shows_unseen_ones_when_only_those_are_hidden()
    {
        // Arrange
        var viewModel = CreateViewModel(CreateProvider(), showAllSpeciesData: false);
        viewModel.ShowProgress(CreateResult(caught: [], seen: []));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Obtainable);

        // Act
        viewModel.ShowHiddenPlannerSpecies();

        // Assert
        Assert.True(viewModel.ShowAllSpeciesData);
        Assert.True(viewModel.ShowUnseenSpecies);
        Assert.Equal([Ekans, Abra, Kadabra], viewModel.Planner.Species.Select(row => row.SpeciesId));
        Assert.False(viewModel.Planner.HasHiddenNote);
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
        Assert.False(viewModel.Planner.HasGoals);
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
