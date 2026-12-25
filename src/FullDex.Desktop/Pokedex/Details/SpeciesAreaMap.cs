using FullDex.Application;

namespace FullDex.Desktop;

/// <summary>
/// Identifies how strongly a region map marks a line or stop.
/// </summary>
internal enum RegionMapMark
{
    /// <summary>
    /// The place isn't marked and is drawn gray.
    /// </summary>
    None,

    /// <summary>
    /// The place is marked faintly, for example for one missing species.
    /// </summary>
    Few,

    /// <summary>
    /// The place is marked in the accent color.
    /// </summary>
    Some,

    /// <summary>
    /// The place is marked brightly, for example for five or more missing species.
    /// </summary>
    Many
}

/// <summary>
/// Describes a region map and how each of its places is marked.
/// </summary>
/// <param name="Map">The schematic map of the save's region.</param>
internal abstract record RegionMapOverlay(RegionMap Map)
{
    /// <summary>
    /// Gets how a line or stop of the map is marked.
    /// </summary>
    /// <param name="locationIds">The location numbers of the line or stop.</param>
    /// <returns>The mark.</returns>
    public abstract RegionMapMark GetMark(IReadOnlyList<int> locationIds);

    /// <summary>
    /// Gets a value indicating whether a line or stop of the map is the selected place.
    /// </summary>
    /// <param name="locationIds">The location numbers of the line or stop.</param>
    /// <returns><see langword="true"/> when the line or stop is part of the selected place.</returns>
    public virtual bool IsSelected(IReadOnlyList<int> locationIds) => false;
}

/// <summary>
/// Describes the region map shown in the Area tab, with the areas where the selected species is found.
/// </summary>
/// <param name="Map">The schematic map of the save's region.</param>
/// <param name="HighlightedLocationIds">The location numbers where the species is found.</param>
internal sealed record SpeciesAreaMap(RegionMap Map, IReadOnlySet<int> HighlightedLocationIds) : RegionMapOverlay(Map)
{
    /// <summary>
    /// Gets a value indicating whether a line or stop of the map is one where the species is found.
    /// </summary>
    /// <param name="locationIds">The location numbers of the line or stop.</param>
    /// <returns><see langword="true"/> when the species is found at one of the locations.</returns>
    public bool IsHighlighted(IReadOnlyList<int> locationIds) => locationIds.Any(HighlightedLocationIds.Contains);

    /// <inheritdoc />
    public override RegionMapMark GetMark(IReadOnlyList<int> locationIds) =>
        IsHighlighted(locationIds) ? RegionMapMark.Some : RegionMapMark.None;
}
