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
/// <param name="Chance">How likely the encounter is and when, for example "Night 85%", or an empty string when it isn't known.</param>
internal sealed record SpeciesLocationRow(string AreaName, string Method, string Levels, string Versions, string Chance = "")
{
    /// <summary>
    /// Gets a value indicating whether only some games of the save's pair have the encounter.
    /// </summary>
    public bool HasVersions => Versions.Length > 0;

    /// <summary>
    /// Gets a value indicating whether the encounter chance is known.
    /// </summary>
    public bool HasChance => Chance.Length > 0;

    /// <summary>
    /// Gets the values that assistive technologies announce for the row.
    /// </summary>
    public string AccessibleName => string.Join(", ", new[] { AreaName, Method, Chance, SpokenText.Expand(Levels), Versions }.Where(value => value.Length > 0));
}

/// <summary>
/// Describes where the selected species is found in the save's game, shown in the Area tab.
/// </summary>
internal sealed class SpeciesLocationsViewModel
{
    private const string ChanceSeparator = " · ";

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
    /// <param name="chances">The encounter chances of each area and method, or <see langword="null"/> when they aren't known.</param>
    /// <param name="moment">The game's moment by the computer's clock, which marks the chances that apply now, or <see langword="null"/> to mark none.</param>
    /// <returns>The Area tab content.</returns>
    public static SpeciesLocationsViewModel FromLocations(
        IReadOnlyList<SpeciesLocation> locations,
        CultureInfo culture,
        RegionMap? regionMap = null,
        IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>? chances = null,
        EncounterMoment? moment = null)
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
                string.Join(", ", location.VersionNames),
                chances is not null && chances.TryGetValue((location.LocationId, location.Method), out var areaChances)
                    ? FormatChances(areaChances, culture, moment)
                    : string.Empty))
            .ToArray(),
            regionMap is null
                ? null
                : new SpeciesAreaMap(regionMap, locations.Select(location => location.LocationId).ToHashSet()));
    }

    /// <summary>
    /// Formats the chances of one area and method, for example "Morning, Day 10% · Night 30%".
    /// </summary>
    /// <param name="chances">The chances, in display order.</param>
    /// <param name="culture">The culture whose number format applies.</param>
    /// <param name="moment">
    /// The game's moment by the computer's clock, or <see langword="null"/> to mark none. A chance that depends on the time
    /// of day or the season and applies at the moment is marked, for example "Night 30% (now)".
    /// </param>
    /// <returns>The formatted chances.</returns>
    internal static string FormatChances(IReadOnlyList<EncounterChance> chances, CultureInfo culture, EncounterMoment? moment = null) =>
        string.Join(ChanceSeparator, chances.Select(chance =>
        {
            var percent = chance.MinPercent == chance.MaxPercent
                ? string.Format(culture, UiText.PercentFormat, chance.MinPercent)
                : string.Format(culture, UiText.PercentRangeFormat, chance.MinPercent, chance.MaxPercent);
            var text = chance.Conditions.Count == 0
                ? percent
                : string.Format(
                    culture,
                    UiText.ConditionChanceFormat,
                    string.Join(", ", chance.Conditions.Select(condition => UiText.Get($"EncounterCondition{condition}"))),
                    percent);
            return moment is not null && EncounterClock.DependsOnClock(chance, moment) && EncounterClock.AppliesAt(chance, moment)
                ? string.Format(culture, UiText.ChanceNowFormat, text)
                : text;
        }));
}
