using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Exposes the loaded save-file progress for the main window.
/// </summary>
internal sealed class MainWindowViewModel : ObservableObject
{
    private readonly ISpeciesNameProvider speciesNameProvider;
    private readonly IRegionalPokedexProvider? regionalPokedexProvider;
    private readonly ISpeciesDetailsProvider? speciesDetailsProvider;
    private readonly ISpeciesGameDataProvider? gameDataProvider;
    private readonly IUserPreferencesStore? preferencesStore;
    private readonly PokespriteImageLoader spriteLoader;
    private readonly Dictionary<(int SpeciesId, GameFamily? Game, string Language), SpeciesDetails> loadedDetails = [];
    private SpeciesLearnset? selectedSpeciesLearnset;
    private CancellationTokenSource? speciesInfoCancellation;
    private LoadedSave? loadedSave;

    // While All my games is shown, the combined saves, and the save whose game the detail panel takes its data from.
    private SaveCollection? shownGames;
    private CollectedSave? dataSave;

    // While one save is shown, the other added saves that could be read, for the In my other games goal.
    private SaveCollection? otherGames;
    private SpeciesGameIndexCache? myGamesIndexes;
    private IReadOnlyList<RecentSaveViewModel> otherMyGames = [];
    private readonly ISaveHistoryStore? saveHistoryStore;
    private string seenChangeText = string.Empty;
    private string caughtChangeText = string.Empty;
    private SpeciesListOption<AppTheme> selectedTheme;
    private bool showsSpeciesGrid;
    private string changeSinceLastSession = string.Empty;
    private Dictionary<string, SaveGame> chosenGames;
    private IReadOnlyList<SpeciesListOption<SaveGame?>> gameChoices = [];
    private SpeciesListOption<SaveGame?>? selectedGameChoice;
    private SpeciesGameIndex? gameIndex;
    private string plannerHiddenNote = string.Empty;
    private SpeciesInfoViewModel selectedSpeciesInfo = SpeciesInfoViewModel.Unknown(CultureInfo.CurrentCulture);
    private SpeciesStatsViewModel? selectedSpeciesStats;
    private SpeciesTypeEffectivenessViewModel? selectedSpeciesTypeEffectiveness;
    private SpeciesEvolutionViewModel? selectedSpeciesEvolution;
    private SpeciesAreaSource? selectedSpeciesArea;
    private CancellationTokenSource? spriteLoadCancellation;
    private CancellationTokenSource? pokedexViewCancellation;
    private CancellationTokenSource? gameIndexCancellation;
    private string statusMessage = string.Empty;
    private bool hasProgress;
    private string saveTitle = string.Empty;
    private string saveDetail = string.Empty;
    private string? savePath;
    private IReadOnlyList<RecentSaveViewModel> otherRecentSaves = [];
    private bool isWatchingSave;
    private int caughtCount;
    private int seenCount;
    private int viewTotal;
    private string completionText = string.Empty;
    private string diagnosticSummary = string.Empty;
    private string unexpectedErrorMessage = string.Empty;
    private IReadOnlyList<SpeciesStateViewModel> species = [];
    private IReadOnlyList<SpeciesStateViewModel> viewSpecies = [];
    private IReadOnlyList<SpeciesStateViewModel> visibleSpecies = [];
    private IReadOnlyList<PokedexViewOption> pokedexViews = [];
    private PokedexViewOption? selectedPokedexView;
    private SpeciesStateViewModel? selectedSpecies;
    private string searchText = string.Empty;
    private SpeciesStateFilterOption selectedStateFilter;
    private bool showUnseenSpecies;
    private bool showAllSpeciesData;
    private bool unseenSpritesRequested;
    private IReadOnlyList<SpeciesDetailTabOption> detailTabs = [];
    private SpeciesDetailTabOption? selectedDetailTab;
    private SpeciesDetailTab preferredDetailTab = SpeciesDetailTab.Info;
    private TimeSpan speciesInfoDownloadDelay;
    private IReadOnlyList<PokedexReward> rewards = [];
    private RegionalPokedex? viewPokedex;
    private IReadOnlyDictionary<int, ReadyEvolution> readyEvolutions = new Dictionary<int, ReadyEvolution>();
    private IReadOnlyDictionary<int, ReadyBreeding> readyBreedings = new Dictionary<int, ReadyBreeding>();
    private IReadOnlyDictionary<PokedexReward, IReadOnlySet<int>> rewardNeeds = new Dictionary<PokedexReward, IReadOnlySet<int>>();
    private IReadOnlyList<SpeciesListOption<PokemonType?>> typeFilters = [new(null, UiText.AllTypes)];
    private SpeciesListOption<PokemonType?>? selectedTypeFilter;
    private IReadOnlyList<SpeciesListOption<int?>> generationFilters = [new(null, UiText.AllGenerations)];
    private SpeciesListOption<int?>? selectedGenerationFilter;
    private IReadOnlyList<SpeciesListOption<int?>> moveFilters = [new(null, UiText.AllMoves)];
    private SpeciesListOption<int?>? selectedMoveFilter;
    private IReadOnlyList<SpeciesListOption<int?>> abilityFilters = [new(null, UiText.AllAbilities)];
    private SpeciesListOption<int?>? selectedAbilityFilter;
    private IReadOnlyList<SpeciesListOption<SpeciesSortOrder>> sortOrders = [new(SpeciesSortOrder.Number, UiText.SortByNumber)];
    private SpeciesListOption<SpeciesSortOrder>? selectedSortOrder;
    private IReadOnlyList<SpeciesGoalOption> goals = [];
    private AppScreen screen;
    private IReadOnlyList<SpeciesStateViewModel> plannerSpecies = [];
    private SpeciesStateViewModel? selectedPlannerSpecies;
    private readonly HashSet<SpeciesFilterChip> addedFilters = [];
    private SpeciesGoalOption? selectedGoal;
    private IReadOnlyList<MissingPlaceOption> missingPlaces = [];
    private MissingPlaceOption? selectedPlace;
    private MissingSpeciesMap? plannerMap;
    private (GameFamily Game, RegionMap? Map)? plannerRegionMap;
    private readonly EncounterChanceLoader? chanceLoader;
    private readonly TimeProvider timeProvider;
    private string plannerClockNote = string.Empty;
    private CancellationTokenSource? ratesCancellation;
    private (int Done, int Total)? ratesProgress;
    private ITimer? clockTimer;
    private EncounterMoment? clockMoment;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
    /// </summary>
    /// <param name="speciesNameProvider">The provider used to resolve species display names.</param>
    /// <param name="regionalPokedexProvider">The provider of regional Pokédex numbering, or <see langword="null"/> to offer only the national Pokédex.</param>
    /// <param name="spriteLoader">The loader used to download species sprites.</param>
    /// <param name="speciesDetailsProvider">The provider of Pokédex entries, or <see langword="null"/> to show placeholders only.</param>
    /// <param name="preferencesStore">The store that remembers display options between launches, or <see langword="null"/> to use the defaults without saving changes.</param>
    /// <param name="gameDataProvider">The provider of per-game species reference data, or <see langword="null"/> to hide the data it provides.</param>
    /// <param name="gameTextProvider">The provider of localized ability names, or <see langword="null"/> to hide the abilities.</param>
    /// <param name="moveDataProvider">The provider of move power and categories, or <see langword="null"/> to show them as unknown.</param>
    /// <param name="encounterChanceProvider">The provider of encounter chances, or <see langword="null"/> to show the areas without them.</param>
    /// <param name="saveHistoryStore">The store that remembers each save's progress between launches, or <see langword="null"/> to show no changes since the last session.</param>
    /// <param name="timeProvider">The clock that decides which encounters happen now, or <see langword="null"/> for the computer's clock.</param>
    /// <param name="appUpdater">The service that finds and installs newer versions, or <see langword="null"/> to never find one.</param>
    public MainWindowViewModel(
        ISpeciesNameProvider speciesNameProvider,
        IRegionalPokedexProvider? regionalPokedexProvider = null,
        PokespriteImageLoader? spriteLoader = null,
        ISpeciesDetailsProvider? speciesDetailsProvider = null,
        IUserPreferencesStore? preferencesStore = null,
        ISpeciesGameDataProvider? gameDataProvider = null,
        IGameTextProvider? gameTextProvider = null,
        IMoveDataProvider? moveDataProvider = null,
        IEncounterChanceProvider? encounterChanceProvider = null,
        ISaveHistoryStore? saveHistoryStore = null,
        TimeProvider? timeProvider = null,
        IAppUpdater? appUpdater = null)
    {
        chanceLoader = encounterChanceProvider is null ? null : new EncounterChanceLoader(encounterChanceProvider);
        this.timeProvider = timeProvider ?? TimeProvider.System;
        this.saveHistoryStore = saveHistoryStore;
        this.speciesNameProvider = speciesNameProvider ?? throw new ArgumentNullException(nameof(speciesNameProvider));
        this.regionalPokedexProvider = regionalPokedexProvider;
        this.speciesDetailsProvider = speciesDetailsProvider;
        this.gameDataProvider = gameDataProvider;
        myGamesIndexes = gameDataProvider is null
            ? null
            : new SpeciesGameIndexCache(gameDataProvider, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        InfoTab = new InfoTabViewModel(gameTextProvider);
        MovesTab = new MovesTabViewModel(moveDataProvider);
        AreaTab = new AreaTabViewModel(encounterChanceProvider, timeProvider);
        SpeciesInfoDownloadDelay = TimeSpan.FromMilliseconds(150);
        this.spriteLoader = spriteLoader ?? new PokespriteImageLoader();
        // The Forms tab and the Collection panel share the form sprites they load.
        var formSprites = new Dictionary<string, Bitmap>();
        FormsTab = new FormsTabViewModel(this.spriteLoader, formSprites);
        CollectionForms = new FormsTabViewModel(this.spriteLoader, formSprites);
        Collection = new CollectionViewModel();
        Collection.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(CollectionViewModel.SelectedRow))
            {
                UpdateCollectionForms();
            }
        };
        StateFilters =
        [
            new(SpeciesStateFilter.All, UiText.AllSpecies),
            new(SpeciesStateFilter.Caught, UiText.Caught),
            new(SpeciesStateFilter.Seen, UiText.Seen),
            new(SpeciesStateFilter.NotSeen, UiText.NotSeen)
        ];
        selectedStateFilter = StateFilters[0];
        this.preferencesStore = preferencesStore;
        var preferences = preferencesStore?.Load() ?? UserPreferences.Default;
        showUnseenSpecies = preferences.ShowUnseenSpecies;
        showAllSpeciesData = preferences.ShowAllSpeciesData;
        showsSpeciesGrid = preferences.ShowSpeciesGrid;
        Themes =
        [
            new(AppTheme.System, UiText.ThemeSystem),
            new(AppTheme.Light, UiText.ThemeLight),
            new(AppTheme.Dark, UiText.ThemeDark)
        ];
        selectedTheme = Themes.FirstOrDefault(option => option.Value == preferences.Theme) ?? Themes[0];
        Updates = new UpdatesViewModel(appUpdater, preferences, SavePreferences);
        MyGames = new MyGamesViewModel(preferences.CollectionSaves, SavePreferences);
        RecentSaves = new RecentSavesViewModel(preferences.RecentSaves, SavePreferences);
        UpdateOtherRecentSaves();
        RecentSaves.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(RecentSavesViewModel.Saves))
            {
                UpdateOtherRecentSaves();
            }
        };
        MyGames.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MyGamesViewModel.Saves))
            {
                UpdateOtherRecentSaves();
            }
        };
        chosenGames = new Dictionary<string, SaveGame>(preferences.SaveGames, StringComparer.Ordinal);
        selectedTypeFilter = typeFilters[0];
        selectedGenerationFilter = generationFilters[0];
        selectedMoveFilter = moveFilters[0];
        selectedAbilityFilter = abilityFilters[0];
        selectedSortOrder = sortOrders[0];
    }

    /// <summary>
    /// Gets the update options and the newer version of FullDex, if a check found one.
    /// </summary>
    public UpdatesViewModel Updates { get; }

    /// <summary>
    /// Gets the type filters offered above the species list: every type, then each type of the save's generation.
    /// </summary>
    public IReadOnlyList<SpeciesListOption<PokemonType?>> TypeFilters
    {
        get => typeFilters;
        private set
        {
            if (SetProperty(ref typeFilters, value))
            {
                OnPropertyChanged(nameof(HasTypeFilter));
                NotifyFilterChips();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the list can be filtered by type, which needs the save's game.
    /// </summary>
    public bool HasTypeFilter => TypeFilters.Count > 1;

    /// <summary>
    /// Gets or sets the type the listed species must have.
    /// </summary>
    public SpeciesListOption<PokemonType?>? SelectedTypeFilter
    {
        get => selectedTypeFilter;
        set
        {
            if (value is not null && SetProperty(ref selectedTypeFilter, value))
            {
                ApplySearch();
            }
        }
    }

    /// <summary>
    /// Gets the generation filters offered above the species list: every generation, then each generation the save has.
    /// </summary>
    public IReadOnlyList<SpeciesListOption<int?>> GenerationFilters
    {
        get => generationFilters;
        private set
        {
            if (SetProperty(ref generationFilters, value))
            {
                OnPropertyChanged(nameof(HasGenerationFilter));
                NotifyFilterChips();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the save has species of more than one generation to filter by.
    /// </summary>
    public bool HasGenerationFilter => GenerationFilters.Count > 2;

    /// <summary>
    /// Gets or sets the generation that introduced the listed species.
    /// </summary>
    public SpeciesListOption<int?>? SelectedGenerationFilter
    {
        get => selectedGenerationFilter;
        set
        {
            if (value is not null && SetProperty(ref selectedGenerationFilter, value))
            {
                ApplySearch();
            }
        }
    }

    /// <summary>
    /// Gets the move filters offered above the species list once the species index is built: every move, then each
    /// move a species learns in the save's game, by name.
    /// </summary>
    public IReadOnlyList<SpeciesListOption<int?>> MoveFilters
    {
        get => moveFilters;
        private set
        {
            if (SetProperty(ref moveFilters, value))
            {
                OnPropertyChanged(nameof(HasMoveFilter));
                NotifyFilterChips();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the list can be filtered by move, which needs the species index.
    /// </summary>
    public bool HasMoveFilter => MoveFilters.Count > 1;

    /// <summary>
    /// Gets or sets the move the listed species must learn.
    /// </summary>
    public SpeciesListOption<int?>? SelectedMoveFilter
    {
        get => selectedMoveFilter;
        set
        {
            if (value is not null && SetProperty(ref selectedMoveFilter, value))
            {
                ApplySearch();
            }
        }
    }

    /// <summary>
    /// Gets the ability filters offered above the species list once the species index is built: every ability, then
    /// each ability a species has in the save's game, by name. Games without abilities have none.
    /// </summary>
    public IReadOnlyList<SpeciesListOption<int?>> AbilityFilters
    {
        get => abilityFilters;
        private set
        {
            if (SetProperty(ref abilityFilters, value))
            {
                OnPropertyChanged(nameof(HasAbilityFilter));
                NotifyFilterChips();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the list can be filtered by ability, which needs the species index and a game with abilities.
    /// </summary>
    public bool HasAbilityFilter => AbilityFilters.Count > 1;

    /// <summary>
    /// Gets or sets the ability the listed species must be able to have.
    /// </summary>
    public SpeciesListOption<int?>? SelectedAbilityFilter
    {
        get => selectedAbilityFilter;
        set
        {
            if (value is not null && SetProperty(ref selectedAbilityFilter, value))
            {
                ApplySearch();
            }
        }
    }

    /// <summary>
    /// Gets the orders the species list can be sorted in.
    /// </summary>
    public IReadOnlyList<SpeciesListOption<SpeciesSortOrder>> SortOrders
    {
        get => sortOrders;
        private set
        {
            if (SetProperty(ref sortOrders, value))
            {
                OnPropertyChanged(nameof(HasSortOrders));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the list can be sorted in more than one order.
    /// </summary>
    public bool HasSortOrders => SortOrders.Count > 1;

    /// <summary>
    /// Gets or sets the order of the species list.
    /// </summary>
    public SpeciesListOption<SpeciesSortOrder>? SelectedSortOrder
    {
        get => selectedSortOrder;
        set
        {
            if (value is not null && SetProperty(ref selectedSortOrder, value))
            {
                ApplySearch();
            }
        }
    }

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
                OnPropertyChanged(nameof(HasPlanner));
                OnPropertyChanged(nameof(HasNavigation));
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
    public bool HasPlanner => Goals.Count > 0;

    /// <summary>
    /// Gets a value indicating whether the top bar shows the navigation between the screens, which needs an open save
    /// or All my games. Every save has the Collection screen, because every game has a party and boxes.
    /// </summary>
    public bool HasNavigation => HasProgress;

    /// <summary>
    /// Gets or sets a value indicating whether the Planner screen is shown. Setting it to <see langword="true"/> does
    /// nothing while the save has no goal to plan, and setting it to <see langword="false"/> while it's shown shows the
    /// Pokédex screen.
    /// </summary>
    public bool ShowsPlanner
    {
        get => screen == AppScreen.Planner;
        set
        {
            if (value && HasPlanner)
            {
                ShowScreen(AppScreen.Planner);
            }
            else if (!value && screen == AppScreen.Planner)
            {
                ShowScreen(AppScreen.Pokedex);
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the Pokédex screen is shown. Setting it to <see langword="false"/> does
    /// nothing, because the navigation only ever chooses a screen.
    /// </summary>
    public bool ShowsPokedex
    {
        get => screen == AppScreen.Pokedex;
        set
        {
            if (value)
            {
                ShowScreen(AppScreen.Pokedex);
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the Collection screen is shown. Setting it to <see langword="false"/>
    /// does nothing, because the navigation only ever chooses a screen.
    /// </summary>
    public bool ShowsCollection
    {
        get => screen == AppScreen.Collection;
        set
        {
            if (value)
            {
                ShowScreen(AppScreen.Collection);
            }
        }
    }

    /// <summary>
    /// Gets the Collection screen: what the player owns of each species of the current Pokédex view, and where.
    /// </summary>
    public CollectionViewModel Collection { get; }

    /// <summary>
    /// Gets the forms of the species selected on the Collection screen, with how many of each the player owns.
    /// </summary>
    public FormsTabViewModel CollectionForms { get; }

    private void ShowScreen(AppScreen shown)
    {
        if (screen == shown)
        {
            return;
        }

        screen = shown;
        OnPropertyChanged(nameof(ShowsPokedex));
        OnPropertyChanged(nameof(ShowsPlanner));
        OnPropertyChanged(nameof(ShowsCollection));
        ApplySearch();
    }

    /// <summary>
    /// Gets the species the selected goal lists on the Planner screen, in the order of the current Pokédex view, or no
    /// species while the Pokédex screen is shown.
    /// </summary>
    public IReadOnlyList<SpeciesStateViewModel> PlannerSpecies
    {
        get => plannerSpecies;
        private set
        {
            if (SetProperty(ref plannerSpecies, value))
            {
                OnPropertyChanged(nameof(HasNoPlannerSpecies));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the selected goal lists no species.
    /// </summary>
    public bool HasNoPlannerSpecies => HasProgress && PlannerSpecies.Count == 0;

    /// <summary>
    /// Gets or sets the species highlighted in the Planner's list: the last one opened in the Pokédex screen, or the
    /// one moved to with the keyboard.
    /// </summary>
    public SpeciesStateViewModel? SelectedPlannerSpecies
    {
        get => selectedPlannerSpecies;
        set => SetProperty(ref selectedPlannerSpecies, value);
    }

    /// <summary>
    /// Gets a value indicating whether the selected goal shows the region map and the list of places beside its species.
    /// </summary>
    public bool ShowsPlannerPlaces => ActiveGoal?.Goal is SpeciesGoal.Place or SpeciesGoal.CatchableNow;

    /// <summary>
    /// Shows a species in the Pokédex screen, clearing the search and filters when they hide it.
    /// </summary>
    /// <param name="speciesId">The species to show.</param>
    /// <returns><see langword="true"/> when the species is selected; <see langword="false"/> when the current Pokédex view doesn't list it.</returns>
    public bool OpenInPokedex(int speciesId)
    {
        ShowsPokedex = true;
        return SelectEvolutionStage(speciesId);
    }

    /// <summary>
    /// Gets the name a screen reader announces for the Turn on button of the hidden-species note: the option it turns on.
    /// </summary>
    public string TurnOnHiddenSpeciesAccessibleName => ShowAllSpeciesData ? UiText.TurnOnShowUnseenSpecies : UiText.TurnOnShowAllSpeciesData;

    /// <summary>
    /// Turns on the option that keeps missing species out of the Planner: "Show all species data" first, then "Show
    /// unseen Pokémon".
    /// </summary>
    public void TurnOnHiddenSpecies()
    {
        if (!ShowAllSpeciesData)
        {
            ShowAllSpeciesData = true;
        }
        else
        {
            ShowUnseenSpecies = true;
        }
    }

    // The goals apply only on the Planner screen, so the Pokédex screen lists every species and loads no rates.
    private SpeciesGoalOption? ActiveGoal => ShowsPlanner ? selectedGoal : null;

    private SpeciesGoalOption[] GetGoals(SpeciesGoalGroup group) => Goals.Where(goal => goal.Group == group).ToArray();

    /// <summary>
    /// Gets a value indicating whether the type filter shows as a chip in the list toolbar.
    /// </summary>
    public bool ShowsTypeChip => HasTypeFilter && addedFilters.Contains(SpeciesFilterChip.Type);

    /// <summary>
    /// Gets a value indicating whether the generation filter shows as a chip in the list toolbar.
    /// </summary>
    public bool ShowsGenerationChip => HasGenerationFilter && addedFilters.Contains(SpeciesFilterChip.Generation);

    /// <summary>
    /// Gets a value indicating whether the move filter shows as a chip in the list toolbar.
    /// </summary>
    public bool ShowsMoveChip => HasMoveFilter && addedFilters.Contains(SpeciesFilterChip.Move);

    /// <summary>
    /// Gets a value indicating whether the ability filter shows as a chip in the list toolbar.
    /// </summary>
    public bool ShowsAbilityChip => HasAbilityFilter && addedFilters.Contains(SpeciesFilterChip.Ability);

    /// <summary>
    /// Gets a value indicating whether the Filter menu offers the type filter.
    /// </summary>
    public bool CanAddTypeFilter => HasTypeFilter && !ShowsTypeChip;

    /// <summary>
    /// Gets a value indicating whether the Filter menu offers the generation filter.
    /// </summary>
    public bool CanAddGenerationFilter => HasGenerationFilter && !ShowsGenerationChip;

    /// <summary>
    /// Gets a value indicating whether the Filter menu offers the move filter.
    /// </summary>
    public bool CanAddMoveFilter => HasMoveFilter && !ShowsMoveChip;

    /// <summary>
    /// Gets a value indicating whether the Filter menu offers the ability filter.
    /// </summary>
    public bool CanAddAbilityFilter => HasAbilityFilter && !ShowsAbilityChip;

    /// <summary>
    /// Gets a value indicating whether the Filter button has a filter to add.
    /// </summary>
    public bool CanAddFilter =>
        CanAddTypeFilter || CanAddGenerationFilter || CanAddMoveFilter || CanAddAbilityFilter;

    /// <summary>
    /// Shows a filter as a chip in the list toolbar, where its drop-down chooses the value.
    /// </summary>
    /// <param name="filter">The filter to add.</param>
    public void AddFilter(SpeciesFilterChip filter)
    {
        if (addedFilters.Add(filter))
        {
            NotifyFilterChips();
        }
    }

    /// <summary>
    /// Removes a filter's chip and stops filtering the list by it.
    /// </summary>
    /// <param name="filter">The filter to remove.</param>
    public void RemoveFilter(SpeciesFilterChip filter)
    {
        switch (filter)
        {
            case SpeciesFilterChip.Type:
                SelectedTypeFilter = TypeFilters[0];
                break;
            case SpeciesFilterChip.Generation:
                SelectedGenerationFilter = GenerationFilters[0];
                break;
            case SpeciesFilterChip.Move:
                SelectedMoveFilter = MoveFilters[0];
                break;
            case SpeciesFilterChip.Ability:
                SelectedAbilityFilter = AbilityFilters[0];
                break;
        }

        if (addedFilters.Remove(filter))
        {
            NotifyFilterChips();
        }
    }

    private void NotifyFilterChips()
    {
        OnPropertyChanged(nameof(ShowsTypeChip));
        OnPropertyChanged(nameof(ShowsGenerationChip));
        OnPropertyChanged(nameof(ShowsMoveChip));
        OnPropertyChanged(nameof(ShowsAbilityChip));
        OnPropertyChanged(nameof(CanAddTypeFilter));
        OnPropertyChanged(nameof(CanAddGenerationFilter));
        OnPropertyChanged(nameof(CanAddMoveFilter));
        OnPropertyChanged(nameof(CanAddAbilityFilter));
        OnPropertyChanged(nameof(CanAddFilter));
    }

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

                ApplySearch();
            }
        }
    }

    /// <summary>
    /// Gets the places of the save's game with missing species that the catch planner can show, each with its count,
    /// in the game's order of its locations. The list is empty unless the Planner shows the Missing by place or
    /// Catchable now goal.
    /// </summary>
    public IReadOnlyList<MissingPlaceOption> Places
    {
        get => missingPlaces;
        private set
        {
            if (SetProperty(ref missingPlaces, value))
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
                ApplySearch();
            }
        }
    }

    /// <summary>
    /// Gets the region map that the Missing by place and Catchable now goals show beside their places, colored by the
    /// number of species in each place, or <see langword="null"/> when no such goal is shown or the save's region has no map.
    /// </summary>
    public MissingSpeciesMap? PlannerMap
    {
        get => plannerMap;
        private set
        {
            if (SetProperty(ref plannerMap, value))
            {
                OnPropertyChanged(nameof(HasPlannerMap));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the catch planner's region map is shown.
    /// </summary>
    public bool HasPlannerMap => PlannerMap is not null;

    /// <summary>
    /// Selects the place of a line or stop clicked on the catch planner's region map. When several places share it, the
    /// one with the most missing species is selected.
    /// </summary>
    /// <param name="locationIds">The location numbers of the line or stop.</param>
    /// <returns><see langword="true"/> when one of the locations has missing species.</returns>
    public bool SelectPlaceOnMap(IReadOnlyList<int> locationIds)
    {
        ArgumentNullException.ThrowIfNull(locationIds);

        if (PlannerMap?.FindPlace(locationIds) is not { } place)
        {
            return false;
        }

        SelectedPlace = place;
        return true;
    }

    /// <summary>
    /// Gets the games the player chooses between when the save doesn't record which game of its family created it:
    /// either game first, then each game.
    /// </summary>
    public IReadOnlyList<SpeciesListOption<SaveGame?>> GameChoices
    {
        get => gameChoices;
        private set
        {
            if (SetProperty(ref gameChoices, value))
            {
                OnPropertyChanged(nameof(HasGameChoices));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the player can choose the save's game.
    /// </summary>
    public bool HasGameChoices => GameChoices.Count > 1;

    /// <summary>
    /// Gets or sets the chosen game of a save that doesn't record its game, which limits the areas, evolutions, and
    /// catch planner to that game's. The choice is remembered for the save.
    /// </summary>
    public SpeciesListOption<SaveGame?>? SelectedGameChoice
    {
        get => selectedGameChoice;
        set
        {
            if (value is not null && SetProperty(ref selectedGameChoice, value))
            {
                ApplyGameChoice(value.Value);
            }
        }
    }

    /// <summary>
    /// Gets the note on the missing species of the current view that the display options keep out of the catch planner,
    /// for example "3 more with Show all species data", or an empty string when none are or no planner goal is selected.
    /// </summary>
    public string PlannerHiddenNote
    {
        get => plannerHiddenNote;
        private set
        {
            if (SetProperty(ref plannerHiddenNote, value))
            {
                OnPropertyChanged(nameof(HasPlannerHiddenNote));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the catch planner hides species because of the display options.
    /// </summary>
    public bool HasPlannerHiddenNote => PlannerHiddenNote.Length > 0;

    /// <summary>
    /// Gets the legend below the catch planner's region map, which follows what the selected goal counts.
    /// </summary>
    public string PlannerMapLegend => ActiveGoal?.Goal == SpeciesGoal.CatchableNow ? UiText.CatchableNowMapLegend : UiText.PlannerMapLegend;

    /// <summary>
    /// Gets the note above the list of the Catchable now and Missing by place goals: the game's time of day or season by the computer's clock,
    /// the progress of loading the encounter rates, and how many species' rates couldn't be loaded. It is an empty
    /// string when the goal isn't selected or has nothing to say.
    /// </summary>
    public string PlannerClockNote
    {
        get => plannerClockNote;
        private set
        {
            if (SetProperty(ref plannerClockNote, value))
            {
                OnPropertyChanged(nameof(HasPlannerClockNote));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the Catchable now goal has a note to show.
    /// </summary>
    public bool HasPlannerClockNote => PlannerClockNote.Length > 0;

    /// <summary>
    /// Gets the task that completes when the most recent load of the Catchable now goal's encounter rates is applied.
    /// </summary>
    internal Task PlannerRatesLoaded { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets the task that completes when the most recent species index has been applied to the catch planner goals.
    /// </summary>
    internal Task GameIndexApplied { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets the task that completes when the species indexes of the added saves, which the In my games and In my other
    /// games goals use, have been applied.
    /// </summary>
    internal Task MyGamesIndexApplied { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets the saves opened most recently, which the recent saves menu lists and the next launch reopens.
    /// </summary>
    public RecentSavesViewModel RecentSaves { get; }

    /// <summary>
    /// Gets the saves found in the save folders of common emulators, which the welcome card lists on first launch.
    /// </summary>
    public FoundSavesViewModel FoundSaves { get; } = new();

    /// <summary>
    /// Gets a value indicating whether progress has been loaded.
    /// </summary>
    public bool HasProgress
    {
        get => hasProgress;
        private set
        {
            if (SetProperty(ref hasProgress, value))
            {
                OnPropertyChanged(nameof(HasNoMatches));
                OnPropertyChanged(nameof(HasNoPlannerSpecies));
                OnPropertyChanged(nameof(HasNavigation));
            }
        }
    }

    /// <summary>
    /// Gets the save-file diagnostic summary.
    /// </summary>
    public string DiagnosticSummary
    {
        get => diagnosticSummary;
        private set => SetProperty(ref diagnosticSummary, value);
    }

    /// <summary>
    /// Gets a value indicating whether a save-file diagnostic is available.
    /// </summary>
    public bool HasDiagnostic => !string.IsNullOrEmpty(DiagnosticSummary);

    /// <summary>
    /// Gets or sets the message about an unexpected error, or an empty string when there is none to show.
    /// </summary>
    public string UnexpectedErrorMessage
    {
        get => unexpectedErrorMessage;
        set => SetProperty(ref unexpectedErrorMessage, value ?? string.Empty);
    }

    /// <summary>
    /// Gets the first line of the save button: the trainer's name, or a generic name when the save records none.
    /// </summary>
    public string SaveTitle
    {
        get => saveTitle;
        private set
        {
            if (SetProperty(ref saveTitle, value))
            {
                OnPropertyChanged(nameof(SaveButtonAccessibleName));
            }
        }
    }

    /// <summary>
    /// Gets the second line of the save button: the game, or the platform when the game isn't known, and the trainer ID,
    /// for example "FireRed or LeafGreen · ID 31415".
    /// </summary>
    public string SaveDetail
    {
        get => saveDetail;
        private set
        {
            if (SetProperty(ref saveDetail, value))
            {
                OnPropertyChanged(nameof(SaveButtonAccessibleName));
            }
        }
    }

    /// <summary>
    /// Gets the name a screen reader announces for the save button: what it shows, and that it opens the save menu.
    /// </summary>
    public string SaveButtonAccessibleName =>
        string.Format(CultureInfo.CurrentCulture, UiText.SaveButtonAccessibleFormat, SaveTitle, SaveDetail);

    /// <summary>
    /// Gets the local path of the open save, which the save menu shows, or <see langword="null"/> when it has none.
    /// </summary>
    public string? SavePath
    {
        get => savePath;
        private set
        {
            if (SetProperty(ref savePath, value))
            {
                OnPropertyChanged(nameof(HasSavePath));
                UpdateOtherRecentSaves();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the open save has a local path to show.
    /// </summary>
    public bool HasSavePath => SavePath is not null;

    /// <summary>
    /// Gets the recent saves that the save menu offers: every remembered save except the open one, the latest first.
    /// </summary>
    public IReadOnlyList<RecentSaveViewModel> OtherRecentSaves
    {
        get => otherRecentSaves;
        private set
        {
            if (SetProperty(ref otherRecentSaves, value))
            {
                OnPropertyChanged(nameof(HasOtherRecentSaves));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the save menu lists any recent save.
    /// </summary>
    public bool HasOtherRecentSaves => OtherRecentSaves.Count > 0;

    /// <summary>
    /// Gets the saves the player added to their games, which All my games combines.
    /// </summary>
    public MyGamesViewModel MyGames { get; }

    /// <summary>
    /// Gets a value indicating whether the save menu offers All my games, which needs two or more added saves.
    /// </summary>
    public bool HasAllMyGames => MyGames.Saves.Count >= 2;

    /// <summary>
    /// Gets the number of added saves below All my games in the save menu, for example "4 saves".
    /// </summary>
    public string MyGamesCountText => string.Format(CultureInfo.CurrentCulture, UiText.SaveCountFormat, MyGames.Saves.Count);

    /// <summary>
    /// Gets the name a screen reader announces for the All my games menu item, for example "All my games — 4 saves".
    /// </summary>
    public string AllMyGamesAccessibleName =>
        string.Format(CultureInfo.CurrentCulture, UiText.RecentSaveFormat, UiText.AllMyGames, MyGamesCountText);

    /// <summary>
    /// Gets a value indicating whether the combined collection of the player's games is shown instead of one save.
    /// </summary>
    public bool ShowsAllMyGames => shownGames is not null;

    /// <summary>
    /// Gets the added saves that the save menu offers below All my games: every added save except the open one.
    /// </summary>
    public IReadOnlyList<RecentSaveViewModel> OtherMyGames
    {
        get => otherMyGames;
        private set => SetProperty(ref otherMyGames, value);
    }

    /// <summary>
    /// Gets a value indicating whether the save menu offers Add to my games: the open save has a local path and isn't added.
    /// </summary>
    public bool CanAddToMyGames => !ShowsAllMyGames && SavePath is { } path && !MyGames.Contains(path);

    /// <summary>
    /// Gets a value indicating whether the save menu offers Remove from my games: the open save is added.
    /// </summary>
    public bool CanRemoveFromMyGames => !ShowsAllMyGames && SavePath is { } path && MyGames.Contains(path);

    /// <summary>
    /// Adds the open save to the player's games, and says so in the status line.
    /// </summary>
    public void AddToMyGames()
    {
        if (CanAddToMyGames && SavePath is { } path)
        {
            MyGames.Add(path);
            StatusMessage = string.Format(CultureInfo.CurrentCulture, UiText.AddedToMyGamesFormat, Path.GetFileName(path));
        }
    }

    /// <summary>
    /// Removes the open save from the player's games, and says so in the status line.
    /// </summary>
    public void RemoveFromMyGames()
    {
        if (CanRemoveFromMyGames && SavePath is { } path)
        {
            MyGames.Remove(path);
            StatusMessage = string.Format(CultureInfo.CurrentCulture, UiText.RemovedFromMyGamesFormat, Path.GetFileName(path));
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether FullDex watches the open save's file for changes, which the status line says.
    /// </summary>
    public bool IsWatchingSave
    {
        get => isWatchingSave;
        set => SetProperty(ref isWatchingSave, value);
    }

    /// <summary>
    /// Gets the shortcut that focuses the search box, shown inside it: Cmd+F on macOS and Ctrl+F elsewhere.
    /// </summary>
    public static string SearchShortcutHint => OperatingSystem.IsMacOS() ? UiText.SearchShortcutMac : UiText.SearchShortcut;

    /// <summary>
    /// Gets the shortcut that opens the file picker, shown in the save menu: Cmd+O on macOS and Ctrl+O elsewhere.
    /// </summary>
    public static string OpenSaveShortcutHint => OperatingSystem.IsMacOS() ? UiText.OpenSaveShortcutMac : UiText.OpenSaveShortcut;

    /// <summary>
    /// Gets the number of caught species in the current Pokédex view.
    /// </summary>
    public int CaughtCount
    {
        get => caughtCount;
        private set
        {
            if (SetProperty(ref caughtCount, value))
            {
                OnPropertyChanged(nameof(SeenOnlyCount));
            }
        }
    }

    /// <summary>
    /// Gets the number of seen species in the current Pokédex view, caught species included.
    /// </summary>
    public int SeenCount
    {
        get => seenCount;
        private set
        {
            if (SetProperty(ref seenCount, value))
            {
                OnPropertyChanged(nameof(SeenOnlyCount));
            }
        }
    }

    /// <summary>
    /// Gets the number of species of the current view that are seen but not caught, which the progress bar shows after the caught ones.
    /// </summary>
    public int SeenOnlyCount => Math.Max(0, SeenCount - CaughtCount);

    /// <summary>
    /// Gets the number of species in the current Pokédex view.
    /// </summary>
    public int ViewTotal
    {
        get => viewTotal;
        private set
        {
            if (SetProperty(ref viewTotal, value))
            {
                OnPropertyChanged(nameof(CompletionTotalText));
            }
        }
    }

    /// <summary>
    /// Gets the share of caught species in the current view, for example "41%".
    /// </summary>
    public string CompletionText
    {
        get => completionText;
        private set => SetProperty(ref completionText, value);
    }

    /// <summary>
    /// Gets the size of the current view after the completion, for example "of 386".
    /// </summary>
    public string CompletionTotalText => string.Format(CultureInfo.CurrentCulture, UiText.CompletionTotalFormat, ViewTotal);

    /// <summary>
    /// Gets the progress readout as one sentence for a screen reader, for example "158 caught, 201 seen, 41% of 386".
    /// </summary>
    public string ProgressAccessibleName => string.Format(
        CultureInfo.CurrentCulture,
        UiText.ProgressAccessibleFormat,
        CaughtCount,
        SeenCount,
        CompletionText,
        ViewTotal);

    /// <summary>
    /// Records the local path of the save that was just opened, or <see langword="null"/> when the platform gave none.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    public void SetSavePath(string? path) => SavePath = path;

    /// <summary>
    /// Gets the per-species progress rows.
    /// </summary>
    public IReadOnlyList<SpeciesStateViewModel> Species
    {
        get => species;
        private set => SetProperty(ref species, value);
    }

    /// <summary>
    /// Gets or sets the message shown in the status bar.
    /// </summary>
    public string StatusMessage
    {
        get => statusMessage;
        set => SetProperty(ref statusMessage, value ?? string.Empty);
    }

    /// <summary>
    /// Gets the Pokédexes the species list can show: the national Pokédex and, when the save's game is known, each of its
    /// regional Pokédexes.
    /// </summary>
    public IReadOnlyList<PokedexViewOption> PokedexViews
    {
        get => pokedexViews;
        private set
        {
            if (SetProperty(ref pokedexViews, value))
            {
                OnPropertyChanged(nameof(HasRegionalPokedex));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the loaded save has at least one regional Pokédex to switch to.
    /// </summary>
    public bool HasRegionalPokedex => PokedexViews.Count > 1;

    /// <summary>
    /// Gets or sets the Pokédex shown in the species list.
    /// </summary>
    public PokedexViewOption? SelectedPokedexView
    {
        get => selectedPokedexView;
        set
        {
            if (value is not null && SetProperty(ref selectedPokedexView, value))
            {
                PokedexViewChange = ApplyPokedexViewAsync(value);
            }
        }
    }

    /// <summary>
    /// Gets the task that completes when the most recent Pokédex view change has been applied.
    /// </summary>
    internal Task PokedexViewChange { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets the task that builds the index of every species' locations and evolutions in the loaded save's game, in the
    /// background after the save is shown.
    /// </summary>
    /// <remarks>
    /// The task returns <see langword="null"/> when no save is loaded, the save has no game family, or no game data
    /// provider is available. Opening another save cancels the build, and its task is then canceled.
    /// </remarks>
    internal Task<SpeciesGameIndex?> GameIndex { get; private set; } = Task.FromResult<SpeciesGameIndex?>(null);

    /// <summary>
    /// Gets the species rows that match the search text and the state filter.
    /// </summary>
    public IReadOnlyList<SpeciesStateViewModel> VisibleSpecies
    {
        get => visibleSpecies;
        private set
        {
            if (SetProperty(ref visibleSpecies, value))
            {
                OnPropertyChanged(nameof(HasNoMatches));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether progress is loaded but no species matches the search and filter.
    /// </summary>
    public bool HasNoMatches => HasProgress && VisibleSpecies.Count == 0;

    /// <summary>
    /// Gets or sets the species name or number to search for.
    /// </summary>
    public string SearchText
    {
        get => searchText;
        set
        {
            if (SetProperty(ref searchText, value ?? string.Empty))
            {
                ApplySearch();
            }
        }
    }

    /// <summary>
    /// Gets the state filters offered in the search bar.
    /// </summary>
    public IReadOnlyList<SpeciesStateFilterOption> StateFilters { get; }

    /// <summary>
    /// Gets or sets the state filter applied to the species list.
    /// </summary>
    public SpeciesStateFilterOption? SelectedStateFilter
    {
        get => selectedStateFilter;
        set
        {
            if (value is not null && SetProperty(ref selectedStateFilter, value))
            {
                ApplySearch();
            }
        }
    }

    /// <summary>
    /// Gets or sets the species shown in the detail panel.
    /// </summary>
    public SpeciesStateViewModel? SelectedSpecies
    {
        get => selectedSpecies;
        set
        {
            if (SetProperty(ref selectedSpecies, value))
            {
                RefreshSelectedSpeciesInfo();
            }
        }
    }

    /// <summary>
    /// Gets the Pokédex entry shown in the info card of the selected species.
    /// </summary>
    public SpeciesInfoViewModel SelectedSpeciesInfo
    {
        get => selectedSpeciesInfo;
        private set => SetProperty(ref selectedSpeciesInfo, value);
    }

    /// <summary>
    /// Gets the base stats shown in the Stats tab, or <see langword="null"/> when the selected species doesn't show them.
    /// </summary>
    public SpeciesStatsViewModel? SelectedSpeciesStats
    {
        get => selectedSpeciesStats;
        private set => SetProperty(ref selectedSpeciesStats, value);
    }

    /// <summary>
    /// Gets the type effectiveness shown in the Stats tab, or <see langword="null"/> when the selected species doesn't show it.
    /// </summary>
    public SpeciesTypeEffectivenessViewModel? SelectedSpeciesTypeEffectiveness
    {
        get => selectedSpeciesTypeEffectiveness;
        private set => SetProperty(ref selectedSpeciesTypeEffectiveness, value);
    }

    /// <summary>
    /// Gets the Area tab, which loads encounter chances while it's open.
    /// </summary>
    public AreaTabViewModel AreaTab { get; }

    /// <summary>
    /// Gets the Moves tab, which loads move power and categories while it's open.
    /// </summary>
    public MovesTabViewModel MovesTab { get; }

    /// <summary>
    /// Gets the evolution family shown in the Evolution tab, or <see langword="null"/> when the selected species doesn't show it.
    /// </summary>
    public SpeciesEvolutionViewModel? SelectedSpeciesEvolution
    {
        get => selectedSpeciesEvolution;
        private set => SetProperty(ref selectedSpeciesEvolution, value);
    }

    /// <summary>
    /// Gets the reference data rows of the Info tab, shown below the Pokédex description.
    /// </summary>
    public InfoTabViewModel InfoTab { get; }

    /// <summary>
    /// Gets the forms of the selected species shown in the Forms tab.
    /// </summary>
    public FormsTabViewModel FormsTab { get; }

    /// <summary>
    /// Gets the tabs of the detail panel that have data for the selected species, in display order.
    /// </summary>
    public IReadOnlyList<SpeciesDetailTabOption> DetailTabs
    {
        get => detailTabs;
        private set => SetProperty(ref detailTabs, value);
    }

    /// <summary>
    /// Gets or sets the tab shown in the detail panel.
    /// </summary>
    /// <remarks>
    /// The chosen tab stays selected when the species changes, so species can be compared. When the new species
    /// doesn't have that tab, the first tab is shown until a species that has it is selected again.
    /// </remarks>
    public SpeciesDetailTabOption? SelectedDetailTab
    {
        get => selectedDetailTab;
        set
        {
            if (value is null || !DetailTabs.Contains(value))
            {
                return;
            }

            preferredDetailTab = value.Tab;
            SetSelectedDetailTab(value);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the Info tab is shown in the detail panel.
    /// </summary>
    public bool IsInfoTabSelected => SelectedDetailTab?.Tab == SpeciesDetailTab.Info;

    /// <summary>
    /// Gets a value indicating whether the Stats tab is shown in the detail panel.
    /// </summary>
    public bool IsStatsTabSelected => SelectedDetailTab?.Tab == SpeciesDetailTab.Stats;

    /// <summary>
    /// Gets a value indicating whether the Area tab is shown in the detail panel.
    /// </summary>
    public bool IsAreaTabSelected => SelectedDetailTab?.Tab == SpeciesDetailTab.Area;

    /// <summary>
    /// Gets a value indicating whether the Moves tab is shown in the detail panel.
    /// </summary>
    public bool IsMovesTabSelected => SelectedDetailTab?.Tab == SpeciesDetailTab.Moves;

    /// <summary>
    /// Gets the task that completes when the move power and categories of the Moves tab have been shown.
    /// </summary>
    internal Task MovesChange { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets the task that completes when the encounter chances of the Area tab have been shown.
    /// </summary>
    internal Task AreaChange { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets a value indicating whether the Evolution tab is shown in the detail panel.
    /// </summary>
    public bool IsEvolutionTabSelected => SelectedDetailTab?.Tab == SpeciesDetailTab.Evolution;

    /// <summary>
    /// Gets a value indicating whether the Forms tab is shown in the detail panel.
    /// </summary>
    public bool IsFormsTabSelected => SelectedDetailTab?.Tab == SpeciesDetailTab.Forms;

    /// <summary>
    /// Gets the task that completes when the entry and ability names of the most recently selected species have been shown.
    /// </summary>
    internal Task SpeciesInfoChange { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets or sets how long a species must stay selected before its entry is downloaded, so moving through the list doesn't send a request per row.
    /// </summary>
    internal TimeSpan SpeciesInfoDownloadDelay
    {
        get => speciesInfoDownloadDelay;
        set
        {
            speciesInfoDownloadDelay = value;
            InfoTab.DownloadDelay = value;
            MovesTab.DownloadDelay = value;
            AreaTab.DownloadDelay = value;
        }
    }

    /// <summary>
    /// Gets the color themes offered in the settings menu: System, Light, and Dark.
    /// </summary>
    public IReadOnlyList<SpeciesListOption<AppTheme>> Themes { get; }

    /// <summary>
    /// Gets or sets the chosen color theme, which is remembered between launches.
    /// </summary>
    /// <remarks>
    /// The window applies the theme. Clearing the choice, as a list does when it loses its items, keeps the current theme.
    /// </remarks>
    public SpeciesListOption<AppTheme>? SelectedTheme
    {
        get => selectedTheme;
        set
        {
            if (value is not null && SetProperty(ref selectedTheme, value))
            {
                OnPropertyChanged(nameof(Theme));
                SavePreferences();
            }
        }
    }

    /// <summary>
    /// Gets the chosen color theme.
    /// </summary>
    public AppTheme Theme => selectedTheme.Value;

    /// <summary>
    /// Gets or sets a value indicating whether the species show as a grid of tiles instead of a list, which is
    /// remembered between launches.
    /// </summary>
    public bool ShowsSpeciesGrid
    {
        get => showsSpeciesGrid;
        set
        {
            if (SetProperty(ref showsSpeciesGrid, value))
            {
                OnPropertyChanged(nameof(ShowsSpeciesList));
                SavePreferences();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the species show as a list. Setting it to <see langword="false"/> does
    /// nothing, because the view switch only ever chooses a view.
    /// </summary>
    public bool ShowsSpeciesList
    {
        get => !showsSpeciesGrid;
        set
        {
            if (value)
            {
                ShowsSpeciesGrid = false;
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the names and sprites of unseen species are shown.
    /// </summary>
    public bool ShowUnseenSpecies
    {
        get => showUnseenSpecies;
        set
        {
            if (SetProperty(ref showUnseenSpecies, value))
            {
                ApplyUnseenVisibility();
                RefreshSelectedSpeciesInfo();
                SavePreferences();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether species that aren't caught show their Pokédex entry and reference data.
    /// </summary>
    /// <remarks>
    /// The option never reveals a species shown as <c>?????</c>. <see cref="ShowUnseenSpecies"/> controls that.
    /// </remarks>
    public bool ShowAllSpeciesData
    {
        get => showAllSpeciesData;
        set
        {
            if (SetProperty(ref showAllSpeciesData, value))
            {
                foreach (var row in Species)
                {
                    row.SetShowAllSpeciesData(value);
                }

                OnPropertyChanged(nameof(TurnOnHiddenSpeciesAccessibleName));

                // The type filter and order use only the types the detail panel shows.
                ApplySearch();
                RefreshSelectedSpeciesInfo();
                SavePreferences();
            }
        }
    }

    /// <summary>
    /// Selects the next or previous tab of the detail panel, wrapping around at either end.
    /// </summary>
    /// <param name="forward"><see langword="true"/> to select the next tab; <see langword="false"/> to select the previous one.</param>
    /// <returns><see langword="true"/> when a tab is selected; <see langword="false"/> when the panel has no tabs.</returns>
    public bool SelectAdjacentDetailTab(bool forward)
    {
        var adjacent = SpeciesDetailTabOption.Adjacent(DetailTabs, SelectedDetailTab, forward);
        SelectedDetailTab = adjacent;
        return adjacent is not null;
    }

    /// <summary>
    /// Selects a species in the Pokédex list, clearing the search and filters when they hide it, as selecting an evolution stage does.
    /// </summary>
    /// <param name="speciesId">The species to select.</param>
    /// <returns><see langword="true"/> when the species is selected; <see langword="false"/> when the current Pokédex view doesn't list it.</returns>
    public bool SelectEvolutionStage(int speciesId)
    {
        if (viewSpecies.FirstOrDefault(row => row.SpeciesId == speciesId) is not { } row)
        {
            return false;
        }

        if (!VisibleSpecies.Contains(row))
        {
            SearchText = string.Empty;
            SelectedStateFilter = StateFilters[0];
            SelectedTypeFilter = TypeFilters[0];
            SelectedGenerationFilter = GenerationFilters[0];
            SelectedMoveFilter = MoveFilters[0];
            SelectedAbilityFilter = AbilityFilters[0];
        }

        SelectedSpecies = row;
        return true;
    }

    /// <summary>
    /// Displays progress from a parsed save-file result.
    /// </summary>
    /// <param name="result">The parsed save-file result.</param>
    public void ShowProgress(SaveFileReadResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        loadedSave = LoadedSave.Open(result, chosenGames, saveHistoryStore, loadedSave);
        SetShownGames(null);
        otherGames = null;
        UpdateGameChoices(loadedSave);
        UpdateSaveButton(result);
        ShowNewProgress(result.Progress);
    }

    /// <summary>
    /// Shows the combined collection of the player's games, All my games, in place of the open save.
    /// </summary>
    /// <remarks>
    /// The saves aren't recorded in the save history, because the combined collection shows no changes since the last
    /// session. The species show the data of the game of the most recent generation among the saves.
    /// </remarks>
    /// <param name="saves">The added saves that could be read, each with its local path, in the order they were added.</param>
    /// <returns><see langword="true"/> when the collection is shown; <see langword="false"/> when no save was given.</returns>
    public bool ShowAllMyGames(IReadOnlyList<(string Path, SaveFileReadResult Result)> saves)
    {
        ArgumentNullException.ThrowIfNull(saves);
        if (saves.Count == 0)
        {
            return false;
        }

        var games = new SaveCollection(RecentSavesViewModel.PathComparer);
        foreach (var (path, result) in saves)
        {
            games.Add(path, LoadedSave.Open(result, chosenGames, historyStore: null));
        }

        SetShownGames(games);
        SavePath = null;
        GameChoices = [];
        selectedGameChoice = null;
        OnPropertyChanged(nameof(SelectedGameChoice));
        otherGames = null;
        ShowCombinedProgress();
        return true;
    }

    /// <summary>
    /// Gives the other added saves, so that the Planner's From other games or events goal becomes In my other games:
    /// the missing species the open save can't get but another added save can.
    /// </summary>
    /// <remarks>
    /// The species index of each save's game is built in the background. The saves are ignored while All my games is
    /// shown, and the open save is left out when it's among them.
    /// </remarks>
    /// <param name="saves">The other added saves that could be read, each with its local path, in the order they were added.</param>
    public void ShowMyOtherGames(IReadOnlyList<(string Path, SaveFileReadResult Result)> saves)
    {
        ArgumentNullException.ThrowIfNull(saves);
        if (ShowsAllMyGames || loadedSave is null)
        {
            return;
        }

        var games = new SaveCollection(RecentSavesViewModel.PathComparer);
        foreach (var (path, result) in saves.Where(save => SavePath is null || !RecentSavesViewModel.PathComparer.Equals(save.Path, SavePath)))
        {
            games.Add(path, LoadedSave.Open(result, chosenGames, historyStore: null));
        }

        otherGames = games.Saves.Count > 0 ? games : null;
        BuildMyGamesIndexes();
        ApplySearch();
    }

    /// <summary>
    /// Updates All my games after one of its saves is read again, keeping the search, filter, selection, and tab.
    /// </summary>
    /// <remarks>
    /// Species caught since the save was read aren't tagged "NEW", because each save keeps its own history. When the read
    /// changes which game the species take their data from, or how many species the collection tracks, the collection is
    /// shown anew.
    /// </remarks>
    /// <param name="path">The save's local path.</param>
    /// <param name="result">The save as it was read again.</param>
    public void ReloadMyGamesSave(string path, SaveFileReadResult result)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(result);
        if (shownGames is not { } games || !games.Contains(path))
        {
            return;
        }

        var previousData = dataSave?.Save.Family;
        games.Add(path, LoadedSave.Open(result, chosenGames, historyStore: null));
        dataSave = FindDataSave(games);
        BuildMyGamesIndexes();
        var progress = games.CombineProgress();
        if (dataSave?.Save.Family != previousData || progress.TotalSpecies != Species.Count)
        {
            ShowCombinedProgress();
            return;
        }

        UpdateProgress(progress, marksNewlyCaught: false);
    }

    private void ShowCombinedProgress()
    {
        var games = shownGames!;
        dataSave = FindDataSave(games);
        var culture = CultureInfo.CurrentCulture;
        SaveTitle = UiText.AllMyGames;
        SaveDetail = string.Format(culture, UiText.SaveCountFormat, games.Saves.Count);
        ShowNewProgress(games.CombineProgress());
    }

    // The species show their data as the game of the most recent generation has it, the first added among equals.
    private static CollectedSave? FindDataSave(SaveCollection games) =>
        games.Saves.Where(save => save.Save.Family is not null).MaxBy(save => save.Save.Family!.Value.GetGeneration());

    private void SetShownGames(SaveCollection? games)
    {
        if (shownGames is null && games is null)
        {
            return;
        }

        shownGames = games;
        dataSave = games is null ? null : FindDataSave(games);
        OnPropertyChanged(nameof(ShowsAllMyGames));
        UpdateOtherRecentSaves();
    }

    // The family whose reference data the detail panel shows: the open save's, or in All my games the data save's.
    private GameFamily? DataFamily => shownGames is null ? loadedSave?.Family : dataSave?.Save.Family;

    // The single game whose reference data the detail panel shows, when it's known.
    private SaveGame? DataGame => shownGames is null ? loadedSave?.Game : dataSave?.Save.Game;

    private void ShowNewProgress(PokedexProgress progress)
    {
        SetDiagnosticSummary(string.Empty);
        HasProgress = true;
        var family = DataFamily;
        var rows = CreateSpeciesRows(progress, speciesNameProvider, speciesId => GetRegionalForm(speciesId, family));
        if (family is { } rowFamily && gameDataProvider is not null)
        {
            foreach (var row in rows)
            {
                row.SetTypes(gameDataProvider.GetTypes(row.SpeciesId, rowFamily));
            }
        }

        foreach (var row in rows)
        {
            row.SetShowAllSpeciesData(ShowAllSpeciesData);
            row.SetForms(progress.Forms.GetValueOrDefault(row.SpeciesId));
        }

        Species = rows;
        ResetListTools(progress);
        CancelPokedexViewLoad();
        // All my games uses the National Pokédex, because the saves' regional Pokédexes differ.
        PokedexViews = !ShowsAllMyGames && family is { } viewFamily && regionalPokedexProvider is not null
            ? PokedexViewOption.Create(viewFamily.GetRegionalPokedexes())
            : PokedexViewOption.Create([]);
        selectedPokedexView = PokedexViews[0];
        OnPropertyChanged(nameof(SelectedPokedexView));
        PokedexViewChange = Task.CompletedTask;
        viewSpecies = rows;
        viewPokedex = null;
        gameIndex = null;
        FindReadyEvolutions();
        BuildGameIndex();
        UpdateSummaries();
        spriteLoadCancellation?.Cancel();
        spriteLoadCancellation?.Dispose();
        spriteLoadCancellation = new CancellationTokenSource();
        unseenSpritesRequested = false;
        ApplyUnseenVisibility();
        BackgroundTask.Observe(LoadSpritesAsync(rows.Where(row => !row.IsNotSeen), spriteLoadCancellation.Token));
    }

    /// <summary>
    /// Gets how many more species of the current view are seen than when the save was last read in an earlier session,
    /// for example "+10", or an empty string when none are.
    /// </summary>
    public string SeenChangeText
    {
        get => seenChangeText;
        private set
        {
            if (SetProperty(ref seenChangeText, value))
            {
                OnPropertyChanged(nameof(HasSeenChange));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether more species are seen than in the last session.
    /// </summary>
    public bool HasSeenChange => SeenChangeText.Length > 0;

    /// <summary>
    /// Gets how many more species of the current view are caught than when the save was last read in an earlier session,
    /// for example "+6", or an empty string when none are.
    /// </summary>
    public string CaughtChangeText
    {
        get => caughtChangeText;
        private set
        {
            if (SetProperty(ref caughtChangeText, value))
            {
                OnPropertyChanged(nameof(HasCaughtChange));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether more species are caught than in the last session.
    /// </summary>
    public bool HasCaughtChange => CaughtChangeText.Length > 0;

    /// <summary>
    /// Gets a sentence that describes what changed since the save was last read in an earlier session, for example
    /// "Since you last opened this save: 6 more caught, 10 more seen.", or an empty string when nothing did.
    /// </summary>
    public string ChangeSinceLastSession
    {
        get => changeSinceLastSession;
        private set => SetProperty(ref changeSinceLastSession, value);
    }

    /// <summary>
    /// Gets the species of the current Pokédex view that aren't caught, in list order, ignoring the search and state filter.
    /// </summary>
    public IReadOnlyList<SpeciesStateViewModel> MissingSpecies => viewSpecies.Where(row => !row.IsCaught).ToArray();

    /// <summary>
    /// Updates the list after the loaded save is read again, keeping the view, search, filter, selection, and tab,
    /// and highlights the species caught since the save was opened.
    /// </summary>
    /// <remarks>
    /// A save of another game or platform, for example when the file was replaced, is shown as a new save instead.
    /// </remarks>
    /// <param name="result">The save as it was read again.</param>
    /// <returns>The number of species caught since the previous read.</returns>
    public int ReloadProgress(SaveFileReadResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (loadedSave is not { } save || !save.IsSameSave(result))
        {
            ShowProgress(result);
            return 0;
        }

        save.Reload(result);
        return UpdateProgress(result.Progress, marksNewlyCaught: true);
    }

    private int UpdateProgress(PokedexProgress progress, bool marksNewlyCaught)
    {
        SetDiagnosticSummary(string.Empty);
        var newlyCaught = 0;
        var newlySeen = new List<SpeciesStateViewModel>();
        foreach (var row in Species)
        {
            var wasNotSeen = row.IsNotSeen;
            if (row.UpdateProgressState(GetProgressState(progress, row.SpeciesId), marksNewlyCaught))
            {
                newlyCaught++;
            }

            row.SetForms(progress.Forms.GetValueOrDefault(row.SpeciesId));

            if (wasNotSeen && !row.IsNotSeen && row.Sprite is null)
            {
                newlySeen.Add(row);
            }
        }

        FindReadyEvolutions();
        UpdateSummaries();
        ApplySearch();
        RefreshSelectedSpeciesInfo();
        if (spriteLoadCancellation is not null && newlySeen.Count > 0)
        {
            BackgroundTask.Observe(LoadSpritesAsync(newlySeen, spriteLoadCancellation.Token));
        }

        return newlyCaught;
    }

    /// <summary>
    /// Displays a categorized save-file diagnostic.
    /// </summary>
    /// <param name="outcome">The failed save-file read outcome.</param>
    public void ShowDiagnostic(SaveFileReadOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        if (outcome.Succeeded || outcome.DiagnosticKind is not { } kind)
        {
            SetDiagnosticSummary(string.Empty);
            return;
        }

        var message = GetDiagnosticMessage(kind);
        SetDiagnosticSummary($"{GetDiagnosticTitle(kind)}: {message}");
        StatusMessage = message;
    }

    private static List<SpeciesStateViewModel> CreateSpeciesRows(
        PokedexProgress progress,
        ISpeciesNameProvider speciesNameProvider,
        Func<int, RegionalForm?> getForm)
    {
        var rows = new List<SpeciesStateViewModel>(progress.TotalSpecies);
        for (var speciesId = 1; speciesId <= progress.TotalSpecies; speciesId++)
        {
            rows.Add(new SpeciesStateViewModel(
                speciesId,
                speciesNameProvider.GetName(speciesId)
                    ?? string.Format(UiText.SpeciesNameFormat, speciesId),
                GetProgressState(progress, speciesId),
                getForm(speciesId)));
        }

        return rows;
    }

    private static SpeciesProgressState GetProgressState(PokedexProgress progress, int speciesId) =>
        progress.CaughtSpecies.Contains(speciesId)
            ? SpeciesProgressState.Caught
            : progress.SeenSpecies.Contains(speciesId)
                ? SpeciesProgressState.Seen
                : SpeciesProgressState.NotSeen;

    private void UpdateSessionChanges()
    {
        if (ShowsAllMyGames || loadedSave is not { LastSessionProgress: not null } save)
        {
            SeenChangeText = string.Empty;
            CaughtChangeText = string.Empty;
            ChangeSinceLastSession = string.Empty;
            return;
        }

        var culture = CultureInfo.CurrentCulture;
        var (seen, caught) = save.CountChangesSinceLastSession(viewSpecies.Select(row => row.SpeciesId));
        SeenChangeText = seen > 0 ? string.Format(culture, UiText.ChangeCountFormat, seen) : string.Empty;
        CaughtChangeText = caught > 0 ? string.Format(culture, UiText.ChangeCountFormat, caught) : string.Empty;
        var parts = new List<string>(2);
        if (caught > 0)
        {
            parts.Add(string.Format(culture, UiText.CaughtSinceLastSessionFormat, caught));
        }

        if (seen > 0)
        {
            parts.Add(string.Format(culture, UiText.SeenSinceLastSessionFormat, seen));
        }

        ChangeSinceLastSession = parts.Count > 0
            ? string.Format(culture, UiText.SinceLastSessionFormat, string.Join(UiText.ListSeparator, parts))
            : string.Empty;
    }

    private void ApplyUnseenVisibility()
    {
        foreach (var row in Species)
        {
            row.SetRevealed(ShowUnseenSpecies);
        }

        if (ShowUnseenSpecies && !unseenSpritesRequested && spriteLoadCancellation is not null)
        {
            unseenSpritesRequested = true;
            BackgroundTask.Observe(LoadSpritesAsync(Species.Where(row => row.IsNotSeen), spriteLoadCancellation.Token));
        }

        ApplySearch();
        Collection.RefreshNames();
        UpdateCollectionForms();
    }

    private async Task ApplyPokedexViewAsync(PokedexViewOption option)
    {
        CancelPokedexViewLoad();
        if (option.Pokedex is not { } regionalPokedex || regionalPokedexProvider is null)
        {
            ShowView(Species, Species.Select(row => row.SpeciesId).ToArray(), null);
            return;
        }

        var cancellation = new CancellationTokenSource();
        pokedexViewCancellation = cancellation;
        var previousStatus = StatusMessage;
        StatusMessage = string.Format(UiText.LoadingRegionalPokedexFormat, option.Label);
        try
        {
            var entries = await regionalPokedexProvider.GetEntriesAsync(regionalPokedex, cancellation.Token);
            if (cancellation.IsCancellationRequested)
            {
                return;
            }

            var rowsBySpecies = Species.ToDictionary(row => row.SpeciesId);
            var regionalEntries = entries.Where(entry => rowsBySpecies.ContainsKey(entry.SpeciesId)).ToArray();
            ShowView(
                regionalEntries.Select(entry => rowsBySpecies[entry.SpeciesId]).ToArray(),
                regionalEntries.Select(entry => entry.RegionalNumber).ToArray(),
                regionalPokedex);
            StatusMessage = previousStatus;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (RegionalPokedexUnavailableException)
        {
            if (!cancellation.IsCancellationRequested)
            {
                StatusMessage = UiText.RegionalPokedexUnavailable;
                SelectedPokedexView = PokedexViews[0];
            }
        }
    }

    private async Task LoadSpeciesInfoAsync(SpeciesStateViewModel? row)
    {
        speciesInfoCancellation?.Cancel();
        speciesInfoCancellation?.Dispose();
        speciesInfoCancellation = null;

        var culture = CultureInfo.CurrentCulture;
        if (row is null || !ShowsSpeciesData(row) || speciesDetailsProvider is null)
        {
            SelectedSpeciesInfo = SpeciesInfoViewModel.Unknown(culture);
            return;
        }

        (int SpeciesId, GameFamily? Game, string Language) key =
            (row.SpeciesId, DataFamily, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        if (loadedDetails.TryGetValue(key, out var loaded))
        {
            SelectedSpeciesInfo = SpeciesInfoViewModel.FromDetails(loaded, culture);
            return;
        }

        var cancellation = new CancellationTokenSource();
        speciesInfoCancellation = cancellation;
        SelectedSpeciesInfo = SpeciesInfoViewModel.Loading();
        try
        {
            if (SpeciesInfoDownloadDelay > TimeSpan.Zero)
            {
                await Task.Delay(SpeciesInfoDownloadDelay, cancellation.Token);
            }

            var details = await speciesDetailsProvider.GetDetailsAsync(
                key.SpeciesId,
                key.Game,
                key.Language,
                GetRegionalForm(key.SpeciesId, key.Game),
                cancellation.Token);
            if (!cancellation.IsCancellationRequested)
            {
                loadedDetails[key] = details;
                SelectedSpeciesInfo = SpeciesInfoViewModel.FromDetails(details, culture);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (SpeciesDetailsUnavailableException)
        {
            if (!cancellation.IsCancellationRequested)
            {
                SelectedSpeciesInfo = SpeciesInfoViewModel.Unavailable(culture);
            }
        }
    }

    private RegionalForm? GetRegionalForm(int speciesId, GameFamily? game) =>
        game is { } family ? gameDataProvider?.GetRegionalForm(speciesId, family) : null;

    private bool ShowsSpeciesData(SpeciesStateViewModel row) => SpeciesSearch.ShowsData(row, ShowAllSpeciesData);

    private void RefreshSelectedSpeciesInfo()
    {
        UpdateDetailTabs();
        SpeciesInfoChange = Task.WhenAll(LoadSpeciesInfoAsync(SelectedSpecies), InfoTab.ShowAsync(GetSelectedGameDataSource()));
    }

    private void UpdateDetailTabs()
    {
        // Each species reference data entry on the roadmap adds its tab here when the selected species has that data.
        var culture = CultureInfo.CurrentCulture;
        var source = GetSelectedGameDataSource();
        SelectedSpeciesStats = source?.Provider.GetBaseStats(source.Value.SpeciesId, source.Value.Game) is { } stats
            ? SpeciesStatsViewModel.FromBaseStats(stats, culture)
            : null;
        SelectedSpeciesTypeEffectiveness = source?.Provider.GetTypes(source.Value.SpeciesId, source.Value.Game) is { } types
            ? SpeciesTypeEffectivenessViewModel.FromTypes(types, source.Value.Game)
            : null;
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        selectedSpeciesLearnset = source?.Provider.GetLearnset(source.Value.SpeciesId, source.Value.Game, language) is { } learnset
            && SpeciesMovesViewModel.HasMoves(learnset)
                ? learnset
                : null;
        // The Area tab and the Forms tab belong to one game, so All my games doesn't show them.
        selectedSpeciesArea = !ShowsAllMyGames
            && source?.Provider.GetLocations(source.Value.SpeciesId, source.Value.Game, language, DataGame) is { } locations
            ? new SpeciesAreaSource(
                source.Value.SpeciesId,
                source.Value.Game,
                DataGame,
                locations,
                source.Value.Provider.GetRegionMap(source.Value.Game),
                source.Value.Provider.GetRegionalForm(source.Value.SpeciesId, source.Value.Game))
            : null;
        SelectedSpeciesEvolution = SelectedSpecies is { } selected
            && source?.Provider.GetEvolutionChain(source.Value.SpeciesId, source.Value.Game, language, DataGame) is { } chain
                ? SpeciesEvolutionViewModel.FromChain(
                    chain,
                    selected.SpeciesId,
                    GetListedSpeciesName,
                    speciesId => viewSpecies.Any(row => row.SpeciesId == speciesId),
                    GetSpeciesProgressState,
                    culture)
                : null;
        // Forms are progress, not reference data, so the tab follows the name: it's shown whenever the name is.
        var showsForms = false;
        if (SelectedSpecies is { ShowsIdentity: true, Forms: { } selectedForms } formsRow
            && !ShowsAllMyGames
            && loadedSave?.Family is { } formsGame
            && gameDataProvider is { } formsProvider)
        {
            FormsTab.Show(formsRow.SpeciesId, formsRow.Name, selectedForms, formsGame, formsProvider, ShowUnseenSpecies);
            showsForms = true;
        }
        else
        {
            FormsTab.Clear();
        }

        var tabs = new List<SpeciesDetailTabOption>();
        if (SelectedSpecies is not null)
        {
            tabs.Add(SpeciesDetailTabOption.For(SpeciesDetailTab.Info));
            if (SelectedSpeciesStats is not null || SelectedSpeciesTypeEffectiveness is not null)
            {
                tabs.Add(SpeciesDetailTabOption.For(SpeciesDetailTab.Stats));
            }

            if (selectedSpeciesLearnset is not null)
            {
                tabs.Add(SpeciesDetailTabOption.For(SpeciesDetailTab.Moves));
            }

            if (SelectedSpeciesEvolution is not null)
            {
                tabs.Add(SpeciesDetailTabOption.For(SpeciesDetailTab.Evolution));
            }

            if (selectedSpeciesArea is not null)
            {
                tabs.Add(SpeciesDetailTabOption.For(SpeciesDetailTab.Area));
            }

            if (showsForms)
            {
                tabs.Add(SpeciesDetailTabOption.For(SpeciesDetailTab.Forms));
            }
        }

        if (!tabs.SequenceEqual(DetailTabs))
        {
            DetailTabs = tabs;
        }

        SetSelectedDetailTab(DetailTabs.FirstOrDefault(option => option.Tab == preferredDetailTab) ?? DetailTabs.FirstOrDefault());
    }

    private void SetSelectedDetailTab(SpeciesDetailTabOption? option)
    {
        if (SetProperty(ref selectedDetailTab, option, nameof(SelectedDetailTab)))
        {
            OnPropertyChanged(nameof(IsInfoTabSelected));
            OnPropertyChanged(nameof(IsStatsTabSelected));
            OnPropertyChanged(nameof(IsEvolutionTabSelected));
            OnPropertyChanged(nameof(IsMovesTabSelected));
            OnPropertyChanged(nameof(IsAreaTabSelected));
            OnPropertyChanged(nameof(IsFormsTabSelected));
        }

        MovesChange = ShowMovesAsync();
        AreaChange = ShowAreaAsync();
    }

    private async Task ShowAreaAsync()
    {
        if (!await AreaTab.ShowAsync(IsAreaTabSelected ? selectedSpeciesArea : null))
        {
            StatusMessage = UiText.EncounterChancesUnavailable;
        }
    }

    private async Task ShowMovesAsync()
    {
        var learnset = IsMovesTabSelected ? selectedSpeciesLearnset : null;
        if (!await MovesTab.ShowAsync(learnset, DataFamily))
        {
            StatusMessage = UiText.MoveDataUnavailable;
        }
    }

    private string GetListedSpeciesName(int speciesId) =>
        species.FirstOrDefault(row => row.SpeciesId == speciesId)?.DisplayName
            ?? speciesNameProvider.GetName(speciesId)
            ?? UiText.UnknownSpeciesName;

    private SpeciesProgressState GetSpeciesProgressState(int speciesId) =>
        species.FirstOrDefault(row => row.SpeciesId == speciesId)?.ProgressState ?? SpeciesProgressState.NotSeen;

    private SpeciesGameDataSource? GetSelectedGameDataSource() =>
        SelectedSpecies is { } row && ShowsSpeciesData(row) && DataFamily is { } game && gameDataProvider is not null
            ? new SpeciesGameDataSource(gameDataProvider, row.SpeciesId, game)
            : null;

    private void SavePreferences() =>
        preferencesStore?.Save(new UserPreferences(
            ShowUnseenSpecies,
            ShowAllSpeciesData,
            RecentSaves.Paths,
            chosenGames,
            Theme,
            ShowsSpeciesGrid,
            MyGames.Paths,
            Updates.CheckOnStartup,
            Updates.SkippedVersion));

    private void CancelPokedexViewLoad()
    {
        pokedexViewCancellation?.Cancel();
        pokedexViewCancellation?.Dispose();
        pokedexViewCancellation = null;
    }

    private void ShowView(IReadOnlyList<SpeciesStateViewModel> rows, IReadOnlyList<int> displayNumbers, RegionalPokedex? pokedex)
    {
        for (var index = 0; index < rows.Count; index++)
        {
            rows[index].SetDisplayNumber(displayNumbers[index]);
        }

        viewSpecies = rows;
        viewPokedex = pokedex;
        UpdateSummaries();
        ApplySearch();
    }

    private void UpdateSummaries()
    {
        var total = viewSpecies.Count;
        var seen = viewSpecies.Count(row => !row.IsNotSeen);
        var caught = viewSpecies.Count(row => row.IsCaught);
        CaughtCount = caught;
        SeenCount = seen;
        ViewTotal = total;
        CompletionText = FormatPercentage(caught, total);
        OnPropertyChanged(nameof(ProgressAccessibleName));
        UpdateSessionChanges();
        UpdateGoals();
        UpdateCollection();
    }

    private void UpdateCollection()
    {
        if (shownGames is { } games)
        {
            var culture = CultureInfo.CurrentCulture;
            Collection.ShowCombined(
                viewSpecies,
                [.. games.Saves.Select(collected => new CollectionSave(
                    GameDisplayNames.Describe(collected.Save.Result.Kind, collected.Save.Family, collected.Save.Game, culture),
                    collected.Save.Result.Progress,
                    collected.Save.Family,
                    GetFormNameIn(collected.Save.Family)))]);
            return;
        }

        if (loadedSave is not { } save)
        {
            return;
        }

        Collection.Show(viewSpecies, save.Result.Progress, save.Family, GetFormNameIn(save.Family));
    }

    // Names a species' form in a game, in the interface's language.
    private Func<int, int, string?> GetFormNameIn(GameFamily? game)
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return (speciesId, form) => game is { } family && gameDataProvider is { } provider
            ? provider.GetFormName(speciesId, form, family, language)
            : null;
    }

    // The panel lists the forms of a species whose name is shown, as the Forms tab does, so forms never reveal more
    // than the list.
    private void UpdateCollectionForms()
    {
        if (Collection.SelectedRow is { Species: { ShowsIdentity: true, Forms: { } forms } species } row
            && !ShowsAllMyGames
            && loadedSave?.Family is { } game
            && gameDataProvider is { } provider)
        {
            var owned = loadedSave.Result.Progress.StoredPokemon.Where(pokemon => pokemon.SpeciesId == row.SpeciesId).ToArray();
            CollectionForms.Show(species.SpeciesId, species.Name, forms, game, provider, ShowUnseenSpecies, owned);
        }
        else
        {
            CollectionForms.Clear();
        }
    }

    private void ResetListTools(PokedexProgress progress)
    {
        // The rewards and the planner goals belong to one game, so All my games has none.
        rewards = !ShowsAllMyGames && loadedSave?.Family is { } family ? PokedexRewards.For(family, loadedSave.Game) : [];
        TypeFilters = DataFamily is { } typeFamily && gameDataProvider is not null
            ? [new(null, UiText.AllTypes), .. TypeChart.ForGame(typeFamily).Types.Select(type => new SpeciesListOption<PokemonType?>(type, UiText.Get($"Type{type}")))]
            : [new(null, UiText.AllTypes)];
        var latestGeneration = SpeciesGenerations.GetGeneration(Math.Clamp(progress.TotalSpecies, 1, 809));
        GenerationFilters =
        [
            new(null, UiText.AllGenerations),
            .. Enumerable.Range(1, latestGeneration).Select(generation => new SpeciesListOption<int?>(
                generation,
                string.Format(CultureInfo.CurrentCulture, UiText.GenerationFormat, ToRomanNumeral(generation))))
        ];
        var orders = new List<SpeciesListOption<SpeciesSortOrder>> { new(SpeciesSortOrder.Number, UiText.SortByNumber) };
        if (HasTypeFilter)
        {
            orders.Add(new(SpeciesSortOrder.Type, UiText.SortByType));
        }

        if (HasGenerationFilter)
        {
            orders.Add(new(SpeciesSortOrder.Generation, UiText.SortByGeneration));
        }

        SortOrders = orders;
        // The move and ability filters appear once the species index of the new save is built.
        MoveFilters = [new(null, UiText.AllMoves)];
        AbilityFilters = [new(null, UiText.AllAbilities)];
        selectedTypeFilter = TypeFilters[0];
        selectedGenerationFilter = GenerationFilters[0];
        selectedMoveFilter = MoveFilters[0];
        selectedAbilityFilter = AbilityFilters[0];
        selectedSortOrder = SortOrders[0];
        selectedGoal = null;
        selectedPlannerSpecies = null;
        selectedPlace = null;
        Collection.ResetFilters();
        addedFilters.Clear();
        NotifyFilterChips();
        OnPropertyChanged(nameof(SelectedTypeFilter));
        OnPropertyChanged(nameof(SelectedGenerationFilter));
        OnPropertyChanged(nameof(SelectedMoveFilter));
        OnPropertyChanged(nameof(SelectedAbilityFilter));
        OnPropertyChanged(nameof(SelectedSortOrder));
        OnPropertyChanged(nameof(SelectedGoal));
        OnPropertyChanged(nameof(SelectedPlannerSpecies));
    }

    private void BuildGameIndex()
    {
        BuildMyGamesIndexes();
        gameIndexCancellation?.Cancel();
        gameIndexCancellation?.Dispose();
        gameIndexCancellation = null;
        if (ShowsAllMyGames || loadedSave?.Family is not { } game || gameDataProvider is not { } provider)
        {
            GameIndex = Task.FromResult<SpeciesGameIndex?>(null);
            return;
        }

        gameIndexCancellation = new CancellationTokenSource();
        var token = gameIndexCancellation.Token;
        var speciesIds = Species.Select(row => row.SpeciesId).ToArray();
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var saveGame = loadedSave?.Game;
        GameIndex = Task.Run<SpeciesGameIndex?>(
            () => SpeciesGameIndex.Build(provider, speciesIds, game, language, saveGame, token),
            token);
        GameIndexApplied = ApplyGameIndexAsync(GameIndex);
        BackgroundTask.Observe(GameIndexApplied);
    }

    // The planner goals appear once the index is built. Until a newer index is built, the previous one stays in use.
    private async Task ApplyGameIndexAsync(Task<SpeciesGameIndex?> build)
    {
        SpeciesGameIndex? index;
        try
        {
            index = await build;
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (!ReferenceEquals(build, GameIndex))
        {
            return;
        }

        gameIndex = index;
        UpdateMoveAndAbilityFilters(index);
        ApplySearch();
    }

    // The indexes of the shown saves of All my games, or of the other added saves, are built once for each game and kept.
    private void BuildMyGamesIndexes()
    {
        var games = MyGamesForPlanner;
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

        if (ReferenceEquals(games, MyGamesForPlanner))
        {
            ApplySearch();
        }
    }

    // The added saves the Planner compares: every save in All my games, or the other added saves while one is shown.
    private SaveCollection? MyGamesForPlanner => shownGames ?? otherGames;

    // The added saves' indexes are ready when each save's game has a built index or none can be built.
    private bool AreMyGamesIndexed(SaveCollection games) =>
        myGamesIndexes is { } cache
        && games.Saves.All(collected => collected.Save.Family is null || cache.Get(collected.Save) is { IsCompleted: true });

    // The added saves whose game can get a species, each with how.
    private IReadOnlyList<CollectedAcquisition> FindMyGamesThatCanGet(SaveCollection games, int speciesId) =>
        myGamesIndexes is { } cache
            ? games.FindSavesThatCanGet(speciesId, (collected, id) => cache.GetBuilt(collected.Save)?.GetAcquisition(id))
            : [];

    // A rebuilt index, for example after choosing the save's game, keeps the chosen move and ability when it still has them.
    private void UpdateMoveAndAbilityFilters(SpeciesGameIndex? index)
    {
        var comparer = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
        MoveFilters = CreateNameFilters(UiText.AllMoves, index?.Moves ?? [], comparer);
        AbilityFilters = CreateNameFilters(UiText.AllAbilities, index?.Abilities ?? [], comparer);
        selectedMoveFilter = MoveFilters.FirstOrDefault(option => option.Value == selectedMoveFilter?.Value) ?? MoveFilters[0];
        selectedAbilityFilter = AbilityFilters.FirstOrDefault(option => option.Value == selectedAbilityFilter?.Value) ?? AbilityFilters[0];
        OnPropertyChanged(nameof(SelectedMoveFilter));
        OnPropertyChanged(nameof(SelectedAbilityFilter));
    }

    private static IReadOnlyList<SpeciesListOption<int?>> CreateNameFilters(string allLabel, IReadOnlyList<GameObjectName> names, StringComparer comparer) =>
        [new(null, allLabel), .. names.OrderBy(name => name.Name, comparer).Select(name => new SpeciesListOption<int?>(name.Id, name.Name))];

    private void UpdateGameChoices(LoadedSave save)
    {
        var games = save.GameChoices;
        var choices = games.Count == 2
            ? new List<SpeciesListOption<SaveGame?>>
            {
                new(null, string.Format(CultureInfo.CurrentCulture, UiText.GameEitherFormat, GameDisplayNames.Get(games[0]), GameDisplayNames.Get(games[1])))
            }
            : [];
        if (choices.Count > 0)
        {
            choices.AddRange(games.Select(game => new SpeciesListOption<SaveGame?>(game, GameDisplayNames.Get(game))));
        }

        GameChoices = choices;
        selectedGameChoice = choices.FirstOrDefault(choice => choice.Value == save.ChosenGame) ?? choices.FirstOrDefault();
        OnPropertyChanged(nameof(SelectedGameChoice));
    }

    private void ApplyGameChoice(SaveGame? game)
    {
        if (loadedSave is not { } save || !save.ChooseGame(game))
        {
            return;
        }

        if (save.Result.Identity is { } identity)
        {
            if (game is { } chosen)
            {
                chosenGames[identity.Key] = chosen;
            }
            else
            {
                chosenGames.Remove(identity.Key);
            }

            SavePreferences();
        }

        rewards = save.Family is { } family ? PokedexRewards.For(family, save.Game) : [];
        UpdateSaveButton(save.Result);
        FindReadyEvolutions();
        BuildGameIndex();
        UpdateSummaries();
        ApplySearch();
        RefreshSelectedSpeciesInfo();
    }

    private void UpdateSaveButton(SaveFileReadResult save)
    {
        var culture = CultureInfo.CurrentCulture;
        var game = GameDisplayNames.Describe(save.Kind, save.Family, loadedSave?.Game, culture);
        SaveTitle = save.Identity is { TrainerName.Length: > 0 } named ? named.TrainerName : UiText.UnnamedSave;
        SaveDetail = save.Identity is { } identity
            ? string.Format(culture, UiText.SaveDetailFormat, game, FormatTrainerId(identity, culture))
            : game;
    }

    // Generation VII games show a six-digit ID made from the full ID; earlier games show the visible 16-bit ID.
    private static string FormatTrainerId(SaveIdentity identity, CultureInfo culture) =>
        identity.Family?.GetGeneration() >= 7
            ? (identity.TrainerId % 1_000_000).ToString("D6", culture)
            : (identity.TrainerId & 0xFFFF).ToString("D5", culture);

    // The menu lists a file once: an added save shows under My games while that section is shown, not under the recent saves.
    private void UpdateOtherRecentSaves()
    {
        var comparer = RecentSavesViewModel.PathComparer;
        var openPath = SavePath is { } path ? RecentSavesViewModel.Normalize(path) ?? path : null;
        OtherMyGames = HasAllMyGames
            ? MyGames.Saves.Where(save => openPath is null || !comparer.Equals(save.Path, openPath)).ToArray()
            : [];
        OtherRecentSaves = RecentSaves.Saves
            .Where(save => (openPath is null || !comparer.Equals(save.Path, openPath))
                && !(HasAllMyGames && MyGames.Contains(save.Path)))
            .ToArray();
        OnPropertyChanged(nameof(HasAllMyGames));
        OnPropertyChanged(nameof(MyGamesCountText));
        OnPropertyChanged(nameof(AllMyGamesAccessibleName));
        OnPropertyChanged(nameof(CanAddToMyGames));
        OnPropertyChanged(nameof(CanRemoveFromMyGames));
    }

    private void FindReadyEvolutions()
    {
        if (ShowsAllMyGames || loadedSave is not { Family: { } game } save || gameDataProvider is not { } provider)
        {
            readyEvolutions = new Dictionary<int, ReadyEvolution>();
            readyBreedings = new Dictionary<int, ReadyBreeding>();
            return;
        }

        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var states = Species.ToDictionary(row => row.SpeciesId, row => row.ProgressState);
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
        if (gameIndex is { } index)
        {
            if (chanceLoader is not null)
            {
                // The count is known once the rates of every candidate are loaded.
                options.Add(GetCatchableNowCandidates().Any(item => !chanceLoader.IsKnown(item.SpeciesId, index.Game, index.SaveGame))
                    ? new(SpeciesGoal.CatchableNow, null, UiText.GoalCatchableNow, UiText.GoalCatchableNow, UiText.GoalCountLoading)
                    : CreateCountGoal(SpeciesGoal.CatchableNow, UiText.GoalCatchableNow, UiText.GoalCatchableNowFormat, FindCatchableNow().Count, culture));
            }

            if (index.Places.Count > 0)
            {
                var placed = FindMissingPlaces(culture).SelectMany(place => place.MissingSpeciesIds).Distinct().Count();
                options.Add(CreateCountGoal(SpeciesGoal.Place, UiText.GoalPlace, UiText.GoalPlaceFormat, placed, culture));
            }
        }

        if (!ShowsAllMyGames && loadedSave?.Family is not null && gameDataProvider is not null)
        {
            var ready = viewSpecies.Count(row => readyEvolutions.ContainsKey(row.SpeciesId));
            options.Add(CreateCountGoal(SpeciesGoal.ReadyToEvolve, UiText.GoalReadyToEvolve, UiText.GoalReadyToEvolveFormat, ready, culture));
            if (loadedSave.Family.Value.GetGeneration() >= 2)
            {
                var breedable = viewSpecies.Count(row => readyBreedings.ContainsKey(row.SpeciesId));
                options.Add(CreateCountGoal(SpeciesGoal.ReadyToBreed, UiText.GoalReadyToBreed, UiText.GoalReadyToBreedFormat, breedable, culture));
            }
        }

        if (gameIndex is not null)
        {
            options.Add(CreateCountGoal(SpeciesGoal.Obtainable, UiText.GoalObtainable, UiText.GoalObtainableFormat, GetPlannerSpecies(SpeciesGoal.Obtainable).Count, culture));
            options.Add(otherGames is { } others
                ? CreateMyGamesGoal(SpeciesGoal.Elsewhere, UiText.GoalInMyOtherGames, UiText.GoalInMyOtherGamesFormat, others, culture)
                : CreateCountGoal(SpeciesGoal.Elsewhere, UiText.GoalElsewhere, UiText.GoalElsewhereFormat, GetPlannerSpecies(SpeciesGoal.Elsewhere).Count, culture));
        }

        if (shownGames is { } games && myGamesIndexes is not null)
        {
            options.Add(CreateMyGamesGoal(SpeciesGoal.InMyGames, UiText.GoalInMyGames, UiText.GoalInMyGamesFormat, games, culture));
        }

        var needs = new Dictionary<PokedexReward, IReadOnlySet<int>>();
        if (!ShowsAllMyGames && loadedSave is { } save)
        {
            var viewIds = viewSpecies.Select(row => row.SpeciesId).ToArray();
            foreach (var reward in rewards.Where(reward => reward.Pokedex == viewPokedex))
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
        if (ShowsPlanner && !HasPlanner)
        {
            screen = AppScreen.Pokedex;
            OnPropertyChanged(nameof(ShowsPlanner));
            OnPropertyChanged(nameof(ShowsPokedex));
        }
    }

    private static SpeciesGoalOption CreateCountGoal(SpeciesGoal goal, string name, string labelFormat, int count, CultureInfo culture) =>
        new(goal, null, string.Format(culture, labelFormat, count), name, count.ToString(culture));

    // The count of a goal that compares the added saves is known once their indexes are built.
    private SpeciesGoalOption CreateMyGamesGoal(SpeciesGoal goal, string name, string labelFormat, SaveCollection games, CultureInfo culture) =>
        AreMyGamesIndexed(games)
            ? CreateCountGoal(goal, name, labelFormat, GetPlannerSpecies(goal).Count, culture)
            : new(goal, null, name, name, UiText.GoalCountLoading);

    // The planner places only the missing species whose detail panel shows their data, as the Area tab does. While
    // other saves are added, From other games or events lists only the species one of them can get.
    private HashSet<int> GetPlannerSpecies(SpeciesGoal goal)
    {
        if (goal == SpeciesGoal.InMyGames)
        {
            return shownGames is { } games && AreMyGamesIndexed(games)
                ? viewSpecies
                    .Where(row => !row.IsCaught && ShowsSpeciesData(row) && FindMyGamesThatCanGet(games, row.SpeciesId).Count > 0)
                    .Select(row => row.SpeciesId)
                    .ToHashSet()
                : [];
        }

        if (gameIndex is not { } index || (goal == SpeciesGoal.Elsewhere && otherGames is { } pending && !AreMyGamesIndexed(pending)))
        {
            return [];
        }

        return viewSpecies
            .Where(row => !row.IsCaught
                && ShowsSpeciesData(row)
                && index.GetAcquisition(row.SpeciesId) is { } acquisition
                && acquisition.IsObtainable == (goal == SpeciesGoal.Obtainable)
                && (goal == SpeciesGoal.Obtainable || otherGames is not { } others || FindMyGamesThatCanGet(others, row.SpeciesId).Count > 0))
            .Select(row => row.SpeciesId)
            .ToHashSet();
    }

    // The places list only the missing species the planner can show, so a place with only hidden species isn't listed.
    private List<MissingPlaceOption> FindMissingPlaces(CultureInfo culture)
    {
        if (gameIndex is not { } index)
        {
            return [];
        }

        var shown = viewSpecies.Where(row => !row.IsCaught && ShowsSpeciesData(row)).Select(row => row.SpeciesId).ToHashSet();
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
        if (gameIndex is not { } index || catchable.Count == 0)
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
        PlannerMap = mapped.Length > 0 && GetPlannerRegionMap() is { } map
            ? new MissingSpeciesMap(map, mapped, selectedPlace)
            : null;
        OnPropertyChanged(nameof(PlannerMapLegend));
        OnPropertyChanged(nameof(ShowsPlannerPlaces));
    }

    private RegionMap? GetPlannerRegionMap()
    {
        if (loadedSave?.Family is not { } game || gameDataProvider is null)
        {
            return null;
        }

        if (plannerRegionMap is not { } cached || cached.Game != game)
        {
            plannerRegionMap = (game, gameDataProvider.GetRegionMap(game));
        }

        return plannerRegionMap.Value.Map;
    }

    private void UpdatePlannerHiddenNote()
    {
        if (ActiveGoal?.Goal is not (SpeciesGoal.Obtainable or SpeciesGoal.Elsewhere or SpeciesGoal.Place or SpeciesGoal.CatchableNow or SpeciesGoal.InMyGames))
        {
            PlannerHiddenNote = string.Empty;
            return;
        }

        // Hidden species are counted once for the whole view, never by goal or place.
        var hidden = viewSpecies.Count(row => !row.IsCaught && !ShowsSpeciesData(row));
        PlannerHiddenNote = hidden == 0
            ? string.Empty
            : string.Format(
                CultureInfo.CurrentCulture,
                ShowAllSpeciesData ? UiText.PlannerHiddenUnseenFormat : UiText.PlannerHiddenDataFormat,
                hidden);
    }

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

    private IReadOnlySet<int>? GetGoalSpecies() => ActiveGoal switch
    {
        { Goal: SpeciesGoal.ReadyToEvolve } => readyEvolutions.Keys.ToHashSet(),
        { Goal: SpeciesGoal.ReadyToBreed } => readyBreedings.Keys.ToHashSet(),
        { Goal: SpeciesGoal.Reward, Reward: { } reward } => rewardNeeds.GetValueOrDefault(reward) ?? new HashSet<int>(),
        { Goal: SpeciesGoal.Obtainable or SpeciesGoal.Elsewhere or SpeciesGoal.InMyGames } goal => GetPlannerSpecies(goal.Goal),
        { Goal: SpeciesGoal.Place } => selectedPlace?.MissingSpeciesIds.ToHashSet() ?? [],
        { Goal: SpeciesGoal.CatchableNow } => selectedPlace?.MissingSpeciesIds.ToHashSet() ?? [],
        _ => null
    };

    private void UpdatePlanNotes()
    {
        var goal = ActiveGoal?.Goal;
        var culture = CultureInfo.CurrentCulture;
        var catchable = goal == SpeciesGoal.CatchableNow ? FindCatchableNow() : new Dictionary<int, IReadOnlyList<AvailableEncounter>>();
        foreach (var row in Species)
        {
            row.SetPlanNote(goal switch
            {
                SpeciesGoal.ReadyToEvolve when readyEvolutions.TryGetValue(row.SpeciesId, out var evolution) =>
                    FormatReadyEvolution(evolution, culture),
                SpeciesGoal.ReadyToBreed when readyBreedings.TryGetValue(row.SpeciesId, out var breeding) =>
                    FormatReadyBreeding(breeding, culture),
                SpeciesGoal.Elsewhere or SpeciesGoal.InMyGames when !row.IsCaught
                    && ShowsSpeciesData(row)
                    && MyGamesForPlanner is { } games
                    && FindMyGamesThatCanGet(games, row.SpeciesId) is { Count: > 0 } found =>
                    FormatMyGamesAcquisitions(found, culture),
                SpeciesGoal.Obtainable or SpeciesGoal.Elsewhere when !row.IsCaught
                    && ShowsSpeciesData(row)
                    && gameIndex?.GetAcquisition(row.SpeciesId) is { } acquisition =>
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
        if (gameIndex is not { } index)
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
                SpeciesSource.Breeding => string.Format(culture, UiText.SourceBreedingFormat, GetListedSpeciesName(acquisition.FromSpeciesId ?? 0)),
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
        var source = string.Format(culture, UiText.SourceEvolutionFormat, GetListedSpeciesName(acquisition.FromSpeciesId ?? 0));
        var methods = string.Join(
            UiText.EvolutionConditionSeparator,
            acquisition.EvolutionConditions.Select(condition => SpeciesEvolutionViewModel.FormatCondition(condition, GetListedSpeciesName, culture)));
        return methods.Length > 0 ? string.Format(culture, UiText.SourceEvolutionMethodFormat, source, methods) : source;
    }

    // For example "You have Pikachu · Use Thunder Stone (you have one)". An item counts in the bag, the PC, or held by an
    // owned Pokémon of the open save; an evolution without its item stays listed, because the item can be found later.
    private string FormatReadyEvolution(ReadyEvolution evolution, CultureInfo culture)
    {
        var owned = string.Format(culture, UiText.ReadyToEvolveFromFormat, GetListedSpeciesName(evolution.FromSpeciesId));
        var progress = loadedSave?.Result.Progress;
        var methods = string.Join(
            UiText.EvolutionConditionSeparator,
            evolution.Conditions.Select(condition =>
            {
                var method = SpeciesEvolutionViewModel.FormatCondition(condition, GetListedSpeciesName, culture);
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
        return string.Format(culture, format, GetListedSpeciesName(breeding.ParentSpeciesId), GetListedSpeciesName(ReadyBreedings.Ditto));
    }

    private static string ToRomanNumeral(int generation) => generation switch
    {
        1 => "I",
        2 => "II",
        3 => "III",
        4 => "IV",
        5 => "V",
        6 => "VI",
        7 => "VII",
        _ => generation.ToString(CultureInfo.InvariantCulture)
    };

    // The missing species the planner can show with a wild encounter that may have a rate, each with its regional form.
    private List<(int SpeciesId, RegionalForm? Form)> GetCatchableNowCandidates() =>
        gameIndex is not { } index
            ? []
            : viewSpecies
                .Where(row => !row.IsCaught
                    && ShowsSpeciesData(row)
                    && index.GetLocations(row.SpeciesId).Any(location => EncounterClock.CanHaveChances(location.Method) && location.IsIn(index.SaveGame)))
                .Select(row => (row.SpeciesId, GetRegionalForm(row.SpeciesId, index.Game)))
                .ToList();

    // The species whose rates the selected goal shows: every catchable now candidate, or the missing species of the chosen
    // place with an encounter there that may have a rate.
    private List<(int SpeciesId, RegionalForm? Form)> GetRateCandidates()
    {
        if (gameIndex is not { } index)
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
        gameIndex is { } index ? EncounterClock.At(timeProvider.GetLocalNow().DateTime, index.Game, index.SaveGame) : null;

    private Dictionary<int, IReadOnlyList<AvailableEncounter>> FindCatchableNow()
    {
        var result = new Dictionary<int, IReadOnlyList<AvailableEncounter>>();
        if (gameIndex is not { } index || chanceLoader is null || GetCurrentMoment() is not { } moment)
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
    private void UpdatePlannerClock()
    {
        if (!IsClockGoalSelected || gameIndex is not { } index || chanceLoader is not { } loader)
        {
            ratesCancellation?.Cancel();
            ratesCancellation?.Dispose();
            ratesCancellation = null;
            ratesProgress = null;
            clockTimer?.Dispose();
            clockTimer = null;
            clockMoment = null;
            PlannerClockNote = string.Empty;
            return;
        }

        clockMoment = GetCurrentMoment();
        clockTimer ??= timeProvider.CreateTimer(
            _ => Dispatcher.UIThread.Post(RefreshPlannerClock),
            null,
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMinutes(1));
        var pending = GetRateCandidates().Where(item => !loader.IsKnown(item.SpeciesId, index.Game, index.SaveGame)).ToList();
        if (pending.Count > 0 && ratesCancellation is null)
        {
            ratesCancellation = new CancellationTokenSource();
            ratesProgress = (0, pending.Count);
            PlannerRatesLoaded = LoadPlannerRatesAsync(loader, pending, index, ratesCancellation);
        }

        UpdatePlannerClockNote(index, loader);
    }

    private async Task LoadPlannerRatesAsync(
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
                            UpdatePlannerClockNote(index, loader);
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

            pending = !ReferenceEquals(index, gameIndex) ? [] : GetRateCandidates().Where(item => !loader.IsKnown(item.SpeciesId, index.Game, index.SaveGame)).ToList();
            if (pending.Count > 0)
            {
                ratesProgress = (0, pending.Count);
                UpdatePlannerClockNote(index, loader);
            }
        }

        ratesCancellation = null;
        ratesProgress = null;
        cancellation.Dispose();
        ApplySearch();
    }

    private void UpdatePlannerClockNote(SpeciesGameIndex index, EncounterChanceLoader loader)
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

        PlannerClockNote = string.Join(" ", parts);
    }

    /// <summary>
    /// Checks the clock, and refreshes the Catchable now and Missing by place goals when the game's time of day, season,
    /// or weekday has changed.
    /// </summary>
    internal void RefreshPlannerClock()
    {
        if (IsClockGoalSelected && GetCurrentMoment() != clockMoment)
        {
            ApplySearch();
        }
    }

    private void ApplySearch()
    {
        var previousSelection = SelectedSpecies;
        UpdateGoals();
        UpdatePlaces();
        UpdatePlannerHiddenNote();
        UpdatePlannerClock();
        UpdatePlanNotes();
        var plannerMatches = GetGoalSpecies() is { } goalSpecies
            ? SpeciesSearch.Filter(viewSpecies, new SpeciesListFilter(Species: goalSpecies, ShowAllSpeciesData: ShowAllSpeciesData))
            : [];
        PlannerSpecies = plannerMatches;
        if (SelectedPlannerSpecies is { } plannerSelection && !plannerMatches.Contains(plannerSelection))
        {
            SelectedPlannerSpecies = null;
        }

        // The Pokédex screen lists every species of the view that the search and filters match, whatever the goal.
        var matches = SpeciesSearch.Filter(viewSpecies, new SpeciesListFilter(
            SearchText,
            selectedStateFilter.Filter,
            selectedTypeFilter?.Value,
            selectedGenerationFilter?.Value,
            null,
            selectedSortOrder?.Value ?? SpeciesSortOrder.Number,
            ShowAllSpeciesData,
            selectedMoveFilter?.Value is { } moveId ? gameIndex?.GetSpeciesWithMove(moveId) : null,
            selectedAbilityFilter?.Value is { } abilityId ? gameIndex?.GetSpeciesWithAbility(abilityId) : null));
        VisibleSpecies = matches;
        SelectedSpecies = previousSelection is not null && matches.Contains(previousSelection)
            ? previousSelection
            : matches.FirstOrDefault();
    }

    private async Task LoadSpritesAsync(
        IEnumerable<SpeciesStateViewModel> rows,
        CancellationToken cancellationToken)
    {
        using var limiter = new SemaphoreSlim(8);
        var tasks = rows.Where(row => row.SpriteUrl is not null).Select(row => LoadSpriteAsync(row, limiter, cancellationToken));
        try
        {
            await Task.WhenAll(tasks);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task LoadSpriteAsync(
        SpeciesStateViewModel row,
        SemaphoreSlim limiter,
        CancellationToken cancellationToken)
    {
        await limiter.WaitAsync(cancellationToken);
        try
        {
            var sprite = await spriteLoader.LoadAsync(row.SpriteUrl, cancellationToken);
            if (sprite is not null)
            {
                Dispatcher.UIThread.Post(() => row.SetSprite(sprite));
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            limiter.Release();
        }
    }

    private static string FormatPercentage(int value, int total)
    {
        var percentage = total > 0 ? value * 100d / total : 0d;
        return $"{percentage:0.#}%";
    }

    private void SetDiagnosticSummary(string value)
    {
        if (SetProperty(ref diagnosticSummary, value, nameof(DiagnosticSummary)))
        {
            OnPropertyChanged(nameof(HasDiagnostic));
        }
    }

    private static string GetDiagnosticTitle(SaveFileDiagnosticKind diagnosticKind) => diagnosticKind switch
    {
        SaveFileDiagnosticKind.UnsupportedFormat => UiText.UnsupportedFormat,
        SaveFileDiagnosticKind.MalformedFile => UiText.MalformedFile,
        SaveFileDiagnosticKind.AccessDenied => UiText.FileAccessError,
        _ => UiText.FileReadError
    };

    private static string GetDiagnosticMessage(SaveFileDiagnosticKind diagnosticKind) => diagnosticKind switch
    {
        SaveFileDiagnosticKind.UnsupportedFormat => UiText.UnsupportedFormatMessage,
        SaveFileDiagnosticKind.MalformedFile => UiText.MalformedFileMessage,
        SaveFileDiagnosticKind.AccessDenied => UiText.FileAccessErrorMessage,
        _ => UiText.FileReadErrorMessage
    };
}
