using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Formats the gender ratio of a species as an Info tab row.
/// </summary>
internal static class SpeciesGenderRow
{
    /// <summary>
    /// Creates the gender ratio row.
    /// </summary>
    /// <param name="ratio">The species' gender ratio in the save's game.</param>
    /// <param name="culture">The culture whose percent format applies.</param>
    /// <returns>The row, which says the species is genderless, male only, or female only, or gives both percentages.</returns>
    public static SpeciesDataRow Create(GenderRatio ratio, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(ratio);
        ArgumentNullException.ThrowIfNull(culture);

        var value = ratio.FemaleFraction switch
        {
            null => UiText.Genderless,
            0m => UiText.MaleOnly,
            1m => UiText.FemaleOnly,
            { } female => string.Format(
                culture,
                UiText.GenderRatioFormat,
                FormatPercent(1m - female, culture),
                FormatPercent(female, culture))
        };
        return new SpeciesDataRow(UiText.GenderRatioLabel, value);
    }

    private static string FormatPercent(decimal fraction, CultureInfo culture) =>
        fraction.ToString("#0.#%", culture);
}
