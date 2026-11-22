using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;

namespace FullDex.Desktop;

/// <summary>
/// Exposes the reference data rows of the Info tab, below the Pokédex description, and loads their ability names.
/// </summary>
internal sealed class InfoTabViewModel : ObservableObject
{
    private readonly IGameTextProvider? gameTextProvider;
    private readonly Dictionary<(int AbilityId, string Language), string> loadedAbilityNames = [];
    private CancellationTokenSource? abilityNamesCancellation;
    private SpeciesAbilitiesViewModel? abilities;
    private IReadOnlyList<SpeciesDataRow> gameDataRows = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="InfoTabViewModel"/> class.
    /// </summary>
    /// <param name="gameTextProvider">The provider of localized ability names, or <see langword="null"/> to hide the abilities.</param>
    public InfoTabViewModel(IGameTextProvider? gameTextProvider)
    {
        this.gameTextProvider = gameTextProvider;
    }

    /// <summary>
    /// Gets the abilities of the selected species, or <see langword="null"/> when it doesn't show them.
    /// </summary>
    public SpeciesAbilitiesViewModel? Abilities
    {
        get => abilities;
        private set
        {
            if (SetProperty(ref abilities, value))
            {
                OnDataRowsChanged();
            }
        }
    }

    /// <summary>
    /// Gets the reference data rows in display order: abilities, gender ratio, catching and training, then breeding.
    /// </summary>
    public IReadOnlyList<SpeciesDataRow> DataRows => [.. Abilities?.Rows ?? [], .. gameDataRows];

    /// <summary>
    /// Gets a value indicating whether the tab shows reference data rows.
    /// </summary>
    public bool HasDataRows => DataRows.Count > 0;

    /// <summary>
    /// Gets or sets how long a species must stay selected before its ability names are downloaded.
    /// </summary>
    internal TimeSpan DownloadDelay { get; set; }

    /// <summary>
    /// Shows the reference data of a species, and loads its ability names.
    /// </summary>
    /// <param name="source">Where to read the data, or <see langword="null"/> when the selected species doesn't show it.</param>
    /// <returns>A task that completes when the ability names are shown.</returns>
    public Task ShowAsync(SpeciesGameDataSource? source)
    {
        SetGameDataRows(source is { } value ? CreateGameDataRows(value, CultureInfo.CurrentCulture) : []);
        return LoadAbilityNamesAsync(source);
    }

    private static List<SpeciesDataRow> CreateGameDataRows(SpeciesGameDataSource source, CultureInfo culture)
    {
        var rows = new List<SpeciesDataRow>();
        if (source.Provider.GetGenderRatio(source.SpeciesId, source.Game) is { } genderRatio)
        {
            rows.Add(SpeciesGenderRow.Create(genderRatio, culture));
        }

        if (source.Provider.GetTrainingData(source.SpeciesId, source.Game) is { } training)
        {
            rows.AddRange(SpeciesTrainingRows.Create(training, culture));
        }

        if (source.Provider.GetBreedingData(source.SpeciesId, source.Game) is { } breeding)
        {
            rows.AddRange(SpeciesBreedingRows.Create(breeding, culture));
        }

        return rows;
    }

    private async Task LoadAbilityNamesAsync(SpeciesGameDataSource? source)
    {
        abilityNamesCancellation?.Cancel();
        abilityNamesCancellation?.Dispose();
        abilityNamesCancellation = null;

        if (source?.Provider.GetAbilities(source.Value.SpeciesId, source.Value.Game) is not { } speciesAbilities
            || gameTextProvider is null)
        {
            Abilities = null;
            return;
        }

        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var abilityIds = speciesAbilities.Regular.Append(speciesAbilities.HiddenAbilityId ?? 0).Where(id => id > 0).Distinct().ToArray();
        if (abilityIds.All(id => loadedAbilityNames.ContainsKey((id, language))))
        {
            Abilities = SpeciesAbilitiesViewModel.FromNames(
                speciesAbilities,
                abilityIds.ToDictionary(id => id, id => loadedAbilityNames[(id, language)]));
            return;
        }

        var cancellation = new CancellationTokenSource();
        abilityNamesCancellation = cancellation;
        Abilities = SpeciesAbilitiesViewModel.Loading(speciesAbilities);
        try
        {
            if (DownloadDelay > TimeSpan.Zero)
            {
                await Task.Delay(DownloadDelay, cancellation.Token);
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

                Abilities = SpeciesAbilitiesViewModel.FromNames(speciesAbilities, names);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (GameTextUnavailableException)
        {
            if (!cancellation.IsCancellationRequested)
            {
                Abilities = SpeciesAbilitiesViewModel.Unavailable(speciesAbilities);
            }
        }
    }

    private void SetGameDataRows(IReadOnlyList<SpeciesDataRow> rows)
    {
        if (!rows.SequenceEqual(gameDataRows))
        {
            gameDataRows = rows;
            OnDataRowsChanged();
        }
    }

    private void OnDataRowsChanged()
    {
        OnPropertyChanged(nameof(DataRows));
        OnPropertyChanged(nameof(HasDataRows));
    }
}
