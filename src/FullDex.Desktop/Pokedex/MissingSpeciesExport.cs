using System.Globalization;
using System.Text;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Writes the species that aren't caught yet as CSV or plain text, as the list shows them.
/// </summary>
/// <remarks>
/// Each species keeps the number of the current Pokédex view and the name the list shows, so an unseen species stays
/// <c>?????</c> unless "Show unseen Pokémon" is on, and an export never reveals more than the list.
/// </remarks>
internal static class MissingSpeciesExport
{
    /// <summary>
    /// Gets a value indicating whether a file name asks for plain text rather than CSV.
    /// </summary>
    /// <param name="fileName">The chosen file name.</param>
    /// <returns><see langword="true"/> for a <c>.txt</c> file.</returns>
    public static bool IsPlainText(string fileName) =>
        string.Equals(Path.GetExtension(fileName), ".txt", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Writes the species as CSV, with a header row and one row per species: number, name, and state.
    /// </summary>
    /// <param name="species">The species that aren't caught, in list order.</param>
    /// <returns>The CSV text.</returns>
    public static string ToCsv(IEnumerable<SpeciesStateViewModel> species)
    {
        ArgumentNullException.ThrowIfNull(species);

        var builder = new StringBuilder();
        AppendCsvRow(builder, UiText.ExportNumberColumn, UiText.ExportNameColumn, UiText.ExportStateColumn);
        foreach (var row in species)
        {
            AppendCsvRow(builder, row.NumberText, row.DisplayName, row.State);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Writes the species as plain text, one line per species, for example "001 Bulbasaur (Seen)".
    /// </summary>
    /// <param name="species">The species that aren't caught, in list order.</param>
    /// <returns>The text.</returns>
    public static string ToPlainText(IEnumerable<SpeciesStateViewModel> species)
    {
        ArgumentNullException.ThrowIfNull(species);

        var builder = new StringBuilder();
        foreach (var row in species)
        {
            builder.AppendFormat(CultureInfo.CurrentCulture, UiText.ExportLineFormat, row.NumberText, row.DisplayName, row.State);
            builder.Append('\n');
        }

        return builder.ToString();
    }

    private static void AppendCsvRow(StringBuilder builder, params string[] fields)
    {
        builder.AppendJoin(',', fields.Select(EscapeCsv));
        builder.Append("\r\n");
    }

    private static string EscapeCsv(string field) =>
        field.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? $"\"{field.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : field;
}
