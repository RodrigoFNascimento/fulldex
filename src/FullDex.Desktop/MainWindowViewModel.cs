using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Exposes the loaded save-file progress for the main window.
/// </summary>
internal sealed class MainWindowViewModel : ObservableObject
{
    private bool hasProgress;
    private string platformText = string.Empty;
    private string seenSummary = string.Empty;
    private string caughtSummary = string.Empty;
    private string completionSummary = string.Empty;
    private IReadOnlyList<SpeciesStateViewModel> species = [];

    /// <summary>
    /// Gets a value indicating whether progress has been loaded.
    /// </summary>
    public bool HasProgress
    {
        get => hasProgress;
        private set => SetProperty(ref hasProgress, value);
    }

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
        HasProgress = true;
        PlatformText = $"{result.Kind} Pokédex";
        SeenSummary = $"{progress.SeenCount} / {progress.TotalSpecies}";
        CaughtSummary = $"{progress.CaughtCount} / {progress.TotalSpecies}";
        CompletionSummary = $"{FormatPercentage(progress.CaughtCount, progress.TotalSpecies)} caught";
        Species = CreateSpeciesRows(progress);
    }

    private static List<SpeciesStateViewModel> CreateSpeciesRows(PokedexProgress progress)
    {
        var rows = new List<SpeciesStateViewModel>(progress.TotalSpecies);
        for (var speciesId = 1; speciesId <= progress.TotalSpecies; speciesId++)
        {
            var state = progress.CaughtSpecies.Contains(speciesId)
                ? "Caught"
                : progress.SeenSpecies.Contains(speciesId)
                    ? "Seen"
                    : "Not seen";

            rows.Add(new SpeciesStateViewModel(
                speciesId,
                $"Species #{speciesId}",
                state));
        }

        return rows;
    }

    private static string FormatPercentage(int value, int total)
    {
        var percentage = total > 0 ? value * 100d / total : 0d;
        return $"{percentage:0.#}%";
    }
}
