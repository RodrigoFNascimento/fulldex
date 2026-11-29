namespace FullDex.Application;

/// <summary>
/// Describes a named area of the save's game and the species found there.
/// </summary>
/// <param name="Name">The localized area name, for example "Viridian Forest".</param>
/// <param name="LocationIds">The game's location numbers that have this name, in ascending order.</param>
/// <param name="SpeciesIds">The species found in the area, in ascending order.</param>
public sealed record SpeciesPlace(string Name, IReadOnlyList<int> LocationIds, IReadOnlyList<int> SpeciesIds);
