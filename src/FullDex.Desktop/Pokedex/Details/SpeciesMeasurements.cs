using System.Globalization;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Formats species heights and weights in the measurement system of a culture's region.
/// </summary>
internal static class SpeciesMeasurements
{
    private const decimal MetersPerInch = 0.0254m;
    private const decimal PoundsPerKilogram = 2.20462262m;

    /// <summary>
    /// Formats a height, in feet and inches for regions that don't use the metric system and in meters otherwise.
    /// </summary>
    /// <param name="meters">The height in meters.</param>
    /// <param name="culture">The culture whose region and number format apply.</param>
    /// <returns>The formatted height, for example <c>3'07"</c> or <c>1.1 m</c>.</returns>
    public static string FormatHeight(decimal meters, CultureInfo culture)
    {
        if (UsesMetric(culture))
        {
            return string.Format(culture, "{0:0.0} m", meters);
        }

        var (feet, inches) = GetFeetAndInches(meters);
        return string.Format(CultureInfo.InvariantCulture, "{0}'{1:00}\"", feet, inches);
    }

    /// <summary>
    /// Formats a weight, in pounds for regions that don't use the metric system and in kilograms otherwise.
    /// </summary>
    /// <param name="kilograms">The weight in kilograms.</param>
    /// <param name="culture">The culture whose region and number format apply.</param>
    /// <returns>The formatted weight, for example <c>82.7 lbs.</c> or <c>37.5 kg</c>.</returns>
    public static string FormatWeight(decimal kilograms, CultureInfo culture) =>
        UsesMetric(culture)
            ? string.Format(culture, "{0:0.0} kg", kilograms)
            : string.Format(culture, "{0:0.0} lbs.", GetPounds(kilograms));

    /// <summary>
    /// Formats a height with its units written out, because screen readers spell abbreviations such as "m".
    /// </summary>
    /// <param name="meters">The height in meters.</param>
    /// <param name="culture">The culture whose region and number format apply.</param>
    /// <returns>The localized height, for example <c>3 feet 7 inches</c> or <c>1.1 meters</c>.</returns>
    public static string SpeakHeight(decimal meters, CultureInfo culture)
    {
        if (UsesMetric(culture))
        {
            return string.Format(culture, UiText.SpokenMetersFormat, meters);
        }

        var (feet, inches) = GetFeetAndInches(meters);
        var parts = new List<string>();
        if (feet > 0)
        {
            parts.Add(feet == 1 ? UiText.SpokenOneFoot : string.Format(culture, UiText.SpokenFeetFormat, feet));
        }

        if (inches > 0 || feet == 0)
        {
            parts.Add(inches == 1 ? UiText.SpokenOneInch : string.Format(culture, UiText.SpokenInchesFormat, inches));
        }

        return string.Join(' ', parts);
    }

    /// <summary>
    /// Formats a weight with its unit written out, because screen readers spell abbreviations such as "kg".
    /// </summary>
    /// <param name="kilograms">The weight in kilograms.</param>
    /// <param name="culture">The culture whose region and number format apply.</param>
    /// <returns>The localized weight, for example <c>82.7 pounds</c> or <c>37.5 kilograms</c>.</returns>
    public static string SpeakWeight(decimal kilograms, CultureInfo culture) =>
        UsesMetric(culture)
            ? string.Format(culture, UiText.SpokenKilogramsFormat, kilograms)
            : string.Format(culture, UiText.SpokenPoundsFormat, GetPounds(kilograms));

    /// <summary>
    /// Gets the placeholder shown instead of an unknown height.
    /// </summary>
    /// <param name="culture">The culture whose region applies.</param>
    /// <returns>The placeholder.</returns>
    public static string UnknownHeight(CultureInfo culture) => UsesMetric(culture) ? "??.? m" : "???'??\"";

    /// <summary>
    /// Gets the placeholder shown instead of an unknown weight.
    /// </summary>
    /// <param name="culture">The culture whose region applies.</param>
    /// <returns>The placeholder.</returns>
    public static string UnknownWeight(CultureInfo culture) => UsesMetric(culture) ? "???.? kg" : "????.? lbs.";

    private static (int Feet, int Inches) GetFeetAndInches(decimal meters)
    {
        var totalInches = (int)Math.Round(meters / MetersPerInch, MidpointRounding.AwayFromZero);
        return (totalInches / 12, totalInches % 12);
    }

    private static decimal GetPounds(decimal kilograms) =>
        Math.Round(kilograms * PoundsPerKilogram, 1, MidpointRounding.AwayFromZero);

    private static bool UsesMetric(CultureInfo culture)
    {
        if (culture.IsNeutralCulture || string.IsNullOrEmpty(culture.Name))
        {
            return true;
        }

        try
        {
            return new RegionInfo(culture.Name).IsMetric;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }
}
