using System.Globalization;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Selects the species rows that match a search query and a state filter.
/// </summary>
internal static class SpeciesSearch
{
    private const CompareOptions NameCompareOptions = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    /// <summary>
    /// Returns the rows that match the query and the state filter, in their original order.
    /// </summary>
    /// <remarks>
    /// A query of digits, optionally prefixed with <c>#</c>, matches the species with that exact number in the Pokédex being shown.
    /// Any other query matches names that contain it, ignoring case and accents. Names that are hidden
    /// because the species has not been seen never match, so a search can't reveal them.
    /// </remarks>
    /// <param name="rows">The rows to search.</param>
    /// <param name="query">The text typed by the user, or <see langword="null"/> for no query.</param>
    /// <param name="filter">The progress state the rows must have.</param>
    /// <returns>The matching rows.</returns>
    public static IReadOnlyList<SpeciesStateViewModel> Filter(
        IEnumerable<SpeciesStateViewModel> rows,
        string? query,
        SpeciesStateFilter filter)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var trimmedQuery = query?.Trim() ?? string.Empty;
        var speciesNumber = ParseSpeciesNumber(trimmedQuery);
        return rows
            .Where(row => MatchesState(row.ProgressState, filter)
                && MatchesQuery(row, trimmedQuery, speciesNumber))
            .ToList();
    }

    /// <summary>
    /// Returns the rows that match every criterion of a list filter, in the requested order.
    /// </summary>
    /// <remarks>
    /// The type, move, and ability filters match only rows whose data the detail panel shows, so they can't reveal the
    /// data of a species the player hasn't caught. Sorting by type puts those rows last, in their original order.
    /// </remarks>
    /// <param name="rows">The rows to search.</param>
    /// <param name="filter">The criteria and order.</param>
    /// <returns>The matching rows.</returns>
    public static IReadOnlyList<SpeciesStateViewModel> Filter(IEnumerable<SpeciesStateViewModel> rows, SpeciesListFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var matches = Filter(rows, filter.Query, filter.State)
            .Where(row => (filter.Type is not { } type || (ShowsData(row, filter.ShowAllSpeciesData) && row.Types?.All.Contains(type) == true))
                && (filter.Generation is not { } generation || SpeciesGenerations.GetGeneration(row.SpeciesId) == generation)
                && (filter.Species is not { } allowed || allowed.Contains(row.SpeciesId))
                && MatchesShownData(row, filter.MoveSpecies, filter.ShowAllSpeciesData)
                && MatchesShownData(row, filter.AbilitySpecies, filter.ShowAllSpeciesData)
                && (filter.Owned is not { } owned || row.IsOwned == owned));
        return (filter.Order switch
        {
            SpeciesSortOrder.Type => matches
                .OrderBy(row => ShowsData(row, filter.ShowAllSpeciesData) && row.Types is { } types ? (int)types.Primary : int.MaxValue)
                .ThenBy(row => ShowsData(row, filter.ShowAllSpeciesData) && row.Types?.Secondary is { } secondary ? (int)secondary : -1),
            SpeciesSortOrder.Generation => matches.OrderBy(row => SpeciesGenerations.GetGeneration(row.SpeciesId)),
            _ => matches
        }).ToList();
    }

    /// <summary>
    /// Returns a value indicating whether the detail panel shows a species' Pokédex entry and reference data.
    /// </summary>
    /// <param name="row">The species row.</param>
    /// <param name="showAllSpeciesData">The "Show all species data" option.</param>
    /// <returns><see langword="true"/> for a caught species, or for a species whose name is shown while the option is on.</returns>
    public static bool ShowsData(SpeciesStateViewModel row, bool showAllSpeciesData)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.IsCaught || (showAllSpeciesData && row.ShowsIdentity);
    }

    private static bool MatchesShownData(SpeciesStateViewModel row, IReadOnlySet<int>? species, bool showAllSpeciesData) =>
        species is null || (ShowsData(row, showAllSpeciesData) && species.Contains(row.SpeciesId));

    private static bool MatchesState(SpeciesProgressState state, SpeciesStateFilter filter) => filter switch
    {
        SpeciesStateFilter.Caught => state == SpeciesProgressState.Caught,
        SpeciesStateFilter.Seen => state == SpeciesProgressState.Seen,
        SpeciesStateFilter.NotSeen => state == SpeciesProgressState.NotSeen,
        _ => true
    };

    private static bool MatchesQuery(SpeciesStateViewModel row, string query, int? speciesNumber)
    {
        if (query.Length == 0)
        {
            return true;
        }

        if (speciesNumber is not null)
        {
            return row.DisplayNumber == speciesNumber;
        }

        return row.ShowsIdentity
            && CultureInfo.CurrentCulture.CompareInfo.IndexOf(row.Name, query, NameCompareOptions) >= 0;
    }

    private static int? ParseSpeciesNumber(string query)
    {
        var digits = query.StartsWith('#') ? query[1..] : query;
        return digits.Length > 0
            && digits.All(char.IsAsciiDigit)
            && int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? number
                : null;
    }
}

/// <summary>
/// Describes the criteria and order of the species list.
/// </summary>
/// <param name="Query">The text typed in the search box, or <see langword="null"/>.</param>
/// <param name="State">The progress state the rows must have.</param>
/// <param name="Type">The type the rows must have, or <see langword="null"/> for any type.</param>
/// <param name="Generation">The generation that introduced the rows' species, or <see langword="null"/> for any.</param>
/// <param name="Species">The only species to list, such as the ones a completion goal needs, or <see langword="null"/> for every species.</param>
/// <param name="Order">The order of the rows.</param>
/// <param name="ShowAllSpeciesData">The "Show all species data" option, which decides whose types, moves, and abilities the filters can match.</param>
/// <param name="MoveSpecies">The species that learn the chosen move, or <see langword="null"/> for any move.</param>
/// <param name="AbilitySpecies">The species that can have the chosen ability, or <see langword="null"/> for any ability.</param>
/// <param name="Owned">Whether the player must own the listed species now, or <see langword="null"/> for either.</param>
internal sealed record SpeciesListFilter(
    string? Query = null,
    SpeciesStateFilter State = SpeciesStateFilter.All,
    PokemonType? Type = null,
    int? Generation = null,
    IReadOnlySet<int>? Species = null,
    SpeciesSortOrder Order = SpeciesSortOrder.Number,
    bool ShowAllSpeciesData = false,
    IReadOnlySet<int>? MoveSpecies = null,
    IReadOnlySet<int>? AbilitySpecies = null,
    bool? Owned = null);
