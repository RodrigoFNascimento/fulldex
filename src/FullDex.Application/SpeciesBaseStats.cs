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
public sealed record SpeciesBaseStats(
    int HitPoints,
    int Attack,
    int Defense,
    int SpecialAttack,
    int SpecialDefense,
    int Speed)
{
    /// <summary>
    /// Gets the sum of the six base stats.
    /// </summary>
    public int Total => HitPoints + Attack + Defense + SpecialAttack + SpecialDefense + Speed;
}
