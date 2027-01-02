namespace FullDex.Domain;

/// <summary>
/// Represents one Pokémon the player owns now: one the save holds in a place of the game the player can take it out of.
/// </summary>
/// <param name="SpeciesId">The species, by its national Pokédex number.</param>
/// <param name="Form">The form, in the games' internal numbering, where 0 is the regular form.</param>
/// <param name="Place">The place that holds the Pokémon.</param>
/// <param name="Group">
/// The box, counting from 0, for <see cref="StoragePlace.Box"/>; the Day Care, counting from 0, for
/// <see cref="StoragePlace.DayCare"/>, where 1 is the Battle Resort Day Care in Omega Ruby and Alpha Sapphire and the
/// Route 5 Day Care in FireRed and LeafGreen; and 0 for the other places.
/// </param>
/// <param name="Slot">The slot in the place, counting from 0.</param>
/// <param name="IsShiny">
/// Whether the Pokémon is shiny. Pokémon of Red, Blue, and Yellow never are, because those games don't show it.
/// </param>
/// <param name="HeldItemId">
/// The item the Pokémon holds, in the item numbering of the save's game, or 0 for none. Pokémon of Red, Blue, and Yellow
/// hold no items.
/// </param>
/// <remarks>Eggs aren't stored Pokémon, because they haven't hatched.</remarks>
public sealed record StoredPokemon(
    int SpeciesId,
    int Form,
    StoragePlace Place,
    int Group = 0,
    int Slot = 0,
    bool IsShiny = false,
    int HeldItemId = 0);

/// <summary>
/// Identifies a place of the game that holds Pokémon the player owns.
/// </summary>
/// <remarks>
/// Places that depend on an online service or another device, such as the GTS and the Pokéwalker, aren't listed,
/// because the player can't always take a Pokémon back from them.
/// </remarks>
public enum StoragePlace
{
    /// <summary>
    /// The party.
    /// </summary>
    Party,

    /// <summary>
    /// A box of the PC.
    /// </summary>
    Box,

    /// <summary>
    /// A Day Care.
    /// </summary>
    DayCare,

    /// <summary>
    /// The Battle Box of Generation V and VI.
    /// </summary>
    BattleBox,

    /// <summary>
    /// Poké Pelago in Sun, Moon, Ultra Sun, and Ultra Moon.
    /// </summary>
    PokePelago,

    /// <summary>
    /// Fused with Kyurem: a Reshiram or Zekrom the DNA Splicers separate again.
    /// </summary>
    FusedWithKyurem,

    /// <summary>
    /// Fused with Necrozma: a Solgaleo or Lunala the N-Solarizer or N-Lunarizer separates again.
    /// </summary>
    FusedWithNecrozma
}
