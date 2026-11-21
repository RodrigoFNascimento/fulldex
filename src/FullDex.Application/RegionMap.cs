namespace FullDex.Application;

/// <summary>
/// Describes a schematic, subway-style map of a game's region, drawn for FullDex rather than taken from the game.
/// </summary>
/// <remarks>
/// The map has no names, like the town map of the in-game Pokédex. It shows only the towns and the places that have
/// encounters, and the Area tab lists the names.
/// </remarks>
/// <param name="Width">The width of the map's coordinate space.</param>
/// <param name="Height">The height of the map's coordinate space.</param>
/// <param name="Lines">The routes, bridges, sea routes, and branches that connect the stops.</param>
/// <param name="Stops">The towns and areas.</param>
public sealed record RegionMap(
    double Width,
    double Height,
    IReadOnlyList<RegionMapLine> Lines,
    IReadOnlyList<RegionMapStop> Stops);

/// <summary>
/// Describes a line of a region map, such as a route or the branch that leads to an area.
/// </summary>
/// <param name="LocationIds">The game location numbers of the line, which match <see cref="SpeciesLocation.LocationId"/>, or none for a line that only connects others, such as a bridge with no encounters.</param>
/// <param name="Points">The points the line passes through, in map coordinates.</param>
/// <param name="IsPassage">A value indicating whether the line is an underground passage, such as a tunnel, drawn dotted like on the in-game town map.</param>
public sealed record RegionMapLine(
    IReadOnlyList<int> LocationIds,
    IReadOnlyList<MapPoint> Points,
    bool IsPassage);

/// <summary>
/// Describes a town or area of a region map.
/// </summary>
/// <param name="LocationIds">The game location numbers of the stop, which match <see cref="SpeciesLocation.LocationId"/>.</param>
/// <param name="Position">The position in map coordinates.</param>
/// <param name="IsTown">A value indicating whether the stop is a town or city rather than an area such as a cave.</param>
public sealed record RegionMapStop(
    IReadOnlyList<int> LocationIds,
    MapPoint Position,
    bool IsTown);

/// <summary>
/// Identifies a point in a region map's coordinate space.
/// </summary>
/// <param name="X">The horizontal position, growing to the right.</param>
/// <param name="Y">The vertical position, growing downward.</param>
public readonly record struct MapPoint(double X, double Y);
