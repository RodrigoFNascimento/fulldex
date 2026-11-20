using System.Globalization;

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
