namespace FullDex.Desktop;

/// <summary>
/// Pairs a species state filter with its localized label for the search bar.
/// </summary>
/// <param name="Filter">The filter applied when the option is selected.</param>
/// <param name="Label">The localized label shown for the option.</param>
internal sealed record SpeciesStateFilterOption(SpeciesStateFilter Filter, string Label)
{
    /// <summary>
    /// Returns the label, which assistive technologies announce for the option.
    /// </summary>
    /// <returns>The localized label.</returns>
    public override string ToString() => Label;
}
