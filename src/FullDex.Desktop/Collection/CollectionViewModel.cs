using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Exposes the Collection screen: each species of the current Pokédex view with how many of it the player owns, where
/// they are, and the forms owned.
/// </summary>
internal sealed class CollectionViewModel : ObservableObject
{
    private readonly ShinySpriteCache? shinySprites;
    private IReadOnlyList<CollectionRowViewModel> allRows = [];
    private IReadOnlyList<CollectionRowViewModel> rows = [];
    private CollectionRowViewModel? selectedRow;
    private SpeciesListOption<CollectionFilter> selectedFilter;
    private string searchText = string.Empty;
    private string summary = string.Empty;
    private ShownSaves? shown;
    private bool showsShinyOnly;
    private bool hasShinyToggle;
    private SpeciesGameIndex? gameIndex;
    private Func<int, string>? getSpeciesName;
    private IReadOnlyList<SpeciesListOption<CollectionFilter>> filters;

    /// <summary>
    /// Initializes a new instance of the <see cref="CollectionViewModel"/> class.
    /// </summary>
    /// <param name="spriteLoader">The loader of the shiny sprites, or <see langword="null"/> to keep the regular ones.</param>
    public CollectionViewModel(PokespriteImageLoader? spriteLoader = null)
    {
        shinySprites = spriteLoader is null ? null : new ShinySpriteCache(spriteLoader);
        filters = CreateFilters(shinyOnly: false);
        selectedFilter = filters[0];
    }

    /// <summary>
    /// Gets the buttons above the list: every species, the owned ones, and the ones the player doesn't own. While only
    /// shiny Pokémon count, the last two say so, because the player may own regular ones of a species they still need.
    /// </summary>
    public IReadOnlyList<SpeciesListOption<CollectionFilter>> Filters
    {
        get => filters;
        private set => SetProperty(ref filters, value);
    }

