using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Describes one labeled value of the species reference data, such as the abilities.
/// </summary>
/// <param name="Label">The localized label.</param>
/// <param name="Value">The formatted value.</param>
internal sealed record SpeciesDataRow(string Label, string Value)
{
    /// <summary>
    /// Gets the label and value that assistive technologies announce for the row.
    /// </summary>
    public string AccessibleName => $"{SpokenText.Expand(Label)}: {SpokenText.Expand(Value)}";
}
