using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Contains the breeding data of a species in one game.
/// </summary>
/// <param name="EggGroups">The egg groups, or <see langword="null"/> when the games that share the save's regional Pokédex disagree on them.</param>
/// <param name="HatchSteps">
/// The steps needed to hatch an egg of the species in the save's generation, or <see langword="null"/> when the games
/// that share the save's regional Pokédex disagree on them.
/// </param>
public sealed record SpeciesBreedingData(SpeciesEggGroups? EggGroups, int? HatchSteps);

/// <summary>
/// Contains the one or two egg groups of a species.
/// </summary>
/// <param name="First">The first egg group.</param>
/// <param name="Second">The second egg group, or <see langword="null"/> when the species belongs to one group.</param>
public sealed record SpeciesEggGroups(EggGroup First, EggGroup? Second = null)
{
    /// <summary>
    /// Gets the egg groups in order, first group first.
    /// </summary>
    public IReadOnlyList<EggGroup> All => Second is { } second ? [First, second] : [First];
}
