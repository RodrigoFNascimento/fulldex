using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Contains the base stats of a species in one game.
/// </summary>
/// <param name="HitPoints">The base HP.</param>
/// <param name="Attack">The base Attack.</param>
/// <param name="Defense">The base Defense.</param>
/// <param name="SpecialAttack">The base Special Attack.</param>
/// <param name="SpecialDefense">The base Special Defense.</param>
/// <param name="Speed">The base Speed.</param>
/// <param name="HasSingleSpecial">
/// Whether the game has one Special stat instead of Special Attack and Special Defense, as Generation I games do. Both
/// <paramref name="SpecialAttack"/> and <paramref name="SpecialDefense"/> then hold the Special stat.
/// </param>
public sealed record SpeciesBaseStats(
    int HitPoints,
    int Attack,
    int Defense,
    int SpecialAttack,
    int SpecialDefense,
    int Speed,
    bool HasSingleSpecial = false)
{
    /// <summary>
    /// Gets the sum of the base stats, counting a single Special stat once.
    /// </summary>
    public int Total => HitPoints + Attack + Defense + SpecialAttack + (HasSingleSpecial ? 0 : SpecialDefense) + Speed;
}
