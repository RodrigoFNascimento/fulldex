using System.Globalization;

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

        var totalInches = (int)Math.Round(meters / MetersPerInch, MidpointRounding.AwayFromZero);
        return string.Format(CultureInfo.InvariantCulture, "{0}'{1:00}\"", totalInches / 12, totalInches % 12);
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
            : string.Format(culture, "{0:0.0} lbs.", Math.Round(kilograms * PoundsPerKilogram, 1, MidpointRounding.AwayFromZero));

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
