using System.Globalization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Exposes the Planner screen: the completion goals of the shown save, the places and region map of the goals that have
/// them, and the missing species the chosen goal lists, each with a note on how to get it.
/// </summary>
internal sealed class PlannerViewModel : ObservableObject
{
    private readonly Func<int, string> getSpeciesName;
    private readonly ISpeciesGameDataProvider? gameDataProvider;
    private readonly SpeciesGameIndexCache? myGamesIndexes;
    private readonly EncounterChanceLoader? chanceLoader;
    private readonly TimeProvider timeProvider;
    private PlannerSource source = PlannerSource.Empty;

    // While one save is shown, the other added saves that could be read, for the In my other games goal.
    private SaveCollection? otherGames;
    private IReadOnlyList<PokedexReward> rewards = [];
    private (GameFamily Family, SaveGame? Game)? rewardsGame;
    private IReadOnlyDictionary<int, ReadyEvolution> readyEvolutions = new Dictionary<int, ReadyEvolution>();
    private IReadOnlyDictionary<int, ReadyBreeding> readyBreedings = new Dictionary<int, ReadyBreeding>();
    private IReadOnlyDictionary<PokedexReward, IReadOnlySet<int>> rewardNeeds = new Dictionary<PokedexReward, IReadOnlySet<int>>();
    private IReadOnlyList<SpeciesGoalOption> goals = [];
    private SpeciesGoalOption? selectedGoal;
    private IReadOnlyList<SpeciesStateViewModel> species = [];
    private SpeciesStateViewModel? selectedSpecies;
    private IReadOnlyList<MissingPlaceOption> places = [];
    private MissingPlaceOption? selectedPlace;
    private MissingSpeciesMap? map;
    private (GameFamily Game, RegionMap? Map)? regionMap;
    private string hiddenNote = string.Empty;
    private string showHiddenText = string.Empty;
    private string clockNote = string.Empty;
    private bool isLoadingRates;
    private CancellationTokenSource? ratesCancellation;
    private (int Done, int Total)? ratesProgress;
    private ITimer? clockTimer;
    private EncounterMoment? clockMoment;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlannerViewModel"/> class.
    /// </summary>
    /// <param name="getSpeciesName">Gets the name of a species as the species list shows it.</param>
    /// <param name="gameDataProvider">The provider of per-game species reference data, or <see langword="null"/> to offer only the Pokédex rewards.</param>
    /// <param name="encounterChanceProvider">The provider of encounter chances, or <see langword="null"/> to leave out the Catchable now goal.</param>
    /// <param name="timeProvider">The clock that decides which encounters happen now, or <see langword="null"/> for the computer's clock.</param>
    public PlannerViewModel(
        Func<int, string> getSpeciesName,
        ISpeciesGameDataProvider? gameDataProvider = null,
        IEncounterChanceProvider? encounterChanceProvider = null,
        TimeProvider? timeProvider = null)
    {
        this.getSpeciesName = getSpeciesName ?? throw new ArgumentNullException(nameof(getSpeciesName));
        this.gameDataProvider = gameDataProvider;
        myGamesIndexes = gameDataProvider is null
            ? null
            : new SpeciesGameIndexCache(gameDataProvider, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        chanceLoader = encounterChanceProvider is null ? null : new EncounterChanceLoader(encounterChanceProvider);
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the Planner screen is shown. While it isn't, no goal applies, so the
    /// Planner lists no species and loads no encounter rates. Call <see cref="Refresh(PlannerSource)"/> after changing it.
    /// </summary>
    public bool IsShown { get; set; }

    /// <summary>
    /// Gets the completion goals of the Planner screen, each with its progress, in the order the Planner lists them:
    /// where to catch the missing species, how to get them, and the Pokédex rewards of the current view.
    /// </summary>
    public IReadOnlyList<SpeciesGoalOption> Goals
    {
        get => goals;
        private set
        {
            if (SetProperty(ref goals, value))
            {
                OnPropertyChanged(nameof(WhereToCatchGoals));
                OnPropertyChanged(nameof(HowToGetGoals));
                OnPropertyChanged(nameof(RewardGoals));
                OnPropertyChanged(nameof(HasWhereToCatchGoals));
                OnPropertyChanged(nameof(HasHowToGetGoals));
                OnPropertyChanged(nameof(HasRewardGoals));
                OnPropertyChanged(nameof(HasGoals));
            }
        }
    }

    /// <summary>
    /// Gets the goals about where to catch the missing species: Catchable now and Missing by place.
    /// </summary>
    public IReadOnlyList<SpeciesGoalOption> WhereToCatchGoals => GetGoals(SpeciesGoalGroup.WhereToCatch);

    /// <summary>
    /// Gets the goals about how to get the missing species: Ready to evolve, Ready to breed, Obtainable in this save,
    /// and From other games or events, which becomes In my other games while other saves are added; or, in All my
    /// games, In my games.
    /// </summary>
    public IReadOnlyList<SpeciesGoalOption> HowToGetGoals => GetGoals(SpeciesGoalGroup.HowToGet);

    /// <summary>
    /// Gets the Pokédex rewards of the current view, such as the diploma and the Shiny Charm.
    /// </summary>
    public IReadOnlyList<SpeciesGoalOption> RewardGoals => GetGoals(SpeciesGoalGroup.Rewards);

    /// <summary>
    /// Gets a value indicating whether the Planner lists goals about where to catch the missing species.
    /// </summary>
    public bool HasWhereToCatchGoals => WhereToCatchGoals.Count > 0;

    /// <summary>
    /// Gets a value indicating whether the Planner lists goals about how to get the missing species.
    /// </summary>
    public bool HasHowToGetGoals => HowToGetGoals.Count > 0;

    /// <summary>
    /// Gets a value indicating whether the Planner lists Pokédex rewards.
    /// </summary>
    public bool HasRewardGoals => RewardGoals.Count > 0;

    /// <summary>
    /// Gets a value indicating whether the save has a goal to plan, so the navigation offers the Planner screen.
    /// </summary>
    public bool HasGoals => Goals.Count > 0;

    /// <summary>
    /// Gets or sets the completion goal that the Planner screen lists the species of. Clearing it, as a goal list does
    /// when it doesn't hold the goal, keeps the current goal.
    /// </summary>
    public SpeciesGoalOption? SelectedGoal
    {
        get => selectedGoal;
        set
        {
            if (value is not null && SetProperty(ref selectedGoal, value))
            {
                // Choosing the goal again retries the species whose rates couldn't be loaded.
                if (value.Goal is SpeciesGoal.CatchableNow or SpeciesGoal.Place)
                {
                    chanceLoader?.ForgetFailures();
                }

                Refresh();
            }
        }
    }

    /// <summary>
    /// Gets the species the selected goal lists on the Planner screen, in the order of the current Pokédex view, or no
    /// species while another screen is shown.
    /// </summary>
    public IReadOnlyList<SpeciesStateViewModel> Species
    {
        get => species;
        private set
        {
            if (SetProperty(ref species, value))
            {
                OnPropertyChanged(nameof(HasNoSpecies));
                OnPropertyChanged(nameof(ShowsNoSpeciesMessage));
                OnPropertyChanged(nameof(ShowsHiddenNote));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the selected goal lists no species.
    /// </summary>
    public bool HasNoSpecies => (source.Save is not null || source.ShownGames is not null) && Species.Count == 0;

    /// <summary>
    /// Gets a value indicating whether to say that the selected goal lists no species, which isn't known until the
    /// encounter rates are loaded.
    /// </summary>
    public bool ShowsNoSpeciesMessage => HasNoSpecies && !IsLoadingRates;

    /// <summary>
    /// Gets the message shown when the selected goal lists no species, which tells whether the display options hide them.
    /// </summary>
    public string NoSpeciesText => HasHiddenNote && ActiveGoal?.Goal != SpeciesGoal.CatchableNow ? UiText.PlannerAllHidden : UiText.NoPlannerSpecies;

    /// <summary>
    /// Gets or sets the species highlighted in the Planner's list: the last one opened in the Pokédex screen, or the
    /// one moved to with the keyboard.
    /// </summary>
    public SpeciesStateViewModel? SelectedSpecies
    {
        get => selectedSpecies;
        set => SetProperty(ref selectedSpecies, value);
    }

    /// <summary>
    /// Gets a value indicating whether the selected goal shows the region map and the list of places beside its species.
    /// Without a place to choose, as while the encounter rates load, the species take the full width.
    /// </summary>
    public bool ShowsPlaces => HasPlaces && ActiveGoal?.Goal is SpeciesGoal.Place or SpeciesGoal.CatchableNow;

    /// <summary>
    /// Gets the places of the save's game with missing species that the catch planner can show, each with its count,
    /// in the game's order of its locations. The list is empty unless the Planner shows the Missing by place or
    /// Catchable now goal.
    /// </summary>
    public IReadOnlyList<MissingPlaceOption> Places
    {
        get => places;
        private set
        {
            if (SetProperty(ref places, value))
            {
                OnPropertyChanged(nameof(HasPlaces));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether there is a place to choose.
    /// </summary>
    public bool HasPlaces => Places.Count > 0;

    /// <summary>
    /// Gets or sets the place whose missing species the Missing by place goal lists.
    /// </summary>
    public MissingPlaceOption? SelectedPlace
    {
        get => selectedPlace;
        set
        {
            if (value is not null && SetProperty(ref selectedPlace, value))
            {
                Refresh();
            }
        }
    }

    /// <summary>
    /// Gets the region map that the Missing by place and Catchable now goals show beside their places, colored by the
    /// number of species in each place, or <see langword="null"/> when no such goal is shown or the save's region has no map.
    /// </summary>
    public MissingSpeciesMap? Map
    {
        get => map;
        private set
        {
            if (SetProperty(ref map, value))
            {
                OnPropertyChanged(nameof(HasMap));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the catch planner's region map is shown.
    /// </summary>
    public bool HasMap => Map is not null;

    /// <summary>
    /// Gets the legend below the catch planner's region map, which follows what the selected goal counts.
    /// </summary>
    public string MapLegend => ActiveGoal?.Goal == SpeciesGoal.CatchableNow ? UiText.CatchableNowMapLegend : UiText.PlannerMapLegend;

    /// <summary>
    /// Gets the note on the selected goal's species that the display options hide, for example "3 species hidden by your
    /// spoiler settings", or an empty string when none are or no planner goal is selected.
    /// </summary>
    public string HiddenNote
    {
        get => hiddenNote;
        private set
        {
            if (SetProperty(ref hiddenNote, value))
            {
                OnPropertyChanged(nameof(HasHiddenNote));
                OnPropertyChanged(nameof(ShowsHiddenNote));
                OnPropertyChanged(nameof(ShowHiddenAccessibleName));
            }
        }
    }

    /// <summary>
    /// Gets the text of the note's button, which says which of the hidden species it shows.
    /// </summary>
    public string ShowHiddenText
    {
        get => showHiddenText;
        private set
        {
            if (SetProperty(ref showHiddenText, value))
            {
                OnPropertyChanged(nameof(ShowHiddenAccessibleName));
            }
        }
    }

    /// <summary>
    /// Gets the name announced for the note's button: the note, which can't take focus itself, then the button's text.
    /// </summary>
    public string ShowHiddenAccessibleName => $"{HiddenNote} {ShowHiddenText}";

    /// <summary>
    /// Gets a value indicating whether the selected goal hides a species whose name the list shows, so that "Show all
    /// species data" alone lists more species.
    /// </summary>
    public bool HidesNamedSpecies { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the catch planner hides species because of the display options.
    /// </summary>
    public bool HasHiddenNote => HiddenNote.Length > 0;

    /// <summary>
    /// Gets a value indicating whether the note on hidden species is shown above the list. When the goal lists no
    /// species, the message that says so offers to show them instead.
    /// </summary>
    public bool ShowsHiddenNote => HasHiddenNote && !ShowsNoSpeciesMessage;

    /// <summary>
    /// Gets a value indicating whether the message about an empty list also counts the hidden species, because its own
    /// text doesn't say that they're hidden.
    /// </summary>
    public bool ShowsHiddenCountInMessage => HasHiddenNote && NoSpeciesText != UiText.PlannerAllHidden;

    /// <summary>
    /// Gets the note above the list of the Catchable now and Missing by place goals: the game's time of day or season by the computer's clock,
    /// the progress of loading the encounter rates, and how many species' rates couldn't be loaded. It is an empty
    /// string when the goal isn't selected or has nothing to say.
    /// </summary>
    public string ClockNote
    {
        get => clockNote;
        private set
        {
            if (SetProperty(ref clockNote, value))
            {
                OnPropertyChanged(nameof(HasClockNote));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the Catchable now goal has a note to show.
    /// </summary>
    public bool HasClockNote => ClockNote.Length > 0;

    /// <summary>
    /// Gets a value indicating whether the clock note counts the encounter rates while they load.
    /// </summary>
    public bool IsLoadingRates
    {
        get => isLoadingRates;
        private set
        {
            if (SetProperty(ref isLoadingRates, value))
            {
                OnPropertyChanged(nameof(ShowsNoSpeciesMessage));
                OnPropertyChanged(nameof(ShowsHiddenNote));
            }
        }
    }

    /// <summary>
    /// Gets the task that completes when the most recent load of the Catchable now goal's encounter rates is applied.
    /// </summary>
    internal Task RatesLoaded { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets the task that completes when the species indexes of the added saves, which the In my games and In my other
    /// games goals use, have been applied.
    /// </summary>
    internal Task MyGamesIndexApplied { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Selects the place of a line or stop clicked on the catch planner's region map. When several places share it, the
    /// one with the most missing species is selected.
    /// </summary>
    /// <param name="locationIds">The location numbers of the line or stop.</param>
    /// <returns><see langword="true"/> when one of the locations has missing species.</returns>
    public bool SelectPlaceOnMap(IReadOnlyList<int> locationIds)
    {
        ArgumentNullException.ThrowIfNull(locationIds);

        if (Map?.FindPlace(locationIds) is not { } place)
        {
            return false;
        }

        SelectedPlace = place;
        return true;
    }

    /// <summary>
    /// Checks the clock, and refreshes the Catchable now and Missing by place goals when the game's time of day, season,
    /// or weekday has changed.
    /// </summary>
    internal void RefreshClock()
    {
        if (IsClockGoalSelected && GetCurrentMoment() != clockMoment)
        {
            Refresh();
        }
    }

    /// <summary>
    /// Forgets the chosen goal, place, and species and the other added saves, before a new save is shown.
    /// </summary>
    public void Reset()
    {
        otherGames = null;
        selectedGoal = null;
        selectedSpecies = null;
        selectedPlace = null;
        OnPropertyChanged(nameof(SelectedGoal));
        OnPropertyChanged(nameof(SelectedSpecies));
    }

    /// <summary>
    /// Works out what depends on the save's progress and game: the rewards, the species ready to evolve or breed, and
    /// the species indexes of the added saves. Call <see cref="Refresh(PlannerSource)"/> afterward to update the goals.
    /// </summary>
    /// <param name="shown">The save shown, with its new progress or game.</param>
    public void UpdateSave(PlannerSource shown)
    {
        SetSource(shown);
        // The rewards belong to one game, so All my games has none. They're kept while the game stays the same, because
        // the chosen reward goal is recognized by its reward when the save is read again.
        (GameFamily Family, SaveGame? Game)? game = source.ShownGames is null && source.Save is { Family: { } family } save ? (family, save.Game) : null;
        if (game != rewardsGame)
        {
            rewardsGame = game;
            rewards = game is { } known ? PokedexRewards.For(known.Family, known.Game) : [];
        }

        FindReadySpecies();
        BuildMyGamesIndexes();
    }

    /// <summary>
    /// Sets the other added saves that the In my other games goal compares with the open save, and updates the goals.
    /// </summary>
    /// <param name="games">The other added saves, or <see langword="null"/> when none could be read.</param>
    public void CompareWith(SaveCollection? games)
    {
        otherGames = games;
        BuildMyGamesIndexes();
        Refresh();
    }

    /// <summary>
    /// Updates the goals, places, notes, and species after the Pokédex view, the progress, or a display option changes.
    /// </summary>
    /// <param name="shown">What the Planner plans for.</param>
    public void Refresh(PlannerSource shown)
    {
        SetSource(shown);
        Refresh();
    }

    private void SetSource(PlannerSource shown)
    {
        source = shown;
        OnPropertyChanged(nameof(HasNoSpecies));
        OnPropertyChanged(nameof(ShowsNoSpeciesMessage));
        OnPropertyChanged(nameof(ShowsHiddenNote));
    }

    private void Refresh()
    {
        UpdateGoals();
        UpdatePlaces();
        UpdateHiddenNote();
        UpdateClock();
        UpdatePlanNotes();
        var matches = GetGoalSpecies() is { } goalSpecies
            ? SpeciesSearch.Filter(source.ViewSpecies, new SpeciesListFilter(Species: goalSpecies, ShowAllSpeciesData: source.ShowAllSpeciesData))
            : [];
        Species = matches;
        if (SelectedSpecies is { } selection && !matches.Contains(selection))
        {
            SelectedSpecies = null;
        }
    }

    // The goals apply only on the Planner screen, so the Pokédex screen lists every species and loads no rates.
    private SpeciesGoalOption? ActiveGoal => IsShown ? selectedGoal : null;

    private SpeciesGoalOption[] GetGoals(SpeciesGoalGroup group) => Goals.Where(goal => goal.Group == group).ToArray();

    // The indexes of the shown saves of All my games, or of the other added saves, are built once for each game and kept.
    private void BuildMyGamesIndexes()
    {
        var games = ComparedGames;
        if (games is null || myGamesIndexes is not { } cache)
        {
            MyGamesIndexApplied = Task.CompletedTask;
            return;
        }

        var builds = games.Saves.Select(collected => cache.Get(collected.Save)).OfType<Task<SpeciesGameIndex>>().ToArray();
        MyGamesIndexApplied = builds.All(build => build.IsCompleted) ? Task.CompletedTask : ApplyMyGamesIndexesAsync(games, builds);
    }

    private async Task ApplyMyGamesIndexesAsync(SaveCollection games, Task<SpeciesGameIndex>[] builds)
    {
        try
        {
            await Task.WhenAll(builds);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A game whose index can't be built counts as one that can't get the species.
        }

        if (ReferenceEquals(games, ComparedGames))
        {
            Refresh();
        }
    }

    // The added saves the Planner compares: every save in All my games, or the other added saves while one is shown.
    private SaveCollection? ComparedGames => source.ShownGames ?? otherGames;

    // The added saves' indexes are ready when each save's game has a built index or none can be built.
    private bool AreMyGamesIndexed(SaveCollection games) =>
        myGamesIndexes is { } cache
        && games.Saves.All(collected => collected.Save.Family is null || cache.Get(collected.Save) is { IsCompleted: true });

    // The added saves whose game can get a species, each with how.
    private IReadOnlyList<CollectedAcquisition> FindMyGamesThatCanGet(SaveCollection games, int speciesId) =>
        myGamesIndexes is { } cache
            ? games.FindSavesThatCanGet(speciesId, (collected, id) => cache.GetBuilt(collected.Save)?.GetAcquisition(id))
            : [];

    private void FindReadySpecies()
    {
        if (source.ShownGames is not null || source.Save is not { Family: { } game } save || gameDataProvider is not { } provider)
        {
            readyEvolutions = new Dictionary<int, ReadyEvolution>();
            readyBreedings = new Dictionary<int, ReadyBreeding>();
            return;
        }

        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var states = source.Species.ToDictionary(row => row.SpeciesId, row => row.ProgressState);
        var owned = save.Result.Progress.StoredPokemon.Select(pokemon => pokemon.SpeciesId).ToHashSet();
        Func<int, SpeciesProgressState> getState = speciesId => states.GetValueOrDefault(speciesId, SpeciesProgressState.NotSeen);
        Func<int, EvolutionChain?> getChain = speciesId => provider.GetEvolutionChain(speciesId, game, language, save.Game);
        readyEvolutions = ReadyEvolutions.Find(states.Keys, getState, owned, getChain);
        readyBreedings = game.GetGeneration() >= 2
            ? ReadyBreedings.Find(
                states.Keys,
                getState,
                owned,
                getChain,
                speciesId => BreedingParent.Create(provider.GetBreedingData(speciesId, game)?.EggGroups, provider.GetGenderRatio(speciesId, game)))
            : new Dictionary<int, ReadyBreeding>();
    }

    // The goals are built in the order the Planner lists them. A new save starts on Ready to evolve, which needs no
    // download, and the chosen goal stays chosen while its progress changes.
    private void UpdateGoals()
    {
        var culture = CultureInfo.CurrentCulture;
        var options = new List<SpeciesGoalOption>();
        if (source.GameIndex is { } index)
        {
            if (chanceLoader is not null)
            {
                // The count is known once the rates of every candidate are loaded.
                options.Add(GetCatchableNowCandidates().Any(item => !chanceLoader.IsKnown(item.SpeciesId, index.Game, index.SaveGame))
                    ? new(SpeciesGoal.CatchableNow, null, UiText.GoalCatchableNow, UiText.GoalCatchableNow, UiText.GoalCountLoading)
                    : CreateCatchableNowGoal(FindCatchableNow().Count, culture));
            }

            if (index.Places.Count > 0)
            {
                options.Add(CreateCountGoal(SpeciesGoal.Place, UiText.GoalPlace, UiText.GoalPlaceFormat, FindGoalRows(SpeciesGoal.Place).Count, culture));
            }
        }

        if (source.ShownGames is null && source.Save?.Family is not null && gameDataProvider is not null)
        {
            var ready = source.ViewSpecies.Count(row => readyEvolutions.ContainsKey(row.SpeciesId));
            options.Add(CreateCountGoal(SpeciesGoal.ReadyToEvolve, UiText.GoalReadyToEvolve, UiText.GoalReadyToEvolveFormat, ready, culture));
            if (source.Save.Family.Value.GetGeneration() >= 2)
            {
                var breedable = source.ViewSpecies.Count(row => readyBreedings.ContainsKey(row.SpeciesId));
                options.Add(CreateCountGoal(SpeciesGoal.ReadyToBreed, UiText.GoalReadyToBreed, UiText.GoalReadyToBreedFormat, breedable, culture));
            }
        }

        if (source.GameIndex is not null)
        {
            options.Add(CreateCountGoal(SpeciesGoal.Obtainable, UiText.GoalObtainable, UiText.GoalObtainableFormat, FindGoalRows(SpeciesGoal.Obtainable).Count, culture));
            options.Add(otherGames is { } others
                ? CreateMyGamesGoal(SpeciesGoal.Elsewhere, UiText.GoalInMyOtherGames, UiText.GoalInMyOtherGamesFormat, others, culture)
                : CreateCountGoal(SpeciesGoal.Elsewhere, UiText.GoalElsewhere, UiText.GoalElsewhereFormat, FindGoalRows(SpeciesGoal.Elsewhere).Count, culture));
        }

        if (source.ShownGames is { } games && myGamesIndexes is not null)
        {
            options.Add(CreateMyGamesGoal(SpeciesGoal.InMyGames, UiText.GoalInMyGames, UiText.GoalInMyGamesFormat, games, culture));
        }

        var needs = new Dictionary<PokedexReward, IReadOnlySet<int>>();
        if (source.ShownGames is null && source.Save is { } save)
        {
            var viewIds = source.ViewSpecies.Select(row => row.SpeciesId).ToArray();
            foreach (var reward in rewards.Where(reward => reward.Pokedex == source.Pokedex))
            {
                var progress = reward.Measure(viewIds, save.Result.Progress);
                needs[reward] = progress.StillNeeded.ToHashSet();
                options.Add(CreateRewardGoal(reward, progress, culture));
            }
        }

        rewardNeeds = needs;
        if (options.SequenceEqual(Goals))
        {
            return;
        }

        var previous = selectedGoal;
        Goals = options;
        selectedGoal = options.FirstOrDefault(option => option.IsSameGoal(previous))
            ?? options.FirstOrDefault(option => option.Goal == SpeciesGoal.ReadyToEvolve)
            ?? options.FirstOrDefault();
        OnPropertyChanged(nameof(SelectedGoal));
    }

    private static SpeciesGoalOption CreateCountGoal(SpeciesGoal goal, string name, string labelFormat, int count, CultureInfo culture) =>
        new(goal, null, string.Format(culture, labelFormat, count), name, count.ToString(culture));

    // The rates of hidden species aren't loaded, so while some could be catchable now the count is only a minimum, for
    // example "12+", or "?" when no species is shown.
    private SpeciesGoalOption CreateCatchableNowGoal(int shown, CultureInfo culture)
    {
        if (!FindGoalRows(SpeciesGoal.CatchableNow).Any(IsHidden))
        {
            return CreateCountGoal(SpeciesGoal.CatchableNow, UiText.GoalCatchableNow, UiText.GoalCatchableNowFormat, shown, culture);
        }

        var count = shown == 0 ? UiText.UnknownValue : string.Format(culture, UiText.GoalCountAtLeastFormat, shown);
        return new(SpeciesGoal.CatchableNow, null, string.Format(culture, UiText.GoalCatchableNowFormat, count), UiText.GoalCatchableNow, count);
    }

    // The count of a goal that compares the added saves is known once their indexes are built.
    private SpeciesGoalOption CreateMyGamesGoal(SpeciesGoal goal, string name, string labelFormat, SaveCollection games, CultureInfo culture) =>
        AreMyGamesIndexed(games)
            ? CreateCountGoal(goal, name, labelFormat, FindGoalRows(goal).Count, culture)
            : new(goal, null, name, name, UiText.GoalCountLoading);

    private static SpeciesGoalOption CreateRewardGoal(PokedexReward reward, PokedexRewardProgress progress, CultureInfo culture)
    {
        var name = reward.Kind == PokedexRewardKind.ShinyCharm ? UiText.RewardShinyCharm : UiText.RewardDiploma;
        var counted = reward.Count == PokedexRewardCount.Seen ? UiText.RewardCountSeen : UiText.RewardCountCaught;
        return progress.IsComplete
            ? new(SpeciesGoal.Reward, reward, string.Format(culture, UiText.GoalRewardCompleteFormat, name), name, UiText.RewardComplete, progress.Required, progress.Required)
            : new(
                SpeciesGoal.Reward,
                reward,
                string.Format(culture, UiText.GoalRewardProgressFormat, name, progress.Done, progress.Required, counted),
                name,
                string.Format(culture, UiText.GoalRewardCountFormat, progress.Done, progress.Required, counted),
                progress.Done,
                progress.Required);
    }

    // The planner lists only the missing species whose detail panel shows their data, as the Area tab does.
    private HashSet<int> GetMissingSpecies(SpeciesGoal goal) =>
        FindGoalRows(goal).Where(row => !IsHidden(row)).Select(row => row.SpeciesId).ToHashSet();

    private bool IsHidden(SpeciesStateViewModel row) => !ShowsSpeciesData(row);

    // The missing species of a goal, with the ones the display options hide, which are counted but never listed. For
    // Catchable now, they are the species with a wild encounter that may have a rate. While other saves are added, From
    // other games or events has only the species one of them can get.
    private List<SpeciesStateViewModel> FindGoalRows(SpeciesGoal goal)
    {
        var missing = source.ViewSpecies.Where(row => !row.IsCaught);
        if (goal == SpeciesGoal.InMyGames)
        {
            return source.ShownGames is { } games && AreMyGamesIndexed(games)
                ? missing.Where(row => FindMyGamesThatCanGet(games, row.SpeciesId).Count > 0).ToList()
                : [];
        }

        if (source.GameIndex is not { } index || (goal == SpeciesGoal.Elsewhere && otherGames is { } pending && !AreMyGamesIndexed(pending)))
        {
            return [];
        }

        if (goal == SpeciesGoal.Place)
        {
            var placed = index.Places.SelectMany(place => place.SpeciesIds).ToHashSet();
            return missing.Where(row => placed.Contains(row.SpeciesId)).ToList();
        }

        if (goal == SpeciesGoal.CatchableNow)
        {
            return missing
                .Where(row => index.GetLocations(row.SpeciesId).Any(location => EncounterClock.CanHaveChances(location.Method) && location.IsIn(index.SaveGame)))
                .ToList();
        }

        return missing
            .Where(row => index.GetAcquisition(row.SpeciesId) is { } acquisition
                && acquisition.IsObtainable == (goal == SpeciesGoal.Obtainable)
                && (goal == SpeciesGoal.Obtainable || otherGames is not { } others || FindMyGamesThatCanGet(others, row.SpeciesId).Count > 0))
            .ToList();
    }

    // The places list only the missing species the planner can show, so a place with only hidden species isn't listed.
    private List<MissingPlaceOption> FindMissingPlaces(CultureInfo culture)
    {
        if (source.GameIndex is not { } index)
        {
            return [];
        }

        var shown = source.ViewSpecies.Where(row => !row.IsCaught && ShowsSpeciesData(row)).Select(row => row.SpeciesId).ToHashSet();
        return index.Places
            .Select(place => (Place: place, Missing: place.SpeciesIds.Where(shown.Contains).ToArray()))
            .Where(item => item.Missing.Length > 0)
            .Select(item => new MissingPlaceOption(
                item.Place,
                item.Missing,
                string.Format(culture, UiText.PlaceOptionFormat, item.Place.Name, item.Missing.Length)))
            .ToList();
    }

    // The Catchable now places list the species catchable now in each place, after an option for every place.
    private List<MissingPlaceOption> FindCatchablePlaces(CultureInfo culture)
    {
        var catchable = FindCatchableNow();
        if (source.GameIndex is not { } index || catchable.Count == 0)
        {
            return [];
        }

        var all = catchable.Keys.Order().ToArray();
        var places = new List<MissingPlaceOption>
        {
            MissingPlaceOption.AllPlaces(UiText.AllPlaces, all, string.Format(culture, UiText.PlaceOptionFormat, UiText.AllPlaces, all.Length))
        };
        places.AddRange(index.Places
            .Select(place => (Place: place, Species: all
                .Where(speciesId => catchable[speciesId].Any(encounter => place.LocationIds.Contains(encounter.Location.LocationId)))
                .ToArray()))
            .Where(item => item.Species.Length > 0)
            .Select(item => new MissingPlaceOption(
                item.Place,
                item.Species,
                string.Format(culture, UiText.PlaceOptionFormat, item.Place.Name, item.Species.Length))));
        return places;
    }

    private void UpdatePlaces()
    {
        var culture = CultureInfo.CurrentCulture;
        IReadOnlyList<MissingPlaceOption> places = ActiveGoal?.Goal switch
        {
            SpeciesGoal.Place => FindMissingPlaces(culture),
            SpeciesGoal.CatchableNow => FindCatchablePlaces(culture),
            _ => []
        };
        // Keeping the same options when nothing changed keeps the drop-down's selection steady while the list refreshes.
        if (places.SequenceEqual(Places, MissingPlaceOption.SameContent))
        {
            places = Places;
        }

        var previous = selectedPlace;
        Places = places;
        selectedPlace = places.FirstOrDefault(place => place.Place.Name == previous?.Place.Name) ?? places.FirstOrDefault();
        OnPropertyChanged(nameof(SelectedPlace));
        var mapped = places.Where(place => !place.IsAllPlaces).ToArray();
        Map = mapped.Length > 0 && GetRegionMap() is { } map
            ? new MissingSpeciesMap(map, mapped, selectedPlace)
            : null;
        OnPropertyChanged(nameof(MapLegend));
        OnPropertyChanged(nameof(ShowsPlaces));
    }

    private RegionMap? GetRegionMap()
    {
        if (source.Save?.Family is not { } game || gameDataProvider is null)
        {
            return null;
        }

        if (regionMap is not { } cached || cached.Game != game)
        {
            regionMap = (game, gameDataProvider.GetRegionMap(game));
        }

        return regionMap.Value.Map;
    }

    private void UpdateHiddenNote()
    {
        // Hidden species are counted for the whole goal, never by place.
        var hidden = ActiveGoal?.Goal is SpeciesGoal.Obtainable or SpeciesGoal.Elsewhere or SpeciesGoal.Place or SpeciesGoal.CatchableNow or SpeciesGoal.InMyGames
            ? FindGoalRows(ActiveGoal.Goal).Where(IsHidden).ToList()
            : [];
        var named = hidden.Count(row => row.ShowsIdentity);
        HidesNamedSpecies = named > 0;
        ShowHiddenText = named == hidden.Count ? UiText.ShowHiddenSpecies
            : named > 0 ? UiText.ShowHiddenSeenSpecies
            : UiText.ShowHiddenUnseenSpecies;
        HiddenNote = hidden.Count == 0
            ? string.Empty
            : string.Format(
                CultureInfo.CurrentCulture,
                ActiveGoal?.Goal == SpeciesGoal.CatchableNow ? UiText.PlannerHiddenCatchableFormat : UiText.PlannerHiddenFormat,
                hidden.Count);
        OnPropertyChanged(nameof(NoSpeciesText));
        OnPropertyChanged(nameof(ShowsHiddenCountInMessage));
    }

    private IReadOnlySet<int>? GetGoalSpecies() => ActiveGoal switch
    {
        { Goal: SpeciesGoal.ReadyToEvolve } => readyEvolutions.Keys.ToHashSet(),
        { Goal: SpeciesGoal.ReadyToBreed } => readyBreedings.Keys.ToHashSet(),
        { Goal: SpeciesGoal.Reward, Reward: { } reward } => rewardNeeds.GetValueOrDefault(reward) ?? new HashSet<int>(),
        { Goal: SpeciesGoal.Obtainable or SpeciesGoal.Elsewhere or SpeciesGoal.InMyGames } goal => GetMissingSpecies(goal.Goal),
        { Goal: SpeciesGoal.Place } => selectedPlace?.MissingSpeciesIds.ToHashSet() ?? [],
        { Goal: SpeciesGoal.CatchableNow } => selectedPlace?.MissingSpeciesIds.ToHashSet() ?? [],
        _ => null
    };

    private void UpdatePlanNotes()
    {
        var goal = ActiveGoal?.Goal;
        var culture = CultureInfo.CurrentCulture;
        var catchable = goal == SpeciesGoal.CatchableNow ? FindCatchableNow() : new Dictionary<int, IReadOnlyList<AvailableEncounter>>();
        foreach (var row in source.Species)
        {
            row.SetPlanNote(goal switch
            {
                SpeciesGoal.ReadyToEvolve when readyEvolutions.TryGetValue(row.SpeciesId, out var evolution) =>
                    FormatReadyEvolution(evolution, culture),
                SpeciesGoal.ReadyToBreed when readyBreedings.TryGetValue(row.SpeciesId, out var breeding) =>
                    FormatReadyBreeding(breeding, culture),
                SpeciesGoal.Elsewhere or SpeciesGoal.InMyGames when !row.IsCaught
                    && ShowsSpeciesData(row)
                    && ComparedGames is { } games
                    && FindMyGamesThatCanGet(games, row.SpeciesId) is { Count: > 0 } found =>
                    FormatMyGamesAcquisitions(found, culture),
                SpeciesGoal.Obtainable or SpeciesGoal.Elsewhere when !row.IsCaught
                    && ShowsSpeciesData(row)
                    && source.GameIndex?.GetAcquisition(row.SpeciesId) is { } acquisition =>
                    FormatAcquisition(acquisition, culture),
                SpeciesGoal.Place when selectedPlace is { } place && place.MissingSpeciesIds.Contains(row.SpeciesId) =>
                    FormatPlaceEncounters(place.Place, row.SpeciesId, culture),
                SpeciesGoal.CatchableNow when catchable.TryGetValue(row.SpeciesId, out var encounters) =>
                    FormatAvailableEncounters(
                        selectedPlace is { IsAllPlaces: false } chosen
                            ? encounters.Where(encounter => chosen.Place.LocationIds.Contains(encounter.Location.LocationId)).ToArray()
                            : encounters,
                        culture),
                _ => string.Empty
            });
        }
    }

    // For example "Walking, Surfing", "Walking (FireRed)", or, once the rates are loaded, "Walking (Night 85%)" and
    // "Surfing (not now)", in the order the Area tab lists them.
    private string FormatPlaceEncounters(SpeciesPlace place, int speciesId, CultureInfo culture)
    {
        if (source.GameIndex is not { } index)
        {
            return string.Empty;
        }

        var chances = chanceLoader?.Get(speciesId, index.Game, index.SaveGame);
        var moment = GetCurrentMoment();
        return string.Join(
            UiText.ListSeparator,
            index.GetLocations(speciesId)
                .Where(location => place.LocationIds.Contains(location.LocationId))
                .Select(location =>
                {
                    var details = new List<string>();
                    if (location.VersionNames.Count > 0)
                    {
                        details.Add(string.Join(UiText.ListSeparator, location.VersionNames));
                    }

                    if (chances is not null
                        && moment is not null
                        && location.IsIn(index.SaveGame)
                        && chances.ContainsKey((location.LocationId, location.Method)))
                    {
                        details.Add(EncounterClock.FindAvailable([location], chances, index.SaveGame, moment) is [var available]
                            ? SpeciesLocationsViewModel.FormatChances(available.Chances, culture)
                            : UiText.EncounterNotNow);
                    }

                    var method = UiText.Get($"Encounter{location.Method}");
                    return details.Count == 0
                        ? method
                        : string.Format(culture, UiText.PlaceEncounterVersionsFormat, method, string.Join(UiText.PlanNoteSeparator, details));
                })
                .Distinct());
    }

    private string FormatAcquisition(SpeciesAcquisition acquisition, CultureInfo culture)
    {
        var parts = new List<string>();
        foreach (var source in acquisition.Sources)
        {
            parts.Add(source switch
            {
                SpeciesSource.Wild => UiText.SourceWild,
                SpeciesSource.Gift => UiText.SourceGift,
                SpeciesSource.InGameTrade => UiText.SourceInGameTrade,
                SpeciesSource.Evolution or SpeciesSource.TradeEvolution => FormatEvolutionSource(acquisition, culture),
                SpeciesSource.Breeding => string.Format(culture, UiText.SourceBreedingFormat, getSpeciesName(acquisition.FromSpeciesId ?? 0)),
                SpeciesSource.VersionExclusive => string.Format(culture, UiText.SourceOnlyInFormat, GameDisplayNames.Format(acquisition.OnlyIn, culture)),
                SpeciesSource.Event => acquisition.NeedsEndedOnlineService ? UiText.SourceEventOnlineEnded : UiText.SourceEvent,
                _ => UiText.SourceAnotherGame
            });
        }

        if (acquisition.IsObtainable && acquisition.OnlyIn.Count > 0)
        {
            parts.Add(string.Format(culture, UiText.SourceOnlyInFormat, GameDisplayNames.Format(acquisition.OnlyIn, culture)));
        }

        return string.Join(UiText.PlanNoteSeparator, parts);
    }

    // For example "Catch in Platinum · Evolve in HeartGold": the best way in each game, once for each game. A save that
    // doesn't record its game names the game of its pair that has the species.
    private static string FormatMyGamesAcquisitions(IReadOnlyList<CollectedAcquisition> found, CultureInfo culture) =>
        string.Join(
            UiText.PlanNoteSeparator,
            found
                .Select(item =>
                {
                    var save = item.Save.Save;
                    var game = item.Acquisition.OnlyIn.Count > 0
                        ? GameDisplayNames.Format(item.Acquisition.OnlyIn, culture)
                        : GameDisplayNames.Describe(save.Result.Kind, save.Family, save.Game, culture);
                    var format = item.Acquisition.Sources.First(source => source < SpeciesSource.VersionExclusive) switch
                    {
                        SpeciesSource.Wild => UiText.MyGameCatchFormat,
                        SpeciesSource.Gift or SpeciesSource.InGameTrade => UiText.MyGameGetFormat,
                        SpeciesSource.Breeding => UiText.MyGameBreedFormat,
                        _ => UiText.MyGameEvolveFormat
                    };
                    return string.Format(culture, format, game);
                })
                .Distinct(StringComparer.Ordinal));

    private string FormatEvolutionSource(SpeciesAcquisition acquisition, CultureInfo culture)
    {
        var source = string.Format(culture, UiText.SourceEvolutionFormat, getSpeciesName(acquisition.FromSpeciesId ?? 0));
        var methods = string.Join(
            UiText.EvolutionConditionSeparator,
            acquisition.EvolutionConditions.Select(condition => SpeciesEvolutionViewModel.FormatCondition(condition, getSpeciesName, culture)));
        return methods.Length > 0 ? string.Format(culture, UiText.SourceEvolutionMethodFormat, source, methods) : source;
    }

    // For example "You have Pikachu · Use Thunder Stone (you have one)". An item counts in the bag, the PC, or held by an
    // owned Pokémon of the open save; an evolution without its item stays listed, because the item can be found later.
    private string FormatReadyEvolution(ReadyEvolution evolution, CultureInfo culture)
    {
        var owned = string.Format(culture, UiText.ReadyToEvolveFromFormat, getSpeciesName(evolution.FromSpeciesId));
        var progress = source.Save?.Result.Progress;
        var methods = string.Join(
            UiText.EvolutionConditionSeparator,
            evolution.Conditions.Select(condition =>
            {
                var method = SpeciesEvolutionViewModel.FormatCondition(condition, getSpeciesName, culture);
                if (condition.ItemId is not { } itemId || progress is null)
                {
                    return method;
                }

                var format = progress.CountItem(itemId) > 0 ? UiText.ReadyToEvolveHasItemFormat : UiText.ReadyToEvolveNeedsItemFormat;
                return string.Format(culture, format, method);
            }));
        return methods.Length > 0 ? string.Format(culture, UiText.ReadyToEvolveNoteFormat, owned, methods) : owned;
    }

    // For example "Breed your Raichu", "Breed your Magnemite with a Ditto", or "Breed your Magnemite · needs a Ditto".
    private string FormatReadyBreeding(ReadyBreeding breeding, CultureInfo culture)
    {
        var format = breeding.Partner switch
        {
            BreedingPartner.Ditto => UiText.ReadyToBreedWithDittoFormat,
            BreedingPartner.MissingDitto => UiText.ReadyToBreedNeedsDittoFormat,
            _ => UiText.ReadyToBreedFormat
        };
        return string.Format(culture, format, getSpeciesName(breeding.ParentSpeciesId), getSpeciesName(ReadyBreedings.Ditto));
    }

    // The missing species the planner can show with a wild encounter that may have a rate, each with its regional form.
    private List<(int SpeciesId, RegionalForm? Form)> GetCatchableNowCandidates() =>
        source.GameIndex is not { } index
            ? []
            : FindGoalRows(SpeciesGoal.CatchableNow)
                .Where(row => !IsHidden(row))
                .Select(row => (row.SpeciesId, GetRegionalForm(row.SpeciesId, index.Game)))
                .ToList();

    // The species whose rates the selected goal shows: every catchable now candidate, or the missing species of the chosen
    // place with an encounter there that may have a rate.
    private List<(int SpeciesId, RegionalForm? Form)> GetRateCandidates()
    {
        if (source.GameIndex is not { } index)
        {
            return [];
        }

        return ActiveGoal?.Goal switch
        {
            SpeciesGoal.CatchableNow => GetCatchableNowCandidates(),
            SpeciesGoal.Place when selectedPlace is { } place => place.MissingSpeciesIds
                .Where(speciesId => index.GetLocations(speciesId).Any(location => place.Place.LocationIds.Contains(location.LocationId)
                    && EncounterClock.CanHaveChances(location.Method)
                    && location.IsIn(index.SaveGame)))
                .Select(speciesId => (speciesId, GetRegionalForm(speciesId, index.Game)))
                .ToList(),
            _ => []
        };
    }

    private bool IsClockGoalSelected => ActiveGoal?.Goal is SpeciesGoal.CatchableNow or SpeciesGoal.Place;

    private EncounterMoment? GetCurrentMoment() =>
        source.GameIndex is { } index ? EncounterClock.At(timeProvider.GetLocalNow().DateTime, index.Game, index.SaveGame) : null;

    private Dictionary<int, IReadOnlyList<AvailableEncounter>> FindCatchableNow()
    {
        var result = new Dictionary<int, IReadOnlyList<AvailableEncounter>>();
        if (source.GameIndex is not { } index || chanceLoader is null || GetCurrentMoment() is not { } moment)
        {
            return result;
        }

        foreach (var (speciesId, _) in GetCatchableNowCandidates())
        {
            if (chanceLoader.Get(speciesId, index.Game, index.SaveGame) is { } chances
                && EncounterClock.FindAvailable(index.GetLocations(speciesId), chances, index.SaveGame, moment) is { Count: > 0 } available)
            {
                result[speciesId] = available;
            }
        }

        return result;
    }

    // For example "Route 29 · Walking · Night 85% · 2 more places": the encounter with the best chance now, then how many
    // other places have the species now.
    private static string FormatAvailableEncounters(IReadOnlyList<AvailableEncounter> encounters, CultureInfo culture)
    {
        // A species catchable now elsewhere has no encounter at the chosen place, and the list doesn't show it.
        if (encounters.Count == 0)
        {
            return string.Empty;
        }

        var best = encounters.OrderByDescending(encounter => encounter.BestPercent).First();
        var parts = new List<string>
        {
            best.Location.AreaName,
            UiText.Get($"Encounter{best.Location.Method}"),
            SpeciesLocationsViewModel.FormatChances(best.Chances, culture)
        };
        var others = encounters.Select(encounter => encounter.Location.AreaName).Where(name => name != best.Location.AreaName).Distinct().Count();
        if (others > 0)
        {
            parts.Add(others == 1 ? UiText.CatchableNowOneMorePlace : string.Format(culture, UiText.CatchableNowMorePlacesFormat, others));
        }

        return string.Join(UiText.PlanNoteSeparator, parts);
    }

    // Loads the missing rates while the Catchable now or Missing by place goal is selected, and checks the clock each
    // minute so that the list follows the game's time of day and season.
    private void UpdateClock()
    {
        if (!IsClockGoalSelected || source.GameIndex is not { } index || chanceLoader is not { } loader)
        {
            ratesCancellation?.Cancel();
            ratesCancellation?.Dispose();
            ratesCancellation = null;
            ratesProgress = null;
            clockTimer?.Dispose();
            clockTimer = null;
            clockMoment = null;
            IsLoadingRates = false;
            ClockNote = string.Empty;
            return;
        }

        clockMoment = GetCurrentMoment();
        clockTimer ??= timeProvider.CreateTimer(
            _ => Dispatcher.UIThread.Post(RefreshClock),
            null,
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMinutes(1));
        var pending = GetRateCandidates().Where(item => !loader.IsKnown(item.SpeciesId, index.Game, index.SaveGame)).ToList();
        if (pending.Count > 0 && ratesCancellation is null)
        {
            ratesCancellation = new CancellationTokenSource();
            ratesProgress = (0, pending.Count);
            RatesLoaded = LoadRatesAsync(loader, pending, index, ratesCancellation);
        }

        UpdateClockNote(index, loader);
    }

    private async Task LoadRatesAsync(
        EncounterChanceLoader loader,
        IReadOnlyList<(int SpeciesId, RegionalForm? Form)> pending,
        SpeciesGameIndex index,
        CancellationTokenSource cancellation)
    {
        // Rates already in memory load at once, so yield first to finish the list update that started the load.
        await Task.Yield();

        // A place chosen while a load runs adds species that this load didn't list, so load those before finishing.
        while (pending.Count > 0)
        {
            var batch = pending;
            try
            {
                await loader.LoadAsync(
                    batch,
                    index.Game,
                    index.SaveGame,
                    done =>
                    {
                        if (ReferenceEquals(cancellation, ratesCancellation))
                        {
                            ratesProgress = (done, batch.Count);
                            UpdateClockNote(index, loader);
                        }
                    },
                    cancellation.Token);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                return;
            }

            if (!ReferenceEquals(cancellation, ratesCancellation))
            {
                return;
            }

            pending = !ReferenceEquals(index, source.GameIndex) ? [] : GetRateCandidates().Where(item => !loader.IsKnown(item.SpeciesId, index.Game, index.SaveGame)).ToList();
            if (pending.Count > 0)
            {
                ratesProgress = (0, pending.Count);
                UpdateClockNote(index, loader);
            }
        }

        ratesCancellation = null;
        ratesProgress = null;
        cancellation.Dispose();
        Refresh();
    }

    private void UpdateClockNote(SpeciesGameIndex index, EncounterChanceLoader loader)
    {
        var culture = CultureInfo.CurrentCulture;
        var parts = new List<string>();
        if (ratesProgress is { } progress)
        {
            parts.Add(string.Format(culture, UiText.CatchableNowLoadingFormat, progress.Done, progress.Total));
        }

        if (clockMoment is { } moment && new[] { moment.TimeOfDay, moment.Season }.OfType<EncounterCondition>().ToArray() is { Length: > 0 } now)
        {
            parts.Add(string.Format(
                culture,
                UiText.CatchableNowClockFormat,
                string.Join(UiText.ListSeparator, now.Select(condition => UiText.Get($"EncounterCondition{condition}")))));
            if (EncounterClock.HasOwnClock(index.Game))
            {
                parts.Add(UiText.CatchableNowOwnClock);
            }
        }

        var failed = GetRateCandidates().Count(item => loader.HasFailed(item.SpeciesId, index.Game, index.SaveGame));
        if (failed > 0)
        {
            parts.Add(string.Format(culture, UiText.CatchableNowFailedFormat, failed));
        }

        // Set this first, so that the finished note is announced and the steps of a load aren't.
        IsLoadingRates = ratesProgress is not null;
        ClockNote = string.Join(" ", parts);
    }

    private RegionalForm? GetRegionalForm(int speciesId, GameFamily game) => gameDataProvider?.GetRegionalForm(speciesId, game);

    private bool ShowsSpeciesData(SpeciesStateViewModel row) => SpeciesSearch.ShowsData(row, source.ShowAllSpeciesData);
}
