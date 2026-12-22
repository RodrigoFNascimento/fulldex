using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Formats the breeding data of a species as Info tab rows.
/// </summary>
internal static class SpeciesBreedingRows
{
    /// <summary>
    /// Creates the rows for a species' breeding data, leaving out values the save's games disagree on.
    /// </summary>
    /// <param name="data">The species' breeding data in the save's game.</param>
    /// <param name="culture">The culture whose number format applies.</param>
    /// <returns>The egg groups and hatch time rows, in that order.</returns>
    public static IReadOnlyList<SpeciesDataRow> Create(SpeciesBreedingData data, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(culture);

        var rows = new List<SpeciesDataRow>();
        if (data.EggGroups is { } eggGroups)
        {
            var label = eggGroups.Second is null ? UiText.EggGroupLabel : UiText.EggGroupsLabel;
            rows.Add(new(label, string.Join(" / ", eggGroups.All.Select(group => UiText.Get($"EggGroup{group}")))));
        }

        if (data.HatchSteps is { } steps)
        {
            rows.Add(new(UiText.HatchTimeLabel, string.Format(culture, UiText.HatchStepsFormat, steps.ToString("N0", culture))));
        }

        return rows;
    }
}
