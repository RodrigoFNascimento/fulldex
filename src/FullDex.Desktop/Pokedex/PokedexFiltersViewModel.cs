using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Remembers a search and the chosen filters of the Pokédex screen's list.
/// </summary>
/// <param name="SearchText">The species name or number to search for.</param>
/// <param name="State">The state filter.</param>
/// <param name="Type">The type, or <see langword="null"/> for every type.</param>
/// <param name="Generation">The generation, or <see langword="null"/> for every generation.</param>
/// <param name="MoveId">The move, or <see langword="null"/> for every move.</param>
/// <param name="AbilityId">The ability, or <see langword="null"/> for every ability.</param>
internal sealed record PokedexFilterValues(
    string SearchText,
    SpeciesStateFilterOption State,
    PokemonType? Type,
    int? Generation,
    int? MoveId,
    int? AbilityId);

/// <summary>
/// Exposes the search, filters, and sort order of the Pokédex screen's list, and the chips of the filters that the
/// player added.
/// </summary>
internal sealed class PokedexFiltersViewModel : ObservableObject
{
    private readonly Action changed;
    private string searchText = string.Empty;
    private SpeciesStateFilterOption selectedStateFilter;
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
    private readonly HashSet<SpeciesFilterChip> addedFilters = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="PokedexFiltersViewModel"/> class.
    /// </summary>
    /// <param name="changed">Lists the species again after the player changes the search, a filter, or the sort order.</param>
    public PokedexFiltersViewModel(Action changed)
    {
        this.changed = changed ?? throw new ArgumentNullException(nameof(changed));
        StateFilters =
        [
            new(SpeciesStateFilter.All, UiText.AllSpecies),
            new(SpeciesStateFilter.Caught, UiText.Caught),
            new(SpeciesStateFilter.Seen, UiText.Seen),
            new(SpeciesStateFilter.NotSeen, UiText.NotSeen)
        ];
        selectedStateFilter = StateFilters[0];
        selectedTypeFilter = typeFilters[0];
        selectedGenerationFilter = generationFilters[0];
        selectedMoveFilter = moveFilters[0];
        selectedAbilityFilter = abilityFilters[0];
        selectedSortOrder = sortOrders[0];
    }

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
                changed();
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
                changed();
            }
        }
    }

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
                changed();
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
                changed();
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
                changed();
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
                changed();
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
                changed();
            }
        }
    }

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

    /// <summary>
    /// Clears the search and every filter, so the list shows each species of the current view. The chips and the sort
    /// order stay.
    /// </summary>
    public void Clear()
    {
        SearchText = string.Empty;
        SelectedStateFilter = StateFilters[0];
        SelectedTypeFilter = TypeFilters[0];
        SelectedGenerationFilter = GenerationFilters[0];
        SelectedMoveFilter = MoveFilters[0];
        SelectedAbilityFilter = AbilityFilters[0];
    }

    /// <summary>
    /// Gets the search and the chosen filters, to restore them with <see cref="Restore"/> after <see cref="Clear"/>.
    /// </summary>
    /// <returns>The search and the chosen filters.</returns>
    public PokedexFilterValues Capture() => new(
        SearchText,
        selectedStateFilter,
        selectedTypeFilter?.Value,
        selectedGenerationFilter?.Value,
        selectedMoveFilter?.Value,
        selectedAbilityFilter?.Value);

    /// <summary>
    /// Returns to an earlier search and filters. A filter value that the save no longer offers is left out.
    /// </summary>
    /// <param name="values">The search and filters to return to.</param>
    public void Restore(PokedexFilterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        SearchText = values.SearchText;
        SelectedStateFilter = values.State;
        SelectedTypeFilter = Find(TypeFilters, values.Type);
        SelectedGenerationFilter = Find(GenerationFilters, values.Generation);
        SelectedMoveFilter = Find(MoveFilters, values.MoveId);
        SelectedAbilityFilter = Find(AbilityFilters, values.AbilityId);

        static SpeciesListOption<T> Find<T>(IReadOnlyList<SpeciesListOption<T>> options, T value) =>
            options.FirstOrDefault(option => Equals(option.Value, value)) ?? options[0];
    }

    /// <summary>
    /// Offers the filters and sort orders that a new save has, removes the chips, and returns the filters and the sort
    /// order to their defaults. The search and the state filter stay.
    /// </summary>
    /// <remarks>It doesn't list the species again, because the new save's species may not be shown yet.</remarks>
    /// <param name="typeFamily">The game whose types the type filter offers, or <see langword="null"/> to offer no type filter.</param>
    /// <param name="totalSpecies">The number of species the save tracks, which decides the generations offered.</param>
    public void Reset(GameFamily? typeFamily, int totalSpecies)
    {
        TypeFilters = typeFamily is { } family
            ? [new(null, UiText.AllTypes), .. TypeChart.ForGame(family).Types.Select(type => new SpeciesListOption<PokemonType?>(type, UiText.Get($"Type{type}")))]
            : [new(null, UiText.AllTypes)];
        var latestGeneration = SpeciesGenerations.GetGeneration(Math.Clamp(totalSpecies, 1, 809));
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
        addedFilters.Clear();
        NotifyFilterChips();
        OnPropertyChanged(nameof(SelectedTypeFilter));
        OnPropertyChanged(nameof(SelectedGenerationFilter));
        OnPropertyChanged(nameof(SelectedMoveFilter));
        OnPropertyChanged(nameof(SelectedAbilityFilter));
        OnPropertyChanged(nameof(SelectedSortOrder));
    }

    /// <summary>
    /// Offers the moves and abilities of a species index. A rebuilt index, for example after choosing the save's game,
    /// keeps the chosen move and ability when it still has them.
    /// </summary>
    /// <remarks>It doesn't list the species again, because the index changes the other lists too.</remarks>
    /// <param name="index">The species index of the save's game, or <see langword="null"/> to offer no move or ability filter.</param>
    public void UpdateMovesAndAbilities(SpeciesGameIndex? index)
    {
        var comparer = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
        MoveFilters = CreateNameFilters(UiText.AllMoves, index?.Moves ?? [], comparer);
        AbilityFilters = CreateNameFilters(UiText.AllAbilities, index?.Abilities ?? [], comparer);
        selectedMoveFilter = MoveFilters.FirstOrDefault(option => option.Value == selectedMoveFilter?.Value) ?? MoveFilters[0];
        selectedAbilityFilter = AbilityFilters.FirstOrDefault(option => option.Value == selectedAbilityFilter?.Value) ?? AbilityFilters[0];
        OnPropertyChanged(nameof(SelectedMoveFilter));
        OnPropertyChanged(nameof(SelectedAbilityFilter));
    }

    /// <summary>
    /// Creates the criteria and order that the list applies to the species of the current view.
    /// </summary>
    /// <param name="index">The species index that finds the species with the chosen move and ability, or <see langword="null"/> until it's built.</param>
    /// <param name="showAllSpeciesData">The "Show all species data" option.</param>
    /// <returns>The criteria and order.</returns>
    public SpeciesListFilter CreateFilter(SpeciesGameIndex? index, bool showAllSpeciesData) => new(
        SearchText,
        selectedStateFilter.Filter,
        selectedTypeFilter?.Value,
        selectedGenerationFilter?.Value,
        Order: selectedSortOrder?.Value ?? SpeciesSortOrder.Number,
        ShowAllSpeciesData: showAllSpeciesData,
        MoveSpecies: selectedMoveFilter?.Value is { } moveId ? index?.GetSpeciesWithMove(moveId) : null,
        AbilitySpecies: selectedAbilityFilter?.Value is { } abilityId ? index?.GetSpeciesWithAbility(abilityId) : null);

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

    private static IReadOnlyList<SpeciesListOption<int?>> CreateNameFilters(string allLabel, IReadOnlyList<GameObjectName> names, StringComparer comparer) =>
        [new(null, allLabel), .. names.OrderBy(name => name.Name, comparer).Select(name => new SpeciesListOption<int?>(name.Id, name.Name))];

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
}