    /// <summary>
    /// Gets the task that completes when the shiny sprites of the rows have downloaded.
    /// </summary>
    internal Task SpritesChange => shinySprites?.SpritesChange ?? Task.CompletedTask;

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
    /// Gets or sets a value indicating whether the whole screen counts only shiny Pokémon, for a shiny living dex: the
    /// buttons, the header, the rows, and the panel.
    /// </summary>
    public bool ShowsShinyOnly
    {
        get => showsShinyOnly;
        set
        {
            if (SetProperty(ref showsShinyOnly, value))
            {
                UpdateFilterNames();
                UpdateRows();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the Shiny toggle is shown: whether any of the saves is from a game that shows
    /// shiny Pokémon, which Red, Blue, and Yellow don't.
    /// </summary>
    public bool HasShinyToggle
    {
        get => hasShinyToggle;
        private set => SetProperty(ref hasShinyToggle, value);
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
    /// Gets the header's count for the whole view, for example "212 of 386 species owned · 540 Pokémon", or "12 of 384
    /// species shiny · 1 ready to evolve · 2 can't be shiny" while only shiny Pokémon count.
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

        shown = new ShownSaves(viewSpecies, saves, recordedForms);
        HasShinyToggle = saves.Any(save => save.Game?.GetGeneration() != 1);
        if (!HasShinyToggle && showsShinyOnly)
        {
            // The toggle can't be turned off once it's hidden, as after removing the only later game from All my games.
            showsShinyOnly = false;
            OnPropertyChanged(nameof(ShowsShinyOnly));
            UpdateFilterNames();
        }

        UpdateRows();
    }

    /// <summary>
    /// Adds what the species index knows about getting a shiny Pokémon: the species the save's game never gives as shiny,
    /// and the evolutions a spare shiny one can do. The index is built after the save opens, so the list shows without it
    /// first. All my games has none.
    /// </summary>
    /// <param name="index">The index of the save's game, or <see langword="null"/> when there's none.</param>
    /// <param name="getName">Gets a species' name as the list shows it.</param>
    public void UseGameIndex(SpeciesGameIndex? index, Func<int, string> getName)
    {
        ArgumentNullException.ThrowIfNull(getName);

        gameIndex = index;
        getSpeciesName = getName;
        if (ShowsShinyOnly)
        {
            UpdateRows();
        }
    }

    private void UpdateRows()
    {
        if (shown is not { } current)
        {
            return;
        }

        var (viewSpecies, saves, recordedForms) = current;
        var isCombined = saves.Any(save => save.Name is not null);
        var stored = saves
            .SelectMany(save =>
            {
                var places = new StoredPokemonPlaces(save.Progress.BoxNames, save.Game, save.Name);
                return save.Progress.StoredPokemon.Select(pokemon => new SavedPokemon(pokemon, places, save.GetFormName));
            })
            .ToLookup(saved => saved.Pokemon.SpeciesId);
        allRows =
        [
            .. viewSpecies.Select(row => CreateRow(
                row,
                stored[row.SpeciesId].ToArray(),
                recordedForms.GetValueOrDefault(row.SpeciesId),
                isCombined,
                ShowsShinyOnly,
                ShowsShinyOnly ? CreateShinyHint(row, stored, saves, isCombined) : null))
        ];
        Summary = ShowsShinyOnly
            ? CreateShinySummary()
            : string.Format(
                CultureInfo.CurrentCulture,
                UiText.CollectionSummaryFormat,
                allRows.Count(row => row.IsOwned),
                allRows.Count,
                allRows.Sum(row => row.OwnedCount));
        UpdateShinySprites();
        ApplyFilter();
    }

    // A species that was never available as shiny leaves the total, so the player can complete it. The counts after it show
    // only when there's something to say, and leave out the hints of hidden species.
    private string CreateShinySummary()
    {
        var culture = CultureInfo.CurrentCulture;
        var unobtainable = allRows.Count(row => row.Hint?.Kind == ShinyHintKind.Unobtainable);
        // One spare Eevee can become any of its evolutions, but only one of them.
        var ready = allRows
            .Where(row => row.IsReadyToEvolve)
            .GroupBy(row => row.Hint!.PreviousStageId)
            .Sum(group => Math.Min(group.Count(), group.First().Hint!.SpareCount));
        var parts = new List<string>
        {
            string.Format(culture, UiText.CollectionShinySummaryFormat, allRows.Count(row => row.IsOwned), allRows.Count - unobtainable)
        };
        if (ready > 0)
        {
            parts.Add(string.Format(culture, UiText.CollectionShinyReadyFormat, ready));
        }

        if (unobtainable > 0)
        {
            parts.Add(string.Format(culture, UiText.CollectionShinyUnobtainableFormat, unobtainable));
        }

        return string.Join(" · ", parts);
    }

    private ShinyHint? CreateShinyHint(
        SpeciesStateViewModel species,
        ILookup<int, SavedPokemon> stored,
        IReadOnlyList<CollectionSave> saves,
        bool isCombined)
    {
        if (stored[species.SpeciesId].Any(saved => saved.Pokemon.IsShiny))
        {
            return null;
        }

        // In All my games, a shiny one may come from any of the games that have the species and show shiny Pokémon.
        var games = saves
            .Where(save => save.Progress.TotalSpecies >= species.SpeciesId && save.Game?.GetGeneration() != 1)
            .ToArray();
        if (games.Length > 0
            && games.All(save => save.Game is { } game && UnobtainableShinies.Contains(species.SpeciesId, game.GetGeneration())))
        {
            return ShinyHint.CreateUnobtainable(species.DisplayName);
        }

        if (isCombined || gameIndex is not { } index || getSpeciesName is not { } getName)
        {
            return null;
        }

        if (index.GetEvolutionChain(species.SpeciesId)?.FindParent(species.SpeciesId) is { } parent
            && stored[parent.SpeciesId].Count(saved => saved.Pokemon.IsShiny) is > 0 and var shinyCount)
        {
            return ShinyHint.CreateEvolution(parent.SpeciesId, getName(parent.SpeciesId), shinyCount);
        }

        return index.IsShinyLocked(species.SpeciesId) ? ShinyHint.CreateLocked(species.DisplayName) : null;
    }

    private void UpdateShinySprites()
    {
        if (ShowsShinyOnly)
        {
            shinySprites?.Show(allRows);
        }
        else
        {
            shinySprites?.Stop();
        }
    }

    private static IReadOnlyList<SpeciesListOption<CollectionFilter>> CreateFilters(bool shinyOnly) =>
    [
        new(CollectionFilter.All, UiText.AllSpecies),
        new(CollectionFilter.Owned, shinyOnly ? UiText.CollectionHaveShiny : UiText.OwnedOnly),
        new(CollectionFilter.NotOwned, shinyOnly ? UiText.CollectionNeedShiny : UiText.NotOwned)
    ];

    // The chosen button stays chosen under its new name.
    private void UpdateFilterNames()
    {
        var updated = CreateFilters(ShowsShinyOnly);
        selectedFilter = updated.First(filter => filter.Value == selectedFilter.Value);
        Filters = updated;
        OnPropertyChanged(nameof(SelectedFilter));
    }

    /// <summary>
    /// Updates the text that includes the species' names and the rows the search matches, after an option hid or
    /// revealed the names of unseen species.
    /// </summary>
    public void RefreshNames()
    {
        if (ShowsShinyOnly)
        {
            // The hints and the count of evolutions follow the names, too.
            UpdateRows();
            return;
        }

        foreach (var row in allRows)
        {
            row.RefreshName();
        }

        ApplyFilter();
    }

    /// <summary>
    /// Clears the search, turns the Shiny toggle off, and shows every species, as when a new save opens.
    /// </summary>
    public void ResetFilters()
    {
        searchText = string.Empty;
        showsShinyOnly = false;
        filters = CreateFilters(shinyOnly: false);
        selectedFilter = filters[0];
        selectedRow = null;
        gameIndex = null;
        OnPropertyChanged(nameof(Filters));
        OnPropertyChanged(nameof(ShowsShinyOnly));
        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedFilter));
        OnPropertyChanged(nameof(SelectedRow));
        OnPropertyChanged(nameof(HasSelection));
    }

    private static CollectionRowViewModel CreateRow(
        SpeciesStateViewModel species,
        SavedPokemon[] owned,
        SpeciesForms? recorded,
        bool isCombined,
        bool shinyOnly,
        ShinyHint? shinyHint)
    {
        var stored = shinyOnly ? [.. owned.Where(saved => saved.Pokemon.IsShiny)] : owned;
        var described = stored
            .Select(saved => saved.Places.Describe(
                saved.Pokemon,
                GetFormName(saved.Pokemon, recorded is not null, species.Name, saved.GetFormName)))
            .ToArray();
        var placeNames = stored.Select(saved => saved.Places.GetShortName(saved.Pokemon)).Distinct().ToArray();
        var formsOwned = recorded is null ? 0 : recorded.Forms.Count(form => stored.Any(saved => saved.Pokemon.Form == form));
        return new CollectionRowViewModel(
            species,
            described,
            placeNames,
            formsOwned,
            recorded?.Forms.Count ?? 0,
            isCombined,
            shinyOnly ? owned.Length - stored.Length : null,
            stored.Count(saved => saved.Pokemon.IsShiny),
            shinyHint);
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

    // What the screen shows now, kept so that the Shiny toggle can count it again.
    private sealed record ShownSaves(
        IReadOnlyList<SpeciesStateViewModel> ViewSpecies,
        IReadOnlyList<CollectionSave> Saves,
        IReadOnlyDictionary<int, SpeciesForms> RecordedForms);

    private void ApplyFilter()
    {
        var matches = SpeciesSearch.Filter(allRows.Select(row => row.Species), SearchText, SpeciesStateFilter.All)
            .Select(species => species.SpeciesId)
            .ToHashSet();
        var previous = selectedRow?.SpeciesId;
        Rows = [.. allRows.Where(row => matches.Contains(row.SpeciesId) && selectedFilter.Value switch
        {
            CollectionFilter.Owned => row.IsOwned,
            CollectionFilter.NotOwned => !row.IsOwned && row.Hint?.Kind != ShinyHintKind.Unobtainable,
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
