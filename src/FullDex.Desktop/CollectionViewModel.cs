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
        ArgumentNullException.ThrowIfNull(viewSpecies);
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(getFormName);

        var places = new StoredPokemonPlaces(progress.BoxNames, game);
        var bySpecies = progress.StoredPokemon.ToLookup(pokemon => pokemon.SpeciesId);
        allRows = [.. viewSpecies.Select(row => CreateRow(row, bySpecies[row.SpeciesId].ToArray(), progress, places, getFormName))];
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
        StoredPokemon[] stored,
        PokedexProgress progress,
        StoredPokemonPlaces places,
        Func<int, int, string?> getFormName)
    {
        var recorded = progress.Forms.GetValueOrDefault(species.SpeciesId);
        var described = stored
            .Select(pokemon => places.Describe(pokemon, GetFormName(pokemon, recorded is not null, species.Name, getFormName)))
            .ToArray();
        var placeNames = stored.Select(places.GetShortName).Distinct().ToArray();
        var formsOwned = recorded is null ? 0 : recorded.Forms.Count(form => stored.Any(pokemon => pokemon.Form == form));
        return new CollectionRowViewModel(species, described, placeNames, formsOwned, recorded?.Forms.Count ?? 0);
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
/// Identifies which species the Collection screen lists.
/// </summary>
internal enum CollectionFilter
{
    /// <summary>Every species of the view.</summary>
    All,

    /// <summary>The species the player owns.</summary>
    Owned,

    /// <summary>The species the player doesn't own, the living dex's checklist.</summary>
    NotOwned
}
