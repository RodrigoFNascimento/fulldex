using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the Catchable now goal, which lists the missing species with a wild encounter at the computer's time.
/// </summary>
public sealed class CatchableNowViewTests
{
    private const int Sentret = 161;
    private const int Hoothoot = 163;
    private const int Ledyba = 165;
    private const int Route29 = 29;
    private const int Route30 = 30;

    private static readonly RegionMap Johto = new(
        100,
        50,
        [],
        [new RegionMapStop([Route29], new MapPoint(20, 20), IsTown: false), new RegionMapStop([Route30], new MapPoint(60, 20), IsTown: false)]);

    private static readonly SaveIdentity Identity = new(SaveFileKind.GameBoyColor, GameFamily.GoldSilver, "GOLD", 1);

    // Runs one piece of work at a time, as the app's UI thread does.
    private readonly TaskScheduler uiThread = new ConcurrentExclusiveSchedulerPair().ExclusiveScheduler;

    /// <summary>
    /// Verifies that the goal lists the species that can be caught at night, with where and how.
    /// </summary>
    [Fact]
    public async Task Catchable_now_goal_lists_the_species_with_an_encounter_now()
    {
        // Arrange
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 30, 22, 0, 0, TimeSpan.Zero));
        var viewModel = CreateViewModel(CreateChances(), clock, showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(seen: [Sentret, Hoothoot, Ledyba]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.CatchableNow));
        await viewModel.Planner.RatesLoaded;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        Assert.Equal([Sentret, Hoothoot], viewModel.Planner.Species.Select(row => row.SpeciesId));
        Assert.Equal(
            string.Join(
                UiText.PlanNoteSeparator,
                "Route 29",
                UiText.Get("EncounterWalking"),
                string.Format(culture, UiText.ConditionChanceFormat, UiText.Get("EncounterConditionNight"), string.Format(culture, UiText.PercentFormat, 85)),
                UiText.CatchableNowOneMorePlace),
            viewModel.Planner.Species[1].PlanNote);
        Assert.Equal(string.Format(culture, UiText.GoalCatchableNowFormat, 2), viewModel.Planner.SelectedGoal?.Label);
        Assert.Equal(
            string.Join(
                " ",
                string.Format(culture, UiText.CatchableNowClockFormat, UiText.Get("EncounterConditionNight")),
                UiText.CatchableNowOwnClock),
            viewModel.Planner.ClockNote);
    }

    /// <summary>
    /// Verifies that the list follows the clock when the time of day changes.
    /// </summary>
    [Fact]
    public async Task Catchable_now_goal_updates_when_the_time_of_day_changes()
    {
        // Arrange
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 30, 22, 0, 0, TimeSpan.Zero));
        var viewModel = CreateViewModel(CreateChances(), clock, showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(seen: [Sentret, Hoothoot, Ledyba]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.CatchableNow));
        await viewModel.Planner.RatesLoaded;

        // Act
        clock.Now = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
        viewModel.Planner.RefreshClock();

        // Assert
        Assert.Equal([Sentret, Ledyba], viewModel.Planner.Species.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that species whose rates couldn't be loaded are counted in the note.
    /// </summary>
    [Fact]
    public async Task Catchable_now_goal_counts_the_species_whose_rates_failed()
    {
        // Arrange
        var chances = CreateChances();
        chances.GetChancesAsync(Ledyba, Arg.Any<GameFamily>(), Arg.Any<SaveGame?>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>>>(
                _ => throw new EncounterChanceUnavailableException("offline"));
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero));
        var viewModel = CreateViewModel(chances, clock, showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(seen: [Sentret, Ledyba]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.CatchableNow));
        await viewModel.Planner.RatesLoaded;

        // Assert
        var row = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(Sentret, row.SpeciesId);
        Assert.EndsWith(string.Format(CultureInfo.CurrentCulture, UiText.CatchableNowFailedFormat, 1), viewModel.Planner.ClockNote, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the goal neither loads nor lists missing species whose data is hidden.
    /// </summary>
    [Fact]
    public async Task Catchable_now_goal_does_not_place_hidden_species()
    {
        // Arrange
        var chances = CreateChances();
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 30, 22, 0, 0, TimeSpan.Zero));
        var viewModel = CreateViewModel(chances, clock, showAllSpeciesData: false);
        viewModel.ShowProgress(CreateResult(seen: [Sentret, Hoothoot]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.CatchableNow));
        await viewModel.Planner.RatesLoaded;

        // Assert
        Assert.Empty(viewModel.Planner.Species);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.PlannerHiddenCatchableFormat, 3), viewModel.Planner.HiddenNote);
        Assert.Equal(UiText.UnknownValue, viewModel.Planner.SelectedGoal?.Count);
        Assert.Equal(UiText.NoPlannerSpecies, viewModel.Planner.NoSpeciesText);
        Assert.True(viewModel.Planner.ShowsHiddenCountInMessage);
        await chances.DidNotReceiveWithAnyArgs().GetChancesAsync(default, default, default, default, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Verifies that the goal doesn't say it has no species before the rates tell whether it has.
    /// </summary>
    [Fact]
    public async Task Empty_message_waits_until_the_rates_are_loaded()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var viewModel = CreateViewModel(CreateGatedChances(gate.Task), MorningClock(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(seen: [Hoothoot]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.CatchableNow));
        var shownWhileLoading = viewModel.Planner.ShowsNoSpeciesMessage;
        gate.SetResult();
        await viewModel.Planner.RatesLoaded;

        // Assert
        Assert.False(shownWhileLoading);
        Assert.True(viewModel.Planner.ShowsNoSpeciesMessage);
        Assert.False(viewModel.Planner.ShowsPlaces);
    }

    /// <summary>
    /// Verifies that leaving the goal during a load ends the loading state, so other goals can say they have no species.
    /// </summary>
    [Fact]
    public async Task Loading_state_ends_when_another_goal_is_chosen_during_a_load()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var viewModel = CreateViewModel(CreateGatedChances(gate.Task), MorningClock(), showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(seen: [Hoothoot]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.CatchableNow));
        var wasLoading = viewModel.Planner.IsLoadingRates;

        // Act
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.First(option => option.Goal is not (SpeciesGoal.CatchableNow or SpeciesGoal.Place)));
        gate.SetResult();

        // Assert
        Assert.True(wasLoading);
        Assert.False(viewModel.Planner.IsLoadingRates);
    }

    /// <summary>
    /// Verifies that the count is shown as a minimum while species that may be catchable now are hidden.
    /// </summary>
    [Fact]
    public async Task Catchable_now_count_is_a_minimum_while_some_species_are_hidden()
    {
        // Arrange
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 30, 22, 0, 0, TimeSpan.Zero));
        var viewModel = CreateViewModel(CreateChances(), clock, showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(seen: [Sentret]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;

        // Act
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.CatchableNow));
        await viewModel.Planner.RatesLoaded;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        Assert.Equal(string.Format(culture, UiText.GoalCountAtLeastFormat, 1), viewModel.Planner.SelectedGoal?.Count);
        Assert.Equal(string.Format(culture, UiText.PlannerHiddenCatchableFormat, 2), viewModel.Planner.HiddenNote);
    }

    /// <summary>
    /// Verifies that the goal offers its places with counts, maps them, and lists the species of the chosen one.
    /// </summary>
    [Fact]
    public async Task Catchable_now_goal_lists_and_maps_its_places()
    {
        // Arrange
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 30, 22, 0, 0, TimeSpan.Zero));
        var viewModel = CreateViewModel(CreateChances(), clock, showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(seen: [Sentret, Hoothoot, Ledyba]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.CatchableNow));
        await viewModel.Planner.RatesLoaded;

        // Act
        var selected = viewModel.Planner.SelectPlaceOnMap([Route30]);

        // Assert
        var culture = CultureInfo.CurrentCulture;
        Assert.True(selected);
        Assert.Equal(
        [
            string.Format(culture, UiText.PlaceOptionFormat, UiText.AllPlaces, 2),
            string.Format(culture, UiText.PlaceOptionFormat, "Route 29", 2),
            string.Format(culture, UiText.PlaceOptionFormat, "Route 30", 1)
        ],
            viewModel.Planner.Places.Select(place => place.Label));
        var row = Assert.Single(viewModel.Planner.Species);
        Assert.Equal(Hoothoot, row.SpeciesId);
        Assert.StartsWith(string.Join(UiText.PlanNoteSeparator, "Route 30", UiText.Get("EncounterWalking")), row.PlanNote, StringComparison.Ordinal);
        var map = Assert.IsType<MissingSpeciesMap>(viewModel.Planner.Map);
        Assert.Equal(RegionMapMark.Some, map.GetMark([Route29]));
        Assert.True(map.IsSelected([Route30]));
        Assert.Equal(UiText.CatchableNowMapLegend, viewModel.Planner.MapLegend);
    }

    /// <summary>
    /// Verifies that the Missing by place lines gain the rate now, and say when a species isn't found now.
    /// </summary>
    [Fact]
    public async Task Place_goal_lines_show_the_rate_now()
    {
        // Arrange
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 30, 22, 0, 0, TimeSpan.Zero));
        var viewModel = CreateViewModel(CreateChances(), clock, showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(seen: [Sentret, Hoothoot, Ledyba]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Place));

        // Act
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedPlace = viewModel.Planner.Places.Single(place => place.Place.Name == "Route 30"));
        await viewModel.Planner.RatesLoaded;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        var walking = UiText.Get("EncounterWalking");
        var night = string.Format(culture, UiText.ConditionChanceFormat, UiText.Get("EncounterConditionNight"), string.Format(culture, UiText.PercentFormat, 50));
        Assert.Equal([Hoothoot, Ledyba], viewModel.Planner.Species.Select(row => row.SpeciesId));
        Assert.Equal(string.Format(culture, UiText.PlaceEncounterVersionsFormat, walking, night), viewModel.Planner.Species[0].PlanNote);
        Assert.Equal(string.Format(culture, UiText.PlaceEncounterVersionsFormat, walking, UiText.EncounterNotNow), viewModel.Planner.Species[1].PlanNote);
        Assert.StartsWith(string.Format(culture, UiText.CatchableNowClockFormat, UiText.Get("EncounterConditionNight")), viewModel.Planner.ClockNote, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a place chosen while the rates of another place load gets its rates from the same load.
    /// </summary>
    [Fact]
    public async Task Place_chosen_during_a_load_gets_its_rates()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var chances = CreateChances();
        chances.GetChancesAsync(Hoothoot, Arg.Any<GameFamily>(), Arg.Any<SaveGame?>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(_ => new ValueTask<IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>>(
                gate.Task.ContinueWith(
                    IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>> (_) =>
                        new Dictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>
                        {
                            [(Route30, EncounterMethod.Walking)] = [new EncounterChance(50, 50, [EncounterCondition.Night])]
                        },
                    TaskScheduler.Default)));
        // A slow Ledyba load finishes after any task that doesn't wait for it.
        chances.GetChancesAsync(Ledyba, Arg.Any<GameFamily>(), Arg.Any<SaveGame?>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(_ => new ValueTask<IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>>(
                Task.Delay(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken).ContinueWith(
                    IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>> (_) =>
                        new Dictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>
                        {
                            [(Route30, EncounterMethod.Walking)] = [new EncounterChance(30, 30, [EncounterCondition.Morning])]
                        },
                    TaskScheduler.Default)));
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 30, 22, 0, 0, TimeSpan.Zero));
        var viewModel = CreateViewModel(chances, clock, showAllSpeciesData: true);
        viewModel.ShowProgress(CreateResult(seen: [Sentret, Hoothoot, Ledyba]));
        await viewModel.GameIndexApplied;
        viewModel.ShowsPlanner = true;
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedGoal = viewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.Place));
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedPlace = viewModel.Planner.Places.Single(place => place.Place.Name == "Route 29"));

        // Act
        await RunOnUiThreadAsync(() => viewModel.Planner.SelectedPlace = viewModel.Planner.Places.Single(place => place.Place.Name == "Route 30"));
        gate.SetResult();
        await viewModel.Planner.RatesLoaded;

        // Assert
        var culture = CultureInfo.CurrentCulture;
        Assert.Equal(
            string.Format(culture, UiText.PlaceEncounterVersionsFormat, UiText.Get("EncounterWalking"), UiText.EncounterNotNow),
            viewModel.Planner.Species.Single(row => row.SpeciesId == Ledyba).PlanNote);
    }

    // Choosing a goal or place starts a load that must wait until the choice is applied. Without a UI thread, the load would
    // run on another thread at the same time, and either one could write the note last.
    private Task RunOnUiThreadAsync(Action action) =>
        Task.Factory.StartNew(action, TestContext.Current.CancellationToken, TaskCreationOptions.None, uiThread);

    private static FixedClock MorningClock() => new(new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero));

    // Every species is found only at night, and its rates load once the gate opens.
    private static IEncounterChanceProvider CreateGatedChances(Task gate)
    {
        var chances = Substitute.For<IEncounterChanceProvider>();
        chances.GetChancesAsync(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<SaveGame?>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(_ => WaitForChancesAsync());
        return chances;

        async ValueTask<IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>> WaitForChancesAsync()
        {
            await gate;
            return await Chances(
                (Route29, EncounterMethod.Walking, [new EncounterChance(50, 50, [EncounterCondition.Night])]),
                (Route30, EncounterMethod.Walking, [new EncounterChance(50, 50, [EncounterCondition.Night])]));
        }
    }

    private static IEncounterChanceProvider CreateChances()
    {
        var chances = Substitute.For<IEncounterChanceProvider>();
        chances.GetChancesAsync(Sentret, Arg.Any<GameFamily>(), Arg.Any<SaveGame?>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(Chances((Route29, EncounterMethod.Walking, [new EncounterChance(40, 40, [])])));
        chances.GetChancesAsync(Hoothoot, Arg.Any<GameFamily>(), Arg.Any<SaveGame?>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(Chances(
                (Route29, EncounterMethod.Walking, [new EncounterChance(85, 85, [EncounterCondition.Night])]),
                (Route30, EncounterMethod.Walking, [new EncounterChance(50, 50, [EncounterCondition.Night])])));
        chances.GetChancesAsync(Ledyba, Arg.Any<GameFamily>(), Arg.Any<SaveGame?>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(Chances((Route30, EncounterMethod.Walking, [new EncounterChance(30, 30, [EncounterCondition.Morning])])));
        return chances;
    }

    private static ValueTask<IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>> Chances(
        params (int LocationId, EncounterMethod Method, IReadOnlyList<EncounterChance> Chances)[] entries) =>
        ValueTask.FromResult<IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>>(
            entries.ToDictionary(entry => (entry.LocationId, entry.Method), entry => entry.Chances));

    private static ISpeciesGameDataProvider CreateProvider()
    {
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((IReadOnlyList<SpeciesLocation>?)[]);
        provider.GetLocations(Sentret, GameFamily.GoldSilver, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns([new SpeciesLocation("Route 29", EncounterMethod.Walking, 2, 4, [], Route29)]);
        provider.GetLocations(Hoothoot, GameFamily.GoldSilver, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns(
            [
                new SpeciesLocation("Route 29", EncounterMethod.Walking, 2, 4, [], Route29),
                new SpeciesLocation("Route 30", EncounterMethod.Walking, 3, 5, [], Route30)
            ]);
        provider.GetLocations(Ledyba, GameFamily.GoldSilver, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns([new SpeciesLocation("Route 30", EncounterMethod.Walking, 3, 5, [], Route30)]);
        provider.GetEvolutionChain(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns((EvolutionChain?)null);
        provider.GetRegionMap(GameFamily.GoldSilver).Returns(Johto);
        return provider;
    }

    private static MainWindowViewModel CreateViewModel(IEncounterChanceProvider chances, TimeProvider clock, bool showAllSpeciesData)
    {
        var store = Substitute.For<IUserPreferencesStore>();
        store.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, ShowAllSpeciesData: showAllSpeciesData));
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        return new MainWindowViewModel(
            names,
            preferencesStore: store,
            gameDataProvider: CreateProvider(),
            encounterChanceProvider: chances,
            timeProvider: clock);
    }

    private static SaveFileReadResult CreateResult(int[] seen) => new(
        SaveFileKind.GameBoyColor,
        new PokedexProgress(seen.Length, 0, 251, seen.ToHashSet(), new HashSet<int>()),
        GameFamily.GoldSilver,
        Identity: Identity);

    // A clock in UTC that stays where the test sets it.
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
