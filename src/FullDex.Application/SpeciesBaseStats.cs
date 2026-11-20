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

/// <summary>
/// Provides the base stats of a species as a game defines them.
/// </summary>
public interface ISpeciesBaseStatsProvider
{
    /// <summary>
    /// Gets the base stats of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The regional Pokédex of the save's game, which selects that game's stats.</param>
    /// <returns>
    /// The base stats, or <see langword="null"/> when the game doesn't have the species or the games that share the
    /// regional Pokédex disagree on its stats.
    /// </returns>
    SpeciesBaseStats? GetBaseStats(int speciesId, RegionalPokedex game);
}
