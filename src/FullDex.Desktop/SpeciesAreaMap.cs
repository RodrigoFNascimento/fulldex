using FullDex.Application;

namespace FullDex.Desktop;

/// <summary>
/// Describes the region map shown in the Area tab, with the areas where the selected species is found.
/// </summary>
/// <param name="Map">The schematic map of the save's region.</param>
/// <param name="HighlightedLocationIds">The location numbers where the species is found.</param>
internal sealed record SpeciesAreaMap(RegionMap Map, IReadOnlySet<int> HighlightedLocationIds)
{
    /// <summary>
    /// Gets a value indicating whether a line or stop of the map is one where the species is found.
    /// </summary>
    /// <param name="locationIds">The location numbers of the line or stop.</param>
    /// <returns><see langword="true"/> when the species is found at one of the locations.</returns>
    public bool IsHighlighted(IReadOnlyList<int> locationIds) => locationIds.Any(HighlightedLocationIds.Contains);
}
