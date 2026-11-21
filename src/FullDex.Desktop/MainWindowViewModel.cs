using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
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
    private readonly IGameTextProvider? gameTextProvider;
    private readonly IMoveDataProvider? moveDataProvider;
    private readonly IUserPreferencesStore? preferencesStore;
    private readonly PokespriteImageLoader spriteLoader;
    private readonly Dictionary<(int SpeciesId, RegionalPokedex? Game, string Language), SpeciesDetails> loadedDetails = [];
    private readonly Dictionary<(int AbilityId, string Language), string> loadedAbilityNames = [];
    private readonly Dictionary<(int MoveId, RegionalPokedex Game), MoveBattleData> loadedMoveData = [];
    private CancellationTokenSource? moveDataCancellation;
    private SpeciesLearnset? selectedSpeciesLearnset;
    private SpeciesMovesViewModel? selectedSpeciesMoves;
    private CancellationTokenSource? speciesInfoCancellation;
    private CancellationTokenSource? abilityNamesCancellation;
    private RegionalPokedex? saveGame;
    private SaveGame? saveSingleGame;
    private SpeciesInfoViewModel selectedSpeciesInfo = SpeciesInfoViewModel.Unknown(CultureInfo.CurrentCulture);
    private SpeciesStatsViewModel? selectedSpeciesStats;
    private SpeciesTypeEffectivenessViewModel? selectedSpeciesTypeEffectiveness;
    private SpeciesAbilitiesViewModel? selectedSpeciesAbilities;
    private SpeciesEvolutionViewModel? selectedSpeciesEvolution;
    private SpeciesLocationsViewModel? selectedSpeciesLocations;
    private IReadOnlyList<SpeciesDataRow> selectedSpeciesGameDataRows = [];
    private CancellationTokenSource? spriteLoadCancellation;
    private CancellationTokenSource? pokedexViewCancellation;
    private string statusMessage = UiText.InitialStatus;
    private bool hasProgress;
    private string platformText = string.Empty;
    private string seenSummary = string.Empty;
    private string caughtSummary = string.Empty;
    private string completionSummary = string.Empty;
    private string diagnosticSummary = string.Empty;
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
    public MainWindowViewModel(
        ISpeciesNameProvider speciesNameProvider,
        IRegionalPokedexProvider? regionalPokedexProvider = null,
        PokespriteImageLoader? spriteLoader = null,
        ISpeciesDetailsProvider? speciesDetailsProvider = null,
        IUserPreferencesStore? preferencesStore = null,
        ISpeciesGameDataProvider? gameDataProvider = null,
        IGameTextProvider? gameTextProvider = null,
        IMoveDataProvider? moveDataProvider = null)
    {
        this.speciesNameProvider = speciesNameProvider ?? throw new ArgumentNullException(nameof(speciesNameProvider));
        this.regionalPokedexProvider = regionalPokedexProvider;
        this.speciesDetailsProvider = speciesDetailsProvider;
        this.gameDataProvider = gameDataProvider;
        this.gameTextProvider = gameTextProvider;
        this.moveDataProvider = moveDataProvider;
        this.spriteLoader = spriteLoader ?? new PokespriteImageLoader();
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
    }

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
    /// Gets the platform of the loaded save file.
    /// </summary>
    public string PlatformText
    {
        get => platformText;
        private set => SetProperty(ref platformText, value);
    }

    /// <summary>
    /// Gets the seen progress summary.
    /// </summary>
    public string SeenSummary
    {
        get => seenSummary;
        private set => SetProperty(ref seenSummary, value);
    }

    /// <summary>
    /// Gets the caught progress summary.
    /// </summary>
    public string CaughtSummary
    {
        get => caughtSummary;
        private set => SetProperty(ref caughtSummary, value);
    }

    /// <summary>
    /// Gets the completion percentage summary.
    /// </summary>
    public string CompletionSummary
    {
        get => completionSummary;
        private set => SetProperty(ref completionSummary, value);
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
        set => SetProperty(ref statusMessage, value ?? string.Empty);
    }

    /// <summary>
    /// Gets the Pokédexes the species list can show: the national Pokédex and, when known, the save's regional Pokédex.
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
    /// Gets a value indicating whether the loaded save has a regional Pokédex to switch to.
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
    /// Gets the areas shown in the Area tab, or <see langword="null"/> when the selected species doesn't show them.
    /// </summary>
    public SpeciesLocationsViewModel? SelectedSpeciesLocations
    {
        get => selectedSpeciesLocations;
        private set => SetProperty(ref selectedSpeciesLocations, value);
    }

    /// <summary>
    /// Gets the moves shown in the Moves tab, or <see langword="null"/> when the selected species doesn't show them.
    /// </summary>
    public SpeciesMovesViewModel? SelectedSpeciesMoves
    {
        get => selectedSpeciesMoves;
        private set => SetProperty(ref selectedSpeciesMoves, value);
    }

    /// <summary>
    /// Gets the evolution family shown in the Evolution tab, or <see langword="null"/> when the selected species doesn't show it.
    /// </summary>
    public SpeciesEvolutionViewModel? SelectedSpeciesEvolution
    {
        get => selectedSpeciesEvolution;
        private set => SetProperty(ref selectedSpeciesEvolution, value);
    }

    /// <summary>
    /// Gets the abilities shown in the Info tab, or <see langword="null"/> when the selected species doesn't show them.
    /// </summary>
    public SpeciesAbilitiesViewModel? SelectedSpeciesAbilities
    {
        get => selectedSpeciesAbilities;
        private set
        {
            if (SetProperty(ref selectedSpeciesAbilities, value))
            {
                OnSelectedSpeciesDataRowsChanged();
            }
        }
    }

    /// <summary>
    /// Gets the reference data rows shown in the Info tab below the Pokédex description, in display order.
    /// </summary>
    public IReadOnlyList<SpeciesDataRow> SelectedSpeciesDataRows =>
        [.. SelectedSpeciesAbilities?.Rows ?? [], .. selectedSpeciesGameDataRows];

    /// <summary>
    /// Gets a value indicating whether the Info tab shows reference data rows.
    /// </summary>
    public bool HasSelectedSpeciesDataRows => SelectedSpeciesDataRows.Count > 0;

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
    /// Gets a value indicating whether the Evolution tab is shown in the detail panel.
    /// </summary>
    public bool IsEvolutionTabSelected => SelectedDetailTab?.Tab == SpeciesDetailTab.Evolution;

    /// <summary>
    /// Gets the task that completes when the entry and ability names of the most recently selected species have been shown.
    /// </summary>
    internal Task SpeciesInfoChange { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets or sets how long a species must stay selected before its entry is downloaded, so moving through the list doesn't send a request per row.
    /// </summary>
    internal TimeSpan SpeciesInfoDownloadDelay { get; set; } = TimeSpan.FromMilliseconds(150);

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
    /// Selects a species of the evolution family in the list, clearing the search and state filter when they hide it.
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

        var progress = result.Progress;
        saveGame = result.RegionalPokedex;
        saveSingleGame = result.Game;
        SetDiagnosticSummary(string.Empty);
        HasProgress = true;
        PlatformText = string.Format(UiText.PlatformPokedexFormat, PlatformDisplayNames.Get(result.Kind));
        var rows = CreateSpeciesRows(progress, speciesNameProvider);
        Species = rows;
        CancelPokedexViewLoad();
        PokedexViews = result.RegionalPokedex is { } regionalPokedex && regionalPokedexProvider is not null
            ? [PokedexViewOption.National, PokedexViewOption.ForRegion(regionalPokedex)]
            : [PokedexViewOption.National];
        selectedPokedexView = PokedexViews[0];
        OnPropertyChanged(nameof(SelectedPokedexView));
        PokedexViewChange = Task.CompletedTask;
        viewSpecies = rows;
        UpdateSummaries();
        spriteLoadCancellation?.Cancel();
        spriteLoadCancellation?.Dispose();
        spriteLoadCancellation = new CancellationTokenSource();
        unseenSpritesRequested = false;
        ApplyUnseenVisibility();
        _ = LoadSpritesAsync(rows.Where(row => !row.IsNotSeen), spriteLoadCancellation.Token);
    }

    /// <summary>
    /// Displays a categorized save-file diagnostic.
    /// </summary>
    /// <param name="outcome">The failed save-file read outcome.</param>
    public void ShowDiagnostic(SaveFileReadOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        if (outcome.Succeeded || outcome.DiagnosticKind is null || outcome.ErrorMessage is null)
        {
            SetDiagnosticSummary(string.Empty);
            return;
        }

        SetDiagnosticSummary($"{GetDiagnosticTitle(outcome.DiagnosticKind.Value)}: {outcome.ErrorMessage}");
    }

    private static List<SpeciesStateViewModel> CreateSpeciesRows(
        PokedexProgress progress,
        ISpeciesNameProvider speciesNameProvider)
    {
        var rows = new List<SpeciesStateViewModel>(progress.TotalSpecies);
        for (var speciesId = 1; speciesId <= progress.TotalSpecies; speciesId++)
        {
            var state = progress.CaughtSpecies.Contains(speciesId)
                ? SpeciesProgressState.Caught
                : progress.SeenSpecies.Contains(speciesId)
                    ? SpeciesProgressState.Seen
                    : SpeciesProgressState.NotSeen;

            rows.Add(new SpeciesStateViewModel(
                speciesId,
                speciesNameProvider.GetName(speciesId)
                    ?? string.Format(UiText.SpeciesNameFormat, speciesId),
                state));
        }

        return rows;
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
            _ = LoadSpritesAsync(Species.Where(row => row.IsNotSeen), spriteLoadCancellation.Token);
        }

        ApplySearch();
    }

    private async Task ApplyPokedexViewAsync(PokedexViewOption option)
    {
        CancelPokedexViewLoad();
        if (option.Pokedex is not { } regionalPokedex || regionalPokedexProvider is null)
        {
            ShowView(Species, Species.Select(row => row.SpeciesId).ToArray());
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
                regionalEntries.Select(entry => entry.RegionalNumber).ToArray());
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

        (int SpeciesId, RegionalPokedex? Game, string Language) key =
            (row.SpeciesId, saveGame, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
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

    private bool ShowsSpeciesData(SpeciesStateViewModel row) =>
        row.IsCaught || (ShowAllSpeciesData && row.ShowsIdentity);

    private void RefreshSelectedSpeciesInfo()
    {
        UpdateDetailTabs();
        SpeciesInfoChange = Task.WhenAll(LoadSpeciesInfoAsync(SelectedSpecies), LoadAbilityNamesAsync());
    }

    private async Task LoadAbilityNamesAsync()
    {
        abilityNamesCancellation?.Cancel();
        abilityNamesCancellation?.Dispose();
        abilityNamesCancellation = null;

        var source = GetSelectedGameDataSource();
        if (source?.Provider.GetAbilities(source.Value.SpeciesId, source.Value.Game) is not { } abilities
            || gameTextProvider is null)
        {
            SelectedSpeciesAbilities = null;
            return;
        }

        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var abilityIds = abilities.Regular.Append(abilities.HiddenAbilityId ?? 0).Where(id => id > 0).Distinct().ToArray();
        if (abilityIds.All(id => loadedAbilityNames.ContainsKey((id, language))))
        {
            SelectedSpeciesAbilities = SpeciesAbilitiesViewModel.FromNames(
                abilities,
                abilityIds.ToDictionary(id => id, id => loadedAbilityNames[(id, language)]));
            return;
        }

        var cancellation = new CancellationTokenSource();
        abilityNamesCancellation = cancellation;
        SelectedSpeciesAbilities = SpeciesAbilitiesViewModel.Loading(abilities);
        try
        {
            if (SpeciesInfoDownloadDelay > TimeSpan.Zero)
            {
                await Task.Delay(SpeciesInfoDownloadDelay, cancellation.Token);
            }

            var names = new Dictionary<int, string>();
            foreach (var id in abilityIds)
            {
                names[id] = await gameTextProvider.GetAbilityNameAsync(id, language, cancellation.Token);
            }

            if (!cancellation.IsCancellationRequested)
            {
                foreach (var (id, name) in names)
                {
                    loadedAbilityNames[(id, language)] = name;
                }

                SelectedSpeciesAbilities = SpeciesAbilitiesViewModel.FromNames(abilities, names);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (GameTextUnavailableException)
        {
            if (!cancellation.IsCancellationRequested)
            {
                SelectedSpeciesAbilities = SpeciesAbilitiesViewModel.Unavailable(abilities);
            }
        }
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
        var gameDataRows = new List<SpeciesDataRow>();
        if (source?.Provider.GetGenderRatio(source.Value.SpeciesId, source.Value.Game) is { } genderRatio)
        {
            gameDataRows.Add(SpeciesGenderRow.Create(genderRatio, culture));
        }

        if (source?.Provider.GetTrainingData(source.Value.SpeciesId, source.Value.Game) is { } training)
        {
            gameDataRows.AddRange(SpeciesTrainingRows.Create(training, culture));
        }

        if (source?.Provider.GetBreedingData(source.Value.SpeciesId, source.Value.Game) is { } breeding)
        {
            gameDataRows.AddRange(SpeciesBreedingRows.Create(breeding, culture));
        }

        SetSelectedSpeciesGameDataRows(gameDataRows);
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        selectedSpeciesLearnset = source?.Provider.GetLearnset(source.Value.SpeciesId, source.Value.Game, language) is { } learnset
            && SpeciesMovesViewModel.HasMoves(learnset)
                ? learnset
                : null;
        SelectedSpeciesLocations = source?.Provider.GetLocations(source.Value.SpeciesId, source.Value.Game, language, saveSingleGame) is { } locations
            ? SpeciesLocationsViewModel.FromLocations(
                locations,
                culture,
                source.Value.Provider.GetRegionMap(source.Value.Game))
            : null;
        SelectedSpeciesEvolution = SelectedSpecies is { } selected
            && source?.Provider.GetEvolutionChain(source.Value.SpeciesId, source.Value.Game, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) is { } chain
                ? SpeciesEvolutionViewModel.FromChain(
                    chain,
                    selected.SpeciesId,
                    GetListedSpeciesName,
                    speciesId => viewSpecies.Any(row => row.SpeciesId == speciesId),
                    culture)
                : null;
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

            if (SelectedSpeciesLocations is not null)
            {
                tabs.Add(SpeciesDetailTabOption.For(SpeciesDetailTab.Area));
            }
        }

        if (!tabs.SequenceEqual(DetailTabs))
        {
            DetailTabs = tabs;
        }

        SetSelectedDetailTab(DetailTabs.FirstOrDefault(option => option.Tab == preferredDetailTab) ?? DetailTabs.FirstOrDefault());
    }

    private void SetSelectedSpeciesGameDataRows(IReadOnlyList<SpeciesDataRow> rows)
    {
        if (!rows.SequenceEqual(selectedSpeciesGameDataRows))
        {
            selectedSpeciesGameDataRows = rows;
            OnSelectedSpeciesDataRowsChanged();
        }
    }

    private void OnSelectedSpeciesDataRowsChanged()
    {
        OnPropertyChanged(nameof(SelectedSpeciesDataRows));
        OnPropertyChanged(nameof(HasSelectedSpeciesDataRows));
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
        }

        MovesChange = LoadMovesAsync();
    }

    private async Task LoadMovesAsync()
    {
        moveDataCancellation?.Cancel();
        moveDataCancellation?.Dispose();
        moveDataCancellation = null;

        if (!IsMovesTabSelected || selectedSpeciesLearnset is not { } learnset || saveGame is not { } game)
        {
            SelectedSpeciesMoves = null;
            return;
        }

        var culture = CultureInfo.CurrentCulture;
        var moveIds = SpeciesMovesViewModel.GetMoveIds(learnset);
        var known = new Dictionary<int, MoveBattleData>();
        foreach (var id in moveIds)
        {
            if (loadedMoveData.TryGetValue((id, game), out var data))
            {
                known[id] = data;
            }
        }

        var missing = moveIds.Where(id => !known.ContainsKey(id)).ToArray();
        if (missing.Length == 0 || moveDataProvider is null)
        {
            SelectedSpeciesMoves = SpeciesMovesViewModel.Create(learnset, game, known, isLoading: false, culture);
            return;
        }

        var cancellation = new CancellationTokenSource();
        moveDataCancellation = cancellation;
        SelectedSpeciesMoves = SpeciesMovesViewModel.Create(learnset, game, known, isLoading: true, culture);
        try
        {
            if (SpeciesInfoDownloadDelay > TimeSpan.Zero)
            {
                await Task.Delay(SpeciesInfoDownloadDelay, cancellation.Token);
            }

            using var throttle = new SemaphoreSlim(MoveDataRequestLimit);
            var failed = false;
            await Task.WhenAll(missing.Select(async id =>
            {
                await throttle.WaitAsync(cancellation.Token);
                try
                {
                    var data = await moveDataProvider.GetMoveAsync(id, game, cancellation.Token);
                    lock (known)
                    {
                        known[id] = data;
                    }
                }
                catch (MoveDataUnavailableException)
                {
                    failed = true;
                }
                finally
                {
                    throttle.Release();
                }
            }));

            if (!cancellation.IsCancellationRequested)
            {
                foreach (var (id, data) in known)
                {
                    loadedMoveData[(id, game)] = data;
                }

                SelectedSpeciesMoves = SpeciesMovesViewModel.Create(learnset, game, known, isLoading: false, culture);
                if (failed)
                {
                    StatusMessage = UiText.MoveDataUnavailable;
                }
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
    }


    // A few requests at a time keep the first visit quick without flooding PokéAPI.
    private const int MoveDataRequestLimit = 4;

    private string GetListedSpeciesName(int speciesId) =>
        species.FirstOrDefault(row => row.SpeciesId == speciesId)?.DisplayName
            ?? speciesNameProvider.GetName(speciesId)
            ?? UiText.UnknownSpeciesName;

    private (ISpeciesGameDataProvider Provider, int SpeciesId, RegionalPokedex Game)? GetSelectedGameDataSource() =>
        SelectedSpecies is { } row && ShowsSpeciesData(row) && saveGame is { } game && gameDataProvider is not null
            ? (gameDataProvider, row.SpeciesId, game)
            : null;

    private void SavePreferences() =>
        preferencesStore?.Save(new UserPreferences(ShowUnseenSpecies, ShowAllSpeciesData));

    private void CancelPokedexViewLoad()
    {
        pokedexViewCancellation?.Cancel();
        pokedexViewCancellation?.Dispose();
        pokedexViewCancellation = null;
    }

    private void ShowView(IReadOnlyList<SpeciesStateViewModel> rows, IReadOnlyList<int> displayNumbers)
    {
        for (var index = 0; index < rows.Count; index++)
        {
            rows[index].SetDisplayNumber(displayNumbers[index]);
        }

        viewSpecies = rows;
        UpdateSummaries();
        ApplySearch();
    }

    private void UpdateSummaries()
    {
        var total = viewSpecies.Count;
        var seen = viewSpecies.Count(row => !row.IsNotSeen);
        var caught = viewSpecies.Count(row => row.IsCaught);
        SeenSummary = $"{seen} / {total}";
        CaughtSummary = $"{caught} / {total}";
        CompletionSummary = string.Format(UiText.CaughtProgressFormat, FormatPercentage(caught, total));
    }

    private void ApplySearch()
    {
        var previousSelection = SelectedSpecies;
        var matches = SpeciesSearch.Filter(viewSpecies, SearchText, selectedStateFilter.Filter);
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
}
