using FullDex.Application;

namespace FullDex.Desktop;

/// <summary>
/// Describes a place of the save's game and the missing species the catch planner can show there.
/// </summary>
/// <param name="Place">The place, with every species found there.</param>
/// <param name="MissingSpeciesIds">The missing species of the current view whose data the detail panel shows, in ascending order.</param>
/// <param name="Label">The localized label of the place drop-down, with the number of missing species.</param>
internal sealed record MissingPlaceOption(SpeciesPlace Place, IReadOnlyList<int> MissingSpeciesIds, string Label)
{
    /// <summary>
    /// Gets a value indicating whether the option stands for every place, as the first option of the Catchable now goal.
    /// </summary>
    public bool IsAllPlaces => Place.LocationIds.Count == 0;

    /// <summary>
    /// Creates the option that stands for every place, which has no location of its own, so the map never marks it.
    /// </summary>
    /// <param name="name">The localized name, for example "All places".</param>
    /// <param name="speciesIds">The species of every place, in ascending order.</param>
    /// <param name="label">The localized label of the place drop-down.</param>
    /// <returns>The option.</returns>
    public static MissingPlaceOption AllPlaces(string name, IReadOnlyList<int> speciesIds, string label) =>
        new(new SpeciesPlace(name, [], speciesIds), speciesIds, label);

    /// <summary>
    /// Gets a comparer that treats two options as equal when they name the same place with the same missing species.
    /// </summary>
    public static IEqualityComparer<MissingPlaceOption> SameContent { get; } = EqualityComparer<MissingPlaceOption>.Create(
        (left, right) => ReferenceEquals(left, right)
            || (left is not null
                && right is not null
                && left.Label == right.Label
                && left.Place.LocationIds.SequenceEqual(right.Place.LocationIds)
                && left.MissingSpeciesIds.SequenceEqual(right.MissingSpeciesIds)),
        option => option.Label.GetHashCode(StringComparison.Ordinal));

    /// <summary>
    /// Returns the label, which the drop-down shows and assistive technologies announce for the option.
    /// </summary>
    /// <returns>The localized label.</returns>
    public override string ToString() => Label;
}

/// <summary>
/// Describes the catch planner's region map, which colors each place by its number of missing species and outlines the
/// selected place.
/// </summary>
/// <param name="Map">The schematic map of the save's region.</param>
/// <param name="Places">The places with missing species.</param>
/// <param name="SelectedPlace">The place whose missing species the list shows, or <see langword="null"/> for none.</param>
internal sealed record MissingSpeciesMap(
    RegionMap Map,
    IReadOnlyList<MissingPlaceOption> Places,
    MissingPlaceOption? SelectedPlace) : RegionMapOverlay(Map)
{
    /// <summary>
    /// Gets the number of missing species from which a place is marked brightly.
    /// </summary>
    internal const int ManyMissing = 5;

    /// <summary>
    /// Gets the number of missing species from which a place is marked in the accent color.
    /// </summary>
    internal const int SomeMissing = 2;

    /// <summary>
    /// Gets the place with the most missing species among the places of a line or stop.
    /// </summary>
    /// <param name="locationIds">The location numbers of the line or stop.</param>
    /// <returns>The place, or <see langword="null"/> when none of the locations has missing species.</returns>
    public MissingPlaceOption? FindPlace(IReadOnlyList<int> locationIds) => Places
        .Where(place => place.Place.LocationIds.Any(locationIds.Contains))
        .OrderByDescending(place => place.MissingSpeciesIds.Count)
        .FirstOrDefault();

    /// <inheritdoc />
    public override RegionMapMark GetMark(IReadOnlyList<int> locationIds)
    {
        // A line or stop that several places share counts each missing species once.
        var missing = Places
            .Where(place => place.Place.LocationIds.Any(locationIds.Contains))
            .SelectMany(place => place.MissingSpeciesIds)
            .Distinct()
            .Count();
        return missing switch
        {
            0 => RegionMapMark.None,
            < SomeMissing => RegionMapMark.Few,
            < ManyMissing => RegionMapMark.Some,
            _ => RegionMapMark.Many
        };
    }

    /// <inheritdoc />
    public override bool IsSelected(IReadOnlyList<int> locationIds) =>
        SelectedPlace is { } selected && selected.Place.LocationIds.Any(locationIds.Contains);
}
