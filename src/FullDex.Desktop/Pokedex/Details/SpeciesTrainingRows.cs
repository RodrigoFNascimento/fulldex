using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Formats the catching and training values of a species as Info tab rows.
/// </summary>
internal static class SpeciesTrainingRows
{
    /// <summary>
    /// Creates the rows for a species' catching and training values, leaving out values the save's games disagree on.
    /// </summary>
    /// <param name="data">The species' values in the save's game.</param>
    /// <param name="culture">The culture whose number format applies.</param>
    /// <returns>The catch rate, EV yield, base experience yield, leveling rate, and base friendship rows, in that order.</returns>
    public static IReadOnlyList<SpeciesDataRow> Create(SpeciesTrainingData data, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(culture);

        var rows = new List<SpeciesDataRow>();
        void Add(string label, string? value)
        {
            if (value is not null)
            {
                rows.Add(new(label, value));
            }
        }

        Add(UiText.CatchRateLabel, data.CatchRate?.ToString(culture));
        Add(UiText.EffortValueYieldLabel, data.EffortValueYield is { } yield ? FormatYield(yield, culture) : null);
        Add(UiText.BaseExperienceLabel, data.BaseExperience?.ToString(culture));
        Add(UiText.LevelingRateLabel, data.LevelingRate is { } rate ? UiText.Get($"LevelingRate{rate}") : null);
        Add(UiText.BaseFriendshipLabel, data.BaseFriendship?.ToString(culture));
        return rows;
    }

    private static string FormatYield(EffortValueYield yield, CultureInfo culture)
    {
        (int Value, string Stat)[] stats =
        [
            (yield.HitPoints, UiText.HitPointsStat),
            (yield.Attack, UiText.AttackStat),
            (yield.Defense, UiText.DefenseStat),
            (yield.SpecialAttack, UiText.SpecialAttackStat),
            (yield.SpecialDefense, UiText.SpecialDefenseStat),
            (yield.Speed, UiText.SpeedStat)
        ];
        var given = stats.Where(stat => stat.Value > 0).Select(stat => $"{stat.Value.ToString(culture)} {stat.Stat}").ToArray();
        return given.Length > 0 ? string.Join(", ", given) : 0.ToString(culture);
    }
}
