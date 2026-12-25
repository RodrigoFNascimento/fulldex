using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the Planner goals that say which of the player's added games can get a missing species: In my other games
/// while one save is shown, and In my games in All my games.
/// </summary>
public sealed class MyGamesPlannerViewTests
{
    private const int Ekans = 23;
    private const int Abra = 63;
    private const int Mew = 151;

    private static readonly SaveIdentity Leaf = new(SaveFileKind.GameBoyAdvance, GameFamily.FireRedLeafGreen, "Leaf", 11111);
    private static readonly SaveIdentity Red = new(SaveFileKind.GameBoyAdvance, GameFamily.FireRedLeafGreen, "Red", 22222);

    /// <summary>
    /// Verifies that From other games or events becomes In my other games, which lists what another added save can get.
    /// </summary>
    [Fact]
    public async Task Other_added_saves_turn_elsewhere_into_in_my_other_games()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(SaveGame.LeafGreen, Leaf, caught: [], seen: [Ekans, Mew]));
        viewModel.SetSavePath(Rooted("leafgreen.sav"));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Elsewhere);

        // Act
        viewModel.ShowMyOtherGames(
        [
            (Rooted("leafgreen.sav"), CreateResult(SaveGame.LeafGreen, Leaf, caught: [], seen: [])),
            (Rooted("firered.sav"), CreateResult(SaveGame.FireRed, Red, caught: [], seen: []))
        ]);
        await viewModel.Planner.MyGamesIndexApplied;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        var goal = viewModel.Planner.SelectedGoal!;
        Assert.Equal(SpeciesGoal.Elsewhere, goal.Goal);
        Assert.Equal(UiText.GoalInMyOtherGames, goal.Name);
        Assert.Equal(string.Format(culture, UiText.GoalInMyOtherGamesFormat, 1), goal.Label);
        var ekans = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(Ekans, ekans.SpeciesId);
        Assert.Equal(string.Format(culture, UiText.MyGameCatchFormat, UiText.Get("GameFireRed")), ekans.PlanNote);
    }

    /// <summary>
    /// Verifies that without other added saves the goal stays From other games or events.
    /// </summary>
    [Fact]
    public async Task Without_other_saves_the_goal_stays_elsewhere()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(SaveGame.LeafGreen, Leaf, caught: [], seen: [Ekans, Mew]));
        viewModel.SetSavePath(Rooted("leafgreen.sav"));
        await viewModel.GameIndexApplied;

        // Act
        viewModel.ShowMyOtherGames([(Rooted("leafgreen.sav"), CreateResult(SaveGame.LeafGreen, Leaf, caught: [], seen: []))]);

        // Assert
        var goal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Elsewhere);
        Assert.Equal(UiText.GoalElsewhere, goal.Name);
        // The count includes the unseen species that the options hide: every species but Abra, which LeafGreen has.
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.GoalElsewhereFormat, 150), goal.Label);
    }

    /// <summary>
    /// Verifies that All my games keeps the Planner, with In my games naming the games that can get each species.
    /// </summary>
    [Fact]
    public async Task All_my_games_lists_the_missing_species_my_games_can_get()
    {
        // Arrange
        // The indexes build on background threads, which wait until the test has read the loading goal, so a fast
        // build can't finish first. The test thread never waits.
        var indexBuildGate = new ManualResetEventSlim();
        var testThread = Environment.CurrentManagedThreadId;
        var provider = CreateProvider();
        provider.When(data => data.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>()))
            .Do(_ =>
            {
                if (Environment.CurrentManagedThreadId != testThread)
                {
                    indexBuildGate.Wait(TimeSpan.FromSeconds(10));
                }
            });
        var viewModel = CreateViewModel(provider);
        viewModel.ShowProgress(CreateResult(SaveGame.LeafGreen, Leaf, caught: [Abra], seen: [Abra]));
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.ShowAllMyGames(
        [
            (Rooted("leafgreen.sav"), CreateResult(SaveGame.LeafGreen, Leaf, caught: [Abra], seen: [Abra, Mew])),
            (Rooted("firered.sav"), CreateResult(SaveGame.FireRed, Red, caught: [], seen: [Ekans]))
        ]);
        var loading = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.InMyGames);
        indexBuildGate.Set();
        await viewModel.Planner.MyGamesIndexApplied;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        Assert.True(viewModel.ShowsPlanner);
        Assert.Equal(UiText.GoalCountLoading, loading.Count);
        var goal = Assert.Single(viewModel.Planner.Goals);
        Assert.Equal(SpeciesGoal.InMyGames, goal.Goal);
        Assert.Equal(string.Format(culture, UiText.GoalInMyGamesFormat, 1), goal.Label);
        Assert.Same(goal, viewModel.Planner.SelectedGoal);
        var ekans = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(Ekans, ekans.SpeciesId);
        Assert.Equal(string.Format(culture, UiText.MyGameCatchFormat, UiText.Get("GameFireRed")), ekans.PlanNote);
    }

    /// <summary>
    /// Verifies that each game that can get a species is named once, with its best way.
    /// </summary>
    [Fact]
    public async Task All_my_games_names_each_game_that_can_get_a_species()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(SaveGame.LeafGreen, Leaf, caught: [], seen: []));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        viewModel.ShowAllMyGames(
        [
            (Rooted("leafgreen.sav"), CreateResult(SaveGame.LeafGreen, Leaf, caught: [], seen: [Abra])),
            (Rooted("firered.sav"), CreateResult(SaveGame.FireRed, Red, caught: [], seen: [])),
            (Rooted("firered-copy.sav"), CreateResult(SaveGame.FireRed, Red, caught: [], seen: []))
        ]);
        await viewModel.Planner.MyGamesIndexApplied;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        var abra = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(
            string.Join(
                UiText.PlanNoteSeparator,
                string.Format(culture, UiText.MyGameCatchFormat, UiText.Get("GameLeafGreen")),
                string.Format(culture, UiText.MyGameCatchFormat, UiText.Get("GameFireRed"))),
            abra.PlanNote);
    }

    private static ISpeciesGameDataProvider CreateProvider()
    {
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((IReadOnlyList<SpeciesLocation>?)[]);
        provider.GetLocations(Ekans, GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns([new SpeciesLocation("Route 4", EncounterMethod.Walking, 6, 12, ["FireRed"], 4, [SaveGame.FireRed])]);
        provider.GetLocations(Abra, GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns([new SpeciesLocation("Route 24", EncounterMethod.Walking, 7, 9, [], 24)]);
        provider.GetEvolutionChain(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((EvolutionChain?)null);
        return provider;
    }

    private static MainWindowViewModel CreateViewModel(ISpeciesGameDataProvider? provider = null)
    {
        var store = Substitute.For<IUserPreferencesStore>();
        store.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, ShowAllSpeciesData: true));
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        return new MainWindowViewModel(names, preferencesStore: store, gameDataProvider: provider ?? CreateProvider());
    }

    private static SaveFileReadResult CreateResult(SaveGame game, SaveIdentity identity, int[] caught, int[] seen)
    {
        var seenSet = caught.Concat(seen).ToHashSet();
        return new(
            SaveFileKind.GameBoyAdvance,
            new PokedexProgress(seenSet.Count, caught.Length, 151, seenSet, caught.ToHashSet()),
            GameFamily.FireRedLeafGreen,
            game,
            identity);
    }

    private static string Rooted(string fileName) => Path.Combine(Path.GetTempPath(), "saves", fileName);
}
