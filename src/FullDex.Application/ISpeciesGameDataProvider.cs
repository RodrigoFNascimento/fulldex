using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Provides species reference data as the save's game defines it, rather than as later games changed it.
/// </summary>
/// <remarks>
/// A regional Pokédex can be shared by games that disagree on a value, such as Deoxys in FireRed and LeafGreen. The save
/// doesn't say which of those games created it, so each method returns <see langword="null"/> when they disagree.
/// </remarks>
public interface ISpeciesGameDataProvider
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

    /// <summary>
    /// Gets the types of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The regional Pokédex of the save's game, which selects that generation's types.</param>
    /// <returns>
    /// The types, or <see langword="null"/> when the game doesn't have the species or the games that share the
    /// regional Pokédex disagree on its types.
    /// </returns>
    SpeciesTypes? GetTypes(int speciesId, RegionalPokedex game);
}

/// <summary>
/// Contains the one or two types of a species in one game.
/// </summary>
/// <param name="Primary">The primary type.</param>
/// <param name="Secondary">The secondary type, or <see langword="null"/> for a single-type species.</param>
public sealed record SpeciesTypes(PokemonType Primary, PokemonType? Secondary = null)
{
    /// <summary>
    /// Gets the types in order, primary type first.
    /// </summary>
    public IReadOnlyList<PokemonType> All => Secondary is { } secondary ? [Primary, secondary] : [Primary];
}
