namespace FullDex.Desktop;

/// <summary>
/// Pairs a species state filter with its localized label for the search bar.
/// </summary>
/// <param name="Filter">The filter applied when the option is selected.</param>
/// <param name="Label">The localized label shown for the option.</param>
internal sealed record SpeciesStateFilterOption(SpeciesStateFilter Filter, string Label)
{
    /// <summary>
    /// Gets the marker that the filter's species have in the list, or <see langword="null"/> for every species. Showing
    /// it beside the label explains the markers where the player sees them.
    /// </summary>
    public SpeciesMarker? Marker { get; } = Filter switch
    {
        SpeciesStateFilter.Caught => new SpeciesMarker(SpeciesProgressState.Caught),
        SpeciesStateFilter.Seen => new SpeciesMarker(SpeciesProgressState.Seen),
        SpeciesStateFilter.NotSeen => new SpeciesMarker(SpeciesProgressState.NotSeen),
        _ => null
    };

    /// <summary>
    /// Returns the label, which assistive technologies announce for the option.
    /// </summary>
    /// <returns>The localized label.</returns>
    public override string ToString() => Label;
}
