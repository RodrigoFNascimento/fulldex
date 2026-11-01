using CommunityToolkit.Mvvm.ComponentModel;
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
    private bool hasProgress;
    private string platformText = string.Empty;
    private string seenSummary = string.Empty;
    private string caughtSummary = string.Empty;
    private string completionSummary = string.Empty;
    private string diagnosticSummary = string.Empty;
    private IReadOnlyList<SpeciesStateViewModel> species = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
    /// </summary>
    /// <param name="speciesNameProvider">The provider used to resolve species display names.</param>
    public MainWindowViewModel(ISpeciesNameProvider speciesNameProvider)
    {
        this.speciesNameProvider = speciesNameProvider ?? throw new ArgumentNullException(nameof(speciesNameProvider));
    }

    /// <summary>
    /// Gets a value indicating whether progress has been loaded.
    /// </summary>
    public bool HasProgress
    {
        get => hasProgress;
        private set => SetProperty(ref hasProgress, value);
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
    /// Displays progress from a parsed save-file result.
    /// </summary>
    /// <param name="result">The parsed save-file result.</param>
    public void ShowProgress(SaveFileReadResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var progress = result.Progress;
        SetDiagnosticSummary(string.Empty);
        HasProgress = true;
        PlatformText = $"{result.Kind} Pokédex";
        SeenSummary = $"{progress.SeenCount} / {progress.TotalSpecies}";
        CaughtSummary = $"{progress.CaughtCount} / {progress.TotalSpecies}";
        CompletionSummary = string.Format(
            UiText.CaughtProgressFormat,
            FormatPercentage(progress.CaughtCount, progress.TotalSpecies));
        Species = CreateSpeciesRows(progress, speciesNameProvider);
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
                ? UiText.Caught
                : progress.SeenSpecies.Contains(speciesId)
                    ? UiText.Seen
                    : UiText.Get("NotSeen");

            rows.Add(new SpeciesStateViewModel(
                speciesId,
                speciesNameProvider.GetName(speciesId)
                    ?? string.Format(UiText.SpeciesNameFormat, speciesId),
                state));
        }

        return rows;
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
