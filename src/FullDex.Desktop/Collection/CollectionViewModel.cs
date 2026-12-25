using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Exposes the Collection screen: each species of the current Pokédex view with how many of it the player owns, where
/// they are, and the forms owned.
/// </summary>
internal sealed class CollectionViewModel : ObservableObject
{
    private IReadOnlyList<CollectionRowViewModel> allRows = [];
    private IReadOnlyList<CollectionRowViewModel> rows = [];
    private CollectionRowViewModel? selectedRow;
    private SpeciesListOption<CollectionFilter> selectedFilter;
    private string searchText = string.Empty;
    private string summary = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="CollectionViewModel"/> class.
    /// </summary>
    public CollectionViewModel()
    {
        selectedFilter = Filters[0];
    }

    /// <summary>
    /// Gets the buttons above the list: every species, the owned ones, and the ones the player doesn't own.
    /// </summary>
    public IReadOnlyList<SpeciesListOption<CollectionFilter>> Filters { get; } =
    [
        new(CollectionFilter.All, UiText.AllSpecies),
        new(CollectionFilter.Owned, UiText.OwnedOnly),
        new(CollectionFilter.NotOwned, UiText.NotOwned)
    ];

    /// <summary>
    /// Gets or sets which species the list shows. Setting it to <see langword="null"/>, as a list does when it's cleared,
    /// does nothing.
    /// </summary>
    public SpeciesListOption<CollectionFilter>? SelectedFilter
    {
        get => selectedFilter;
        set
        {
            if (value is not null && SetProperty(ref selectedFilter, value))
            {
                ApplyFilter();
            }
        }
    }

    /// <summary>
    /// Gets or sets the text typed in the Collection screen's search box, which matches as the Pokédex screen's does.
    /// </summary>
    public string SearchText
    {
        get => searchText;
        set
        {
            if (SetProperty(ref searchText, value ?? string.Empty))
            {
                ApplyFilter();
            }
        }
    }

