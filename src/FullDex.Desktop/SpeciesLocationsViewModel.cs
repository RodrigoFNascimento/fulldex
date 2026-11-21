using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Describes one area row of the Area tab.
/// </summary>
/// <param name="AreaName">The localized area name.</param>
/// <param name="Method">The localized encounter method.</param>
/// <param name="Levels">The level or level range, for example "Lv. 3–5".</param>
/// <param name="Versions">The games that have the encounter, or an empty string when every game of the save's pair has it.</param>
internal sealed record SpeciesLocationRow(string AreaName, string Method, string Levels, string Versions)
{
    /// <summary>
    /// Gets a value indicating whether only some games of the save's pair have the encounter.
    /// </summary>
    public bool HasVersions => Versions.Length > 0;

    /// <summary>
    /// Gets the values that assistive technologies announce for the row.
    /// </summary>
    public string AccessibleName => string.Join(", ", new[] { AreaName, Method, Levels, Versions }.Where(value => value.Length > 0));
}

/// <summary>
/// Describes where the selected species is found in the save's game, shown in the Area tab.
/// </summary>
internal sealed class SpeciesLocationsViewModel
{
    private SpeciesLocationsViewModel(IReadOnlyList<SpeciesLocationRow> rows, SpeciesAreaMap? map)
    {
        Rows = rows;
        Map = map;
    }

    /// <summary>
    /// Gets the region map with the species' areas highlighted, or <see langword="null"/> when the region has no map.
    /// </summary>
    public SpeciesAreaMap? Map { get; }

    /// <summary>
    /// Gets a value indicating whether the region map is shown.
    /// </summary>
    public bool HasMap => Map is not null;

    /// <summary>
    /// Gets the areas in the order the game's encounter tables list them.
    /// </summary>
    public IReadOnlyList<SpeciesLocationRow> Rows { get; }

    /// <summary>
    /// Gets a value indicating whether the species can't be found in the save's game.
    /// </summary>
    public bool IsNotFound => Rows.Count == 0;

    /// <summary>
    /// Creates the Area tab content.
    /// </summary>
    /// <param name="locations">The species' locations in the save's game.</param>
    /// <param name="culture">The culture whose number format applies.</param>
    /// <param name="regionMap">The schematic map of the save's region, or <see langword="null"/> when it has none.</param>
    /// <returns>The Area tab content.</returns>
    public static SpeciesLocationsViewModel FromLocations(
        IReadOnlyList<SpeciesLocation> locations,
        CultureInfo culture,
        RegionMap? regionMap = null)
    {
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentNullException.ThrowIfNull(culture);

        return new(locations
            .Select(location => new SpeciesLocationRow(
                location.AreaName,
                UiText.Get($"Encounter{location.Method}"),
                location.LevelMin == location.LevelMax
                    ? string.Format(culture, UiText.LevelFormat, location.LevelMin)
                    : string.Format(culture, UiText.LevelRangeFormat, location.LevelMin, location.LevelMax),
                string.Join(", ", location.VersionNames)))
            .ToArray(),
            regionMap is null
                ? null
                : new SpeciesAreaMap(regionMap, locations.Select(location => location.LocationId).ToHashSet()));
    }
}
