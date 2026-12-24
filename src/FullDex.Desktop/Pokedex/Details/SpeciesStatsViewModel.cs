using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Describes one labeled base stat bar of the Stats tab.
/// </summary>
/// <param name="Label">The localized stat name.</param>
/// <param name="Value">The base stat value.</param>
/// <param name="ValueText">The value formatted for the current culture.</param>
internal sealed record SpeciesStatRow(string Label, int Value, string ValueText)
{
    /// <summary>
    /// Gets the highest value a base stat can have, which fills the bar.
    /// </summary>
    public static double MaximumValue => 255;

    /// <summary>
    /// Gets the key of the brush that colors the bar by value: below 50, below 80, below 110, and 110 or more.
    /// </summary>
    public string BarBrushKey => Value switch
    {
        < 50 => "PokedexStatLowBrush",
        < 80 => "PokedexStatMediumBrush",
        < 110 => "PokedexStatHighBrush",
        _ => "PokedexStatTopBrush"
    };

    /// <summary>
    /// Gets the name and value that assistive technologies announce for the row.
    /// </summary>
    public string AccessibleName => $"{SpokenText.Expand(Label)}: {ValueText}";
}

/// <summary>
/// Describes the base stats shown in the Stats tab of the selected species.
/// </summary>
internal sealed class SpeciesStatsViewModel
{
    private SpeciesStatsViewModel(IReadOnlyList<SpeciesStatRow> stats, string totalText)
    {
        Stats = stats;
        TotalText = totalText;
    }

    /// <summary>
    /// Gets the base stats in the order the games list them: six, or five in Generation I games, which have one Special stat.
    /// </summary>
    public IReadOnlyList<SpeciesStatRow> Stats { get; }

    /// <summary>
    /// Gets the formatted sum of the base stats.
    /// </summary>
    public string TotalText { get; }

    /// <summary>
    /// Gets the total that assistive technologies announce.
    /// </summary>
    public string TotalAccessibleName => $"{UiText.BaseStatTotal}: {TotalText}";

    /// <summary>
    /// Creates the Stats tab content for a species' base stats.
    /// </summary>
    /// <param name="stats">The species' base stats in the save's game.</param>
    /// <param name="culture">The culture whose number format applies.</param>
    /// <returns>The Stats tab content.</returns>
    public static SpeciesStatsViewModel FromBaseStats(SpeciesBaseStats stats, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(stats);
        ArgumentNullException.ThrowIfNull(culture);

        SpeciesStatRow Row(string label, int value) => new(label, value, value.ToString(culture));

        SpeciesStatRow[] special = stats.HasSingleSpecial
            ? [Row(UiText.SpecialStat, stats.SpecialAttack)]
            : [Row(UiText.SpecialAttackStat, stats.SpecialAttack), Row(UiText.SpecialDefenseStat, stats.SpecialDefense)];

        return new(
            [
                Row(UiText.HitPointsStat, stats.HitPoints),
                Row(UiText.AttackStat, stats.Attack),
                Row(UiText.DefenseStat, stats.Defense),
                .. special,
                Row(UiText.SpeedStat, stats.Speed)
            ],
            stats.Total.ToString(culture));
    }
}
