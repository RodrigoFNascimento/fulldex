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
    private readonly PokespriteImageLoader spriteLoader;
    private CancellationTokenSource? spriteLoadCancellation;
    private bool hasProgress;
    private string platformText = string.Empty;
    private string seenSummary = string.Empty;
    private string caughtSummary = string.Empty;
    private string completionSummary = string.Empty;
    private string diagnosticSummary = string.Empty;
    private IReadOnlyList<SpeciesStateViewModel> species = [];
    private IReadOnlyList<SpeciesStateViewModel> visibleSpecies = [];
    private SpeciesStateViewModel? selectedSpecies;
    private string searchText = string.Empty;
    private SpeciesStateFilterOption selectedStateFilter;
    private bool showUnseenSpecies;
    private bool unseenSpritesRequested;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
    /// </summary>
    /// <param name="speciesNameProvider">The provider used to resolve species display names.</param>
    public MainWindowViewModel(
        ISpeciesNameProvider speciesNameProvider,
        PokespriteImageLoader? spriteLoader = null)
    {
        this.speciesNameProvider = speciesNameProvider ?? throw new ArgumentNullException(nameof(speciesNameProvider));
        this.spriteLoader = spriteLoader ?? new PokespriteImageLoader();
        StateFilters =
        [
            new(SpeciesStateFilter.All, UiText.AllSpecies),
            new(SpeciesStateFilter.Caught, UiText.Caught),
            new(SpeciesStateFilter.Seen, UiText.Seen),
            new(SpeciesStateFilter.NotSeen, UiText.NotSeen)
        ];
        selectedStateFilter = StateFilters[0];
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
        set => SetProperty(ref selectedSpecies, value);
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
            }
        }
    }

    /// <summary>
    /// Displays progress from a parsed save-file result.
    /// </summary>
    /// <param name="result">The parsed save-file result.</param>
    public void ShowProgress(SaveFileReadResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var progress = result.Progress;
        SetDiagnosticSummary(string.Empty);
        HasProgress = true;
        PlatformText = string.Format(UiText.PlatformPokedexFormat, PlatformDisplayNames.Get(result.Kind));
        SeenSummary = $"{progress.SeenCount} / {progress.TotalSpecies}";
        CaughtSummary = $"{progress.CaughtCount} / {progress.TotalSpecies}";
        CompletionSummary = string.Format(
            UiText.CaughtProgressFormat,
            FormatPercentage(progress.CaughtCount, progress.TotalSpecies));
        var rows = CreateSpeciesRows(progress, speciesNameProvider);
        Species = rows;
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

    private void ApplySearch()
    {
        var previousSelection = SelectedSpecies;
        var matches = SpeciesSearch.Filter(Species, SearchText, selectedStateFilter.Filter);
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