    /// <summary>
    /// Gets the species the list shows, in the order of the current Pokédex view.
    /// </summary>
    public IReadOnlyList<CollectionRowViewModel> Rows
    {
        get => rows;
        private set
        {
            if (SetProperty(ref rows, value))
            {
                OnPropertyChanged(nameof(HasNoMatches));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether no species match the search and the chosen button.
    /// </summary>
    public bool HasNoMatches => allRows.Count > 0 && Rows.Count == 0;

    /// <summary>
    /// Gets or sets the species the panel shows. Setting it to <see langword="null"/>, as a list does when it's cleared,
    /// keeps the current one.
    /// </summary>
    public CollectionRowViewModel? SelectedRow
    {
        get => selectedRow;
        set
        {
            if ((value is not null || Rows.Count == 0) && SetProperty(ref selectedRow, value))
            {
                OnPropertyChanged(nameof(HasSelection));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the panel shows a species.
    /// </summary>
    public bool HasSelection => SelectedRow is not null;

    /// <summary>
    /// Gets the header's count for the whole view, for example "212 of 386 species owned · 540 Pokémon".
    /// </summary>
    public string Summary
    {
        get => summary;
        private set => SetProperty(ref summary, value);
    }

    /// <summary>
    /// Shows the Pokémon the player owns for the species of a Pokédex view, keeping the search, the chosen button,
    /// and the selected species.
    /// </summary>
    /// <param name="viewSpecies">The species of the current Pokédex view, in its order.</param>
    /// <param name="progress">The save's progress, with the Pokémon the player owns and the box names.</param>
    /// <param name="game">The save's game, or <see langword="null"/> when it isn't known.</param>
    /// <param name="getFormName">Gets the name of a species' form, or <see langword="null"/> when it has none.</param>
    public void Show(
        IReadOnlyList<SpeciesStateViewModel> viewSpecies,
        PokedexProgress progress,
        GameFamily? game,
        Func<int, int, string?> getFormName)
    {
        ArgumentNullException.ThrowIfNull(progress);

        Show(viewSpecies, [new CollectionSave(null, progress, game, getFormName)], progress.Forms);
    }

    /// <summary>
    /// Shows the Pokémon the player owns across their games, All my games, for the species of a Pokédex view, keeping
    /// the search, the chosen button, and the selected species. Each place starts with its save's name, for example
    /// "LeafGreen · Box 3", and no forms are counted, because each game records its own.
    /// </summary>
    /// <param name="viewSpecies">The species of the combined Pokédex view, in its order.</param>
    /// <param name="saves">The saves, each with its name, in the order they were added.</param>
    public void ShowCombined(IReadOnlyList<SpeciesStateViewModel> viewSpecies, IReadOnlyList<CollectionSave> saves)
    {
        ArgumentNullException.ThrowIfNull(saves);

        Show(viewSpecies, saves, new Dictionary<int, SpeciesForms>());
    }

    private void Show(
        IReadOnlyList<SpeciesStateViewModel> viewSpecies,
        IReadOnlyList<CollectionSave> saves,
        IReadOnlyDictionary<int, SpeciesForms> recordedForms)
    {
        ArgumentNullException.ThrowIfNull(viewSpecies);

        var isCombined = saves.Any(save => save.Name is not null);
        var stored = saves
            .SelectMany(save =>
            {
                var places = new StoredPokemonPlaces(save.Progress.BoxNames, save.Game, save.Name);
                return save.Progress.StoredPokemon.Select(pokemon => new SavedPokemon(pokemon, places, save.GetFormName));
            })
            .ToLookup(saved => saved.Pokemon.SpeciesId);
        allRows = [.. viewSpecies.Select(row => CreateRow(row, stored[row.SpeciesId].ToArray(), recordedForms.GetValueOrDefault(row.SpeciesId), isCombined))];
        var ownedSpecies = allRows.Count(row => row.IsOwned);
        Summary = string.Format(
            CultureInfo.CurrentCulture,
            UiText.CollectionSummaryFormat,
            ownedSpecies,
            allRows.Count,
            allRows.Sum(row => row.OwnedCount));
        ApplyFilter();
    }

    /// <summary>
    /// Updates the text that includes the species' names and the rows the search matches, after an option hid or
    /// revealed the names of unseen species.
    /// </summary>
    public void RefreshNames()
    {
        foreach (var row in allRows)
        {
            row.RefreshName();
        }

        ApplyFilter();
    }

    /// <summary>
    /// Clears the search and shows every species, as when a new save opens.
    /// </summary>
    public void ResetFilters()
    {
        searchText = string.Empty;
        selectedFilter = Filters[0];
        selectedRow = null;
        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedFilter));
        OnPropertyChanged(nameof(SelectedRow));
        OnPropertyChanged(nameof(HasSelection));
    }

    private static CollectionRowViewModel CreateRow(
        SpeciesStateViewModel species,
        SavedPokemon[] stored,
        SpeciesForms? recorded,
        bool isCombined)
    {
        var described = stored
            .Select(saved => saved.Places.Describe(
                saved.Pokemon,
                GetFormName(saved.Pokemon, recorded is not null, species.Name, saved.GetFormName)))
            .ToArray();
        var placeNames = stored.Select(saved => saved.Places.GetShortName(saved.Pokemon)).Distinct().ToArray();
        var formsOwned = recorded is null ? 0 : recorded.Forms.Count(form => stored.Any(saved => saved.Pokemon.Form == form));
        return new CollectionRowViewModel(species, described, placeNames, formsOwned, recorded?.Forms.Count ?? 0, isCombined);
    }

    // The regular form is named only for a species whose forms the game records, such as Burmy's Plant Cloak, so most
    // species don't repeat their own name on every line.
    private static string? GetFormName(StoredPokemon pokemon, bool hasRecordedForms, string speciesName, Func<int, int, string?> getFormName)
    {
        if (pokemon.Form == 0 && !hasRecordedForms)
        {
            return null;
        }

        var name = getFormName(pokemon.SpeciesId, pokemon.Form);
        return string.IsNullOrWhiteSpace(name) || name == speciesName ? null : name;
    }

    // A Pokémon with the words for its save's places and forms.
    private sealed record SavedPokemon(StoredPokemon Pokemon, StoredPokemonPlaces Places, Func<int, int, string?> GetFormName);

    private void ApplyFilter()
    {
        var matches = SpeciesSearch.Filter(allRows.Select(row => row.Species), SearchText, SpeciesStateFilter.All)
            .Select(species => species.SpeciesId)
            .ToHashSet();
        var previous = selectedRow?.SpeciesId;
        Rows = [.. allRows.Where(row => matches.Contains(row.SpeciesId) && selectedFilter.Value switch
        {
            CollectionFilter.Owned => row.IsOwned,
            CollectionFilter.NotOwned => !row.IsOwned,
            _ => true
        })];
        var selection = Rows.FirstOrDefault(row => row.SpeciesId == previous) ?? Rows.FirstOrDefault();
        if (!ReferenceEquals(selection, selectedRow))
        {
            selectedRow = selection;
            OnPropertyChanged(nameof(SelectedRow));
            OnPropertyChanged(nameof(HasSelection));
        }
    }
}

/// <summary>
/// One save whose Pokémon the Collection screen lists.
/// </summary>
/// <param name="Name">
/// The save's name, which starts each of its places in All my games, for example "LeafGreen", or <see langword="null"/>
/// when the screen shows one save.
/// </param>
/// <param name="Progress">The save's progress, with the Pokémon the player owns and the box names.</param>
/// <param name="Game">The save's game, or <see langword="null"/> when it isn't known.</param>
/// <param name="GetFormName">Gets the name of a species' form in the save's game, or <see langword="null"/> when it has none.</param>
internal sealed record CollectionSave(
    string? Name,
    PokedexProgress Progress,
    GameFamily? Game,
    Func<int, int, string?> GetFormName)
{
    /// <summary>
    /// Gets the function that names a species' form in the save's game.
    /// </summary>
    public Func<int, int, string?> GetFormName { get; } = GetFormName ?? throw new ArgumentNullException(nameof(GetFormName));
}

/// <summary>
/// Identifies which species the Collection screen lists.
/// </summary>
internal enum CollectionFilter
{
    /// <summary>
    /// Every species of the view.
    /// </summary>
    All,

    /// <summary>
    /// The species the player owns.
    /// </summary>
    Owned,

    /// <summary>
    /// The species the player doesn't own, the living dex's checklist.
    /// </summary>
    NotOwned
}
