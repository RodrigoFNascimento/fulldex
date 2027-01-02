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
    private readonly Dictionary<string, (string? Description, string? Problem)> saveDescriptions = new(RecentSavesViewModel.PathComparer);
    private IReadOnlyList<RecentSaveViewModel> listedMyGames = [];
    private RemovedGame? removedGame;
    private (PokedexFilterValues Filters, int? SpeciesId)? clearedFilters;
    private readonly ISaveHistoryStore? saveHistoryStore;
    private string seenChangeText = string.Empty;
    private string caughtChangeText = string.Empty;
    private SpeciesListOption<AppTheme> selectedTheme;
    private SpeciesListOption<InterfaceSize> selectedInterfaceSize;
    private InterfaceSize shownInterfaceSize;
    private bool showsSpeciesGrid;
    private string changeSinceLastSession = string.Empty;
    private Dictionary<string, SaveGame> chosenGames;
    private IReadOnlyList<SpeciesListOption<SaveGame?>> gameChoices = [];
    private SpeciesListOption<SaveGame?>? selectedGameChoice;
    private SpeciesGameIndex? gameIndex;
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
    private string diagnosticTitle = string.Empty;
    private string diagnosticText = string.Empty;
    private bool canReportDiagnostic;
    private string unexpectedErrorMessage = string.Empty;
    private IReadOnlyList<SpeciesStateViewModel> species = [];
    private IReadOnlyList<SpeciesStateViewModel> viewSpecies = [];
    private IReadOnlyList<SpeciesStateViewModel> visibleSpecies = [];
    private IReadOnlyList<PokedexViewOption> pokedexViews = [];
    private PokedexViewOption? selectedPokedexView;
    private SpeciesStateViewModel? selectedSpecies;
    private bool showUnseenSpecies;
    private bool showAllSpeciesData;
    private bool unseenSpritesRequested;
    private IReadOnlyList<SpeciesDetailTabOption> detailTabs = [];
    private SpeciesDetailTabOption? selectedDetailTab;
    private SpeciesDetailTab preferredDetailTab = SpeciesDetailTab.Info;
    private TimeSpan speciesInfoDownloadDelay;
    private RegionalPokedex? viewPokedex;
    private AppScreen screen;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
    /// </summary>
    /// <param name="speciesNameProvider">The provider used to resolve species display names.</param>
    /// <param name="regionalPokedexProvider">The provider of regional Pokédex numbering, or <see langword="null"/> to offer only the national Pokédex.</param>
    /// <param name="spriteLoader">The loader of the species' sprites, or <see langword="null"/> to show none.</param>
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
        this.saveHistoryStore = saveHistoryStore;
        this.speciesNameProvider = speciesNameProvider ?? throw new ArgumentNullException(nameof(speciesNameProvider));
        this.regionalPokedexProvider = regionalPokedexProvider;
        this.speciesDetailsProvider = speciesDetailsProvider;
        this.gameDataProvider = gameDataProvider;
        Filters = new PokedexFiltersViewModel(() =>
        {
            // An undo would replace the player's new search or filter.
            ClearedFilters = null;
            ApplySearch();
        });
        Planner = new PlannerViewModel(GetListedSpeciesName, gameDataProvider, encounterChanceProvider, timeProvider);
        InfoTab = new InfoTabViewModel(gameTextProvider);
        MovesTab = new MovesTabViewModel(moveDataProvider);
        AreaTab = new AreaTabViewModel(encounterChanceProvider, timeProvider);
        SpeciesInfoDownloadDelay = TimeSpan.FromMilliseconds(150);
        this.spriteLoader = spriteLoader ?? new PokespriteImageLoader();
        // The Forms tab and the Collection panel share the form sprites they load.
        var formSprites = new Dictionary<string, Bitmap>();
        FormsTab = new FormsTabViewModel(this.spriteLoader, formSprites);
        CollectionForms = new FormsTabViewModel(this.spriteLoader, formSprites);
        Collection = new CollectionViewModel(this.spriteLoader);
        Collection.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(CollectionViewModel.SelectedRow))
            {
                UpdateCollectionForms();
            }
        };
        this.preferencesStore = preferencesStore;
        var preferences = preferencesStore?.Load() ?? UserPreferences.Default;
        showUnseenSpecies = preferences.ShowUnseenSpecies;
        showAllSpeciesData = preferences.ShowAllSpeciesData;
        showsSpeciesGrid = preferences.ShowSpeciesGrid;
        ShowedAllMyGamesLast = preferences.ShowAllMyGames;
        Themes =
        [
            new(AppTheme.System, UiText.ThemeSystem),
            new(AppTheme.Light, UiText.ThemeLight),
            new(AppTheme.Dark, UiText.ThemeDark)
        ];
        selectedTheme = Themes.FirstOrDefault(option => option.Value == preferences.Theme) ?? Themes[0];
        InterfaceSizes =
        [
            new(InterfaceSize.Normal, UiText.InterfaceSizeNormal),
            new(InterfaceSize.Large, UiText.InterfaceSizeLarge),
            new(InterfaceSize.ExtraLarge, UiText.InterfaceSizeExtraLarge)
        ];
        selectedInterfaceSize = InterfaceSizes.FirstOrDefault(option => option.Value == preferences.InterfaceSize) ?? InterfaceSizes[0];
        shownInterfaceSize = selectedInterfaceSize.Value;
        Updates = new UpdatesViewModel(appUpdater, preferences, SavePreferences);
        MyGames = new MyGamesViewModel(preferences.CollectionSaves, SavePreferences);
        RecentSaves = new RecentSavesViewModel(preferences.RecentSaves, SavePreferences);
        UpdateListedSaves();
        RecentSaves.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(RecentSavesViewModel.Saves))
            {
                UpdateListedSaves();
            }
        };
        MyGames.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MyGamesViewModel.Saves))
            {
                UpdateListedSaves();
            }
        };
        chosenGames = new Dictionary<string, SaveGame>(preferences.SaveGames, StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets the help screen, which covers the other screens while it's shown.
    /// </summary>
    public HelpViewModel Help { get; } = new();

    /// <summary>
    /// Gets the update options and the newer version of FullDex, if a check found one.
    /// </summary>
    public UpdatesViewModel Updates { get; }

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
            if (value && Planner.HasGoals)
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
    /// Gets the search, filters, and sort order of the Pokédex screen's list.
    /// </summary>
    public PokedexFiltersViewModel Filters { get; }

    /// <summary>
    /// Gets the Planner screen: the completion goals, and the missing species the chosen goal lists.
    /// </summary>
    public PlannerViewModel Planner { get; }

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
        Help.IsShown = false;
        if (screen == shown)
        {
            return;
        }

        SetScreen(shown);
        RefreshLists();
    }

    private void SetScreen(AppScreen shown)
    {
        screen = shown;
        Planner.IsShown = shown == AppScreen.Planner;
        OnPropertyChanged(nameof(ShowsPokedex));
        OnPropertyChanged(nameof(ShowsPlanner));
        OnPropertyChanged(nameof(ShowsCollection));
    }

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
    /// Turns on the options that keep the selected goal's species out of the Planner: "Show all species data" while it
    /// alone lists more of them, and "Show unseen Pokémon" too once only unseen species are hidden.
    /// </summary>
    public void ShowHiddenPlannerSpecies()
    {
        var showUnseen = !Planner.HidesNamedSpecies;
        ShowAllSpeciesData = true;
        if (showUnseen)
        {
            ShowUnseenSpecies = true;
        }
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
    /// Gets the task that completes when the most recent species index has been applied to the catch planner goals.
    /// </summary>
    internal Task GameIndexApplied { get; private set; } = Task.CompletedTask;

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
                OnPropertyChanged(nameof(HasNavigation));
            }
        }
    }

    /// <summary>
    /// Gets the help on finding a save file, which the welcome screen shows on request.
    /// </summary>
    public IReadOnlyList<HelpEntry> SaveHelp { get; } = HelpEntry.CreateSaveHelp();

    /// <summary>
    /// Gets what is wrong with the file that couldn't be opened, or an empty string.
    /// </summary>
    public string DiagnosticTitle
    {
        get => diagnosticTitle;
        private set
        {
            if (SetProperty(ref diagnosticTitle, value))
            {
                OnPropertyChanged(nameof(HasDiagnostic));
            }
        }
    }

    /// <summary>
    /// Gets what the player can do about the file that couldn't be opened, or an empty string.
    /// </summary>
    public string DiagnosticText
    {
        get => diagnosticText;
        private set => SetProperty(ref diagnosticText, value);
    }

    /// <summary>
    /// Gets a value indicating whether the problem may be FullDex's, so the message offers to report it. A file that is
    /// plainly not a save isn't.
    /// </summary>
    public bool CanReportDiagnostic
    {
        get => canReportDiagnostic;
        private set => SetProperty(ref canReportDiagnostic, value);
    }

    /// <summary>
    /// Gets a value indicating whether a message about a file that couldn't be opened is shown.
    /// </summary>
    public bool HasDiagnostic => DiagnosticTitle.Length > 0;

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
                UpdateListedSaves();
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
    /// Gets a value indicating whether All my games was shown last, also in the previous session, so the next launch
    /// reopens it instead of a single save.
    /// </summary>
    public bool ShowedAllMyGamesLast { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the save menu has the All my games item, which it leaves out while it's shown.
    /// </summary>
    public bool OffersAllMyGames => HasAllMyGames && !ShowsAllMyGames;

    /// <summary>
    /// Gets a value indicating whether the save menu says what adding games is for: fewer than two are added.
    /// </summary>
    public bool ShowsMyGamesHint => !HasAllMyGames;

    /// <summary>
    /// Gets every added save as the save menu lists it, the open one included, so each can be removed.
    /// </summary>
    public IReadOnlyList<RecentSaveViewModel> ListedMyGames
    {
        get => listedMyGames;
        private set => SetProperty(ref listedMyGames, value);
    }

    /// <summary>
    /// Gets a value indicating whether the save menu offers Add to my games: the open save has a local path and isn't added.
    /// </summary>
    public bool CanAddToMyGames => !ShowsAllMyGames && SavePath is { } path && !MyGames.Contains(path);

    /// <summary>
    /// Adds the open save to the player's games, and says so in the status line.
    /// </summary>
    public void AddToMyGames()
    {
        if (CanAddToMyGames && SavePath is { } path)
        {
            MyGames.Add(path);
            StatusMessage = string.Format(CultureInfo.CurrentCulture, UiText.AddedToMyGamesFormat, GetSaveTitle(path));
        }
    }

    /// <summary>
    /// Gets the save just removed from the player's games, which the status line offers to put back, or
    /// <see langword="null"/>. The offer ends with the next status message.
    /// </summary>
    public RemovedGame? RemovedGame
    {
        get => removedGame;
        private set
        {
            if (SetProperty(ref removedGame, value))
            {
                OnPropertyChanged(nameof(CanUndoRemove));
                NotifyUndo();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the status line offers to undo a removal.
    /// </summary>
    public bool CanUndoRemove => RemovedGame is not null;

    // The search, filters, and selected species that opening a species cleared, while the status line offers to restore them.
    private (PokedexFilterValues Filters, int? SpeciesId)? ClearedFilters
    {
        get => clearedFilters;
        set
        {
            if (clearedFilters != value)
            {
                clearedFilters = value;
                OnPropertyChanged(nameof(CanRestoreFilters));
                NotifyUndo();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the status line offers to restore the search and filters that opening a species
    /// cleared. The offer ends with the next status message, or when the player searches or filters again.
    /// </summary>
    public bool CanRestoreFilters => ClearedFilters is not null;

    /// <summary>
    /// Gets a value indicating whether the status line offers to undo what it describes.
    /// </summary>
    public bool CanUndo => CanUndoRemove || CanRestoreFilters;

    /// <summary>
    /// Gets the name a screen reader announces for the status line's Undo button, which says what it undoes.
    /// </summary>
    public string UndoAccessibleName => CanRestoreFilters ? UiText.UndoClearFiltersAccessible : UiText.UndoRemoveAccessible;

    /// <summary>
    /// Restores the search and filters that opening a species cleared, and the species selected before.
    /// </summary>
    public void RestoreFilters()
    {
        if (ClearedFilters is not { } cleared)
        {
            return;
        }

        Filters.Restore(cleared.Filters);
        if (VisibleSpecies.FirstOrDefault(row => row.SpeciesId == cleared.SpeciesId) is { } selected)
        {
            SelectedSpecies = selected;
        }

        StatusMessage = UiText.RestoredFilters;
    }

    private void NotifyUndo()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(UndoAccessibleName));
        OnPropertyChanged(nameof(ShowsWatchingNote));
    }

    /// <summary>
    /// Says in the status line that a save was removed from the player's games, and offers to undo it.
    /// </summary>
    /// <param name="removed">The removed save.</param>
    public void ShowRemovedGame(RemovedGame removed)
    {
        ArgumentNullException.ThrowIfNull(removed);
        StatusMessage = string.Format(CultureInfo.CurrentCulture, UiText.RemovedFromMyGamesFormat, GetSaveTitle(removed.Path));
        RemovedGame = removed;
    }

    /// <summary>
    /// Determines whether the save menu knows a save's game and trainer.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <returns><see langword="true"/> when the save was described.</returns>
    public bool IsSaveDescribed(string path) => saveDescriptions.ContainsKey(NormalizePath(path));

    /// <summary>
    /// Describes a save in the save menu by its game and trainer, because many saves share a file name, such as "main" on
    /// the Nintendo 3DS.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <param name="result">The save as it was read.</param>
    public void DescribeSave(string path, SaveFileReadResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var culture = CultureInfo.CurrentCulture;
        var game = GameDisplayNames.Describe(result.Kind, result.Family, LoadedSave.Open(result, chosenGames, historyStore: null).Game, culture);
        var description = result.Identity is { TrainerName.Length: > 0 } named
            ? string.Format(culture, UiText.SaveDescriptionFormat, game, named.TrainerName)
            : game;
        SetSaveDescription(path, (description, null));
    }

    /// <summary>
    /// Says in the save menu why a save can't be opened, keeping its game and trainer when they're known.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <param name="problem">The reason, such as a missing file.</param>
    public void DescribeSaveProblem(string path, string problem) =>
        SetSaveDescription(path, (saveDescriptions.GetValueOrDefault(NormalizePath(path)).Description, problem));

    /// <summary>
    /// Gets the name of a save for a message: its game and trainer, or its file name when they aren't known.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <returns>The name.</returns>
    public string GetSaveTitle(string path) => ListSave(new RecentSaveViewModel(path)).Title;

    private static string NormalizePath(string path) => RecentSavesViewModel.Normalize(path) ?? path;

    private void SetSaveDescription(string path, (string? Description, string? Problem) description)
    {
        var key = NormalizePath(path);
        if (!saveDescriptions.TryGetValue(key, out var known) || known != description)
        {
            saveDescriptions[key] = description;
            UpdateListedSaves();
        }
    }

    // A save as the menu lists it, with what is known about it.
    private RecentSaveViewModel ListSave(RecentSaveViewModel save)
    {
        var (description, problem) = saveDescriptions.GetValueOrDefault(NormalizePath(save.Path));
        return save with
        {
            Description = description,
            Problem = problem,
            IsOpen = SavePath is { } open && RecentSavesViewModel.PathComparer.Equals(save.Path, NormalizePath(open))
        };
    }

    /// <summary>
    /// Gets or sets a value indicating whether FullDex watches the open save's file for changes, which the status line says.
    /// </summary>
    public bool IsWatchingSave
    {
        get => isWatchingSave;
        set
        {
            if (SetProperty(ref isWatchingSave, value))
            {
                OnPropertyChanged(nameof(ShowsWatchingNote));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the status line says that the save is watched. The offer to undo takes its place.
    /// </summary>
    public bool ShowsWatchingNote => IsWatchingSave && !CanUndo;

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
    public void SetSavePath(string? path)
    {
        SavePath = path;
        DescribeOpenSave();
    }

    private void DescribeOpenSave()
    {
        if (SavePath is { } path && loadedSave is { } save)
        {
            DescribeSave(path, save.Result);
        }
    }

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
        set
        {
            if (!SetProperty(ref statusMessage, value ?? string.Empty))
            {
                // The same message again is still news to announce, such as a search cleared twice.
                OnPropertyChanged();
            }

            RemovedGame = null;
            ClearedFilters = null;
        }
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
    /// Gets or sets the species shown in the detail panel.
    /// </summary>
    public SpeciesStateViewModel? SelectedSpecies
    {
        get => selectedSpecies;
        set
        {
            if (SetProperty(ref selectedSpecies, value))
            {
                OnPropertyChanged(nameof(SelectedSpeciesCardText));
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
        private set
        {
            if (SetProperty(ref selectedSpeciesInfo, value))
            {
                OnPropertyChanged(nameof(SelectedSpeciesCardText));
            }
        }
    }

    /// <summary>
    /// Gets the info card of the selected species as assistive technologies read it when it takes focus.
    /// </summary>
    public string SelectedSpeciesCardText => SelectedSpecies is { } species
        ? $"{species.AccessibleName}.{SpokenText.SentenceSeparator}{SelectedSpeciesInfo.AccessibleText}".TrimEnd()
        : string.Empty;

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
    /// Gets the interface sizes offered in the settings menu, from the smallest to the largest.
    /// </summary>
    public IReadOnlyList<SpeciesListOption<InterfaceSize>> InterfaceSizes { get; }

    /// <summary>
    /// Gets or sets the chosen interface size, which is remembered between launches.
    /// </summary>
    /// <remarks>
    /// The window applies the size. Clearing the choice, as a list does when it loses its items, keeps the current size.
    /// </remarks>
    public SpeciesListOption<InterfaceSize>? SelectedInterfaceSize
    {
        get => selectedInterfaceSize;
        set
        {
            if (value is not null && SetProperty(ref selectedInterfaceSize, value))
            {
                OnPropertyChanged(nameof(InterfaceSize));
                OnPropertyChanged(nameof(InterfaceSizeNote));
                SavePreferences();
            }
        }
    }

    /// <summary>
    /// Gets the chosen interface size.
    /// </summary>
    public InterfaceSize InterfaceSize => selectedInterfaceSize.Value;

    /// <summary>
    /// Gets or sets the interface size the window shows, which is smaller than the chosen one when the window has too little room.
    /// </summary>
    public InterfaceSize ShownInterfaceSize
    {
        get => shownInterfaceSize;
        set
        {
            if (SetProperty(ref shownInterfaceSize, value))
            {
                OnPropertyChanged(nameof(InterfaceSizeNote));
            }
        }
    }

    /// <summary>
    /// Gets the note that the window is too small for the chosen interface size, or an empty string when it isn't.
    /// </summary>
    public string InterfaceSizeNote => ShownInterfaceSize == InterfaceSize
        ? string.Empty
        : string.Format(
            UiText.InterfaceSizeLimitedFormat,
            InterfaceSizes.Single(option => option.Value == ShownInterfaceSize).Label,
            selectedInterfaceSize.Label);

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

                // The type filter and order use only the types the detail panel shows.
                RefreshLists();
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
            var cleared = (Filters.Capture(), SelectedSpecies?.SpeciesId);
            Filters.Clear();
            StatusMessage = UiText.ClearedFilters;
            ClearedFilters = cleared;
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

        SetShownGames(CombineSaves(saves));
        SavePath = null;
        GameChoices = [];
        selectedGameChoice = null;
        OnPropertyChanged(nameof(SelectedGameChoice));
        ShowCombinedProgress();
        return true;
    }

    /// <summary>
    /// Updates All my games after a save is added or removed. It keeps the search, filter, selection, and tab, unless the
    /// change decides which game the species take their data from, or how many species the collection tracks.
    /// </summary>
    /// <param name="saves">The added saves that could be read, each with its local path, in the order they were added.</param>
    /// <returns><see langword="true"/> when the collection is updated; <see langword="false"/> when it isn't shown or no save was given.</returns>
    public bool UpdateAllMyGames(IReadOnlyList<(string Path, SaveFileReadResult Result)> saves)
    {
        ArgumentNullException.ThrowIfNull(saves);
        if (!ShowsAllMyGames || saves.Count == 0)
        {
            return false;
        }

        shownGames = CombineSaves(saves);
        RefreshCombinedProgress();
        return true;
    }

    private SaveCollection CombineSaves(IEnumerable<(string Path, SaveFileReadResult Result)> saves)
    {
        var games = new SaveCollection(RecentSavesViewModel.PathComparer);
        foreach (var (path, result) in saves)
        {
            games.Add(path, LoadedSave.Open(result, chosenGames, historyStore: null));
        }

        return games;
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

        var games = CombineSaves(saves.Where(save => SavePath is null || !RecentSavesViewModel.PathComparer.Equals(save.Path, SavePath)));
        Planner.CompareWith(games.Saves.Count > 0 ? games : null);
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

        games.Add(path, LoadedSave.Open(result, chosenGames, historyStore: null));
        RefreshCombinedProgress();
    }

    private void RefreshCombinedProgress()
    {
        var games = shownGames!;
        var previousData = dataSave?.Save.Family;
        dataSave = FindDataSave(games);
        SaveDetail = string.Format(CultureInfo.CurrentCulture, UiText.SaveCountFormat, games.Saves.Count);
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
        if (ShowedAllMyGamesLast != games is not null)
        {
            ShowedAllMyGamesLast = games is not null;
            SavePreferences();
        }

        if (shownGames is null && games is null)
        {
            return;
        }

        shownGames = games;
        dataSave = games is null ? null : FindDataSave(games);
        OnPropertyChanged(nameof(ShowsAllMyGames));
        UpdateListedSaves();
    }

    // The family whose reference data the detail panel shows: the open save's, or in All my games the data save's.
    private GameFamily? DataFamily => shownGames is null ? loadedSave?.Family : dataSave?.Save.Family;

    // The single game whose reference data the detail panel shows, when it's known.
    private SaveGame? DataGame => shownGames is null ? loadedSave?.Game : dataSave?.Save.Game;

    private void ShowNewProgress(PokedexProgress progress)
    {
        DismissDiagnostic();
        Help.IsShown = false;
        ClearedFilters = null;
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
        Filters.Reset(gameDataProvider is null ? null : family, progress.TotalSpecies);
        Planner.Reset();
        Collection.ResetFilters();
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
        Planner.UpdateSave(CreatePlannerSource());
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
        DismissDiagnostic();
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

        Planner.UpdateSave(CreatePlannerSource());
        UpdateSummaries();
        RefreshLists();
        RefreshSelectedSpeciesInfo();
        if (spriteLoadCancellation is not null && newlySeen.Count > 0)
        {
            BackgroundTask.Observe(LoadSpritesAsync(newlySeen, spriteLoadCancellation.Token));
        }

        return newlyCaught;
    }

    /// <summary>
    /// Says that a file couldn't be opened, why, and what to do about it.
    /// </summary>
    /// <param name="kind">Why the file couldn't be opened.</param>
    /// <param name="fileName">The file's name.</param>
    public void ShowDiagnostic(SaveFileDiagnosticKind kind, string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        // Only a file that was read can be the wrong one. The name is a guess, so it never decides whether a file is a save.
        var wrongFile = kind is SaveFileDiagnosticKind.UnsupportedFormat or SaveFileDiagnosticKind.MalformedFile
            ? WrongFileKinds.Guess(fileName)
            : null;
        var (title, text) = GetDiagnosticMessage(kind, wrongFile);
        DiagnosticTitle = string.Format(CultureInfo.CurrentCulture, title, fileName);
        // The text goes away first, so that a screen reader announces it again when the same file fails twice.
        DiagnosticText = string.Empty;
        DiagnosticText = HasProgress ? $"{text} {UiText.DiagnosticKeepsSave}" : text;
        CanReportDiagnostic = wrongFile is null;
        // The status said that the file was being read.
        StatusMessage = string.Empty;
    }

    /// <summary>
    /// Hides the message about a file that couldn't be opened.
    /// </summary>
    public void DismissDiagnostic()
    {
        DiagnosticTitle = string.Empty;
        DiagnosticText = string.Empty;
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

        RefreshLists();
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
            Updates.SkippedVersion,
            InterfaceSize,
            ShowedAllMyGamesLast));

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
        RefreshLists();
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
            CollectionForms.Show(species.SpeciesId, species.Name, forms, game, provider, ShowUnseenSpecies, owned, Collection.ShowsShinyOnly);
        }
        else
        {
            CollectionForms.Clear();
        }
    }

    private void BuildGameIndex()
    {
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
        Filters.UpdateMovesAndAbilities(index);
        Collection.UseGameIndex(index, GetListedSpeciesName);
        RefreshLists();
    }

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

        UpdateSaveButton(save.Result);
        DescribeOpenSave();
        Planner.UpdateSave(CreatePlannerSource());
        BuildGameIndex();
        UpdateSummaries();
        RefreshLists();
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

    // The menu lists a file once: an added save shows under My games, not under the recent saves.
    private void UpdateListedSaves()
    {
        // The open save counts too, because the top of the menu shows it.
        var twins = MyGames.Saves.Concat(RecentSaves.Saves)
            .DistinctBy(save => save.Path, RecentSavesViewModel.PathComparer)
            .Select(ListSave)
            .GroupBy(save => (save.Title, save.FileName))
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet();
        var myGames = MyGames.Saves.Select(ListSave).Select(MarkTwin).ToArray();
        // A list that didn't change keeps its controls, and with them the focus.
        if (!myGames.SequenceEqual(ListedMyGames))
        {
            ListedMyGames = myGames;
        }

        var recentSaves = RecentSaves.Saves
            .Select(ListSave)
            .Where(save => !save.IsOpen && !MyGames.Contains(save.Path))
            .Select(MarkTwin)
            .ToArray();
        if (!recentSaves.SequenceEqual(OtherRecentSaves))
        {
            OtherRecentSaves = recentSaves;
        }

        OnPropertyChanged(nameof(HasAllMyGames));
        OnPropertyChanged(nameof(OffersAllMyGames));
        OnPropertyChanged(nameof(ShowsMyGamesHint));
        OnPropertyChanged(nameof(MyGamesCountText));
        OnPropertyChanged(nameof(AllMyGamesAccessibleName));
        OnPropertyChanged(nameof(CanAddToMyGames));

        RecentSaveViewModel MarkTwin(RecentSaveViewModel save) => save with { HasTwin = twins.Contains((save.Title, save.FileName)) };
    }

    // The species of the Planner and the Pokédex screen, for a change that both screens follow.
    private void RefreshLists()
    {
        Planner.Refresh(CreatePlannerSource());
        if (ShowsPlanner && !Planner.HasGoals)
        {
            SetScreen(AppScreen.Pokedex);
        }

        ApplySearch();
    }

    private PlannerSource CreatePlannerSource() =>
        new(Species, viewSpecies, loadedSave, shownGames, viewPokedex, gameIndex, ShowAllSpeciesData);

    // The Pokédex screen's list. The search box and the filters change only this one.
    private void ApplySearch()
    {
        var previousSelection = SelectedSpecies;
        // The Pokédex screen lists every species of the view that the search and filters match, whatever the goal.
        var matches = SpeciesSearch.Filter(viewSpecies, Filters.CreateFilter(gameIndex, ShowAllSpeciesData));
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

    private static (string Title, string Text) GetDiagnosticMessage(SaveFileDiagnosticKind kind, WrongFileKind? wrongFile) => (kind, wrongFile) switch
    {
        (_, WrongFileKind.Game) => (UiText.DiagnosticGameTitleFormat, UiText.DiagnosticGameText),
        (_, WrongFileKind.SaveState) => (UiText.DiagnosticSaveStateTitleFormat, UiText.DiagnosticSaveStateText),
        (_, WrongFileKind.Archive) => (UiText.DiagnosticArchiveTitleFormat, UiText.DiagnosticArchiveText),
        (SaveFileDiagnosticKind.UnsupportedFormat, _) => (UiText.DiagnosticUnsupportedTitleFormat, UiText.DiagnosticUnsupportedText),
        (SaveFileDiagnosticKind.MalformedFile, _) => (UiText.DiagnosticMalformedTitleFormat, UiText.DiagnosticMalformedText),
        (SaveFileDiagnosticKind.AccessDenied, _) => (UiText.DiagnosticOpenFailedTitleFormat, UiText.DiagnosticAccessText),
        _ => (UiText.DiagnosticOpenFailedTitleFormat, UiText.DiagnosticReadText)
    };
}
