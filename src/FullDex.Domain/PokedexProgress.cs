namespace FullDex.Domain;

/// <summary>
/// Represents the Pokédex progress reported by a save file.
/// </summary>
/// <param name="SeenCount">The number of species seen by the player.</param>
/// <param name="CaughtCount">The number of species caught by the player.</param>
/// <param name="TotalSpecies">The total number of species tracked by the save file.</param>
/// <param name="SeenSpecies">The species identifiers recorded as seen.</param>
/// <param name="CaughtSpecies">The species identifiers recorded as caught.</param>
public sealed record PokedexProgress(
    int SeenCount,
    int CaughtCount,
    int TotalSpecies,
    IReadOnlySet<int> SeenSpecies,
    IReadOnlySet<int> CaughtSpecies)
{
    /// <summary>
    /// Gets the forms the save records for each species that has more than one, keyed by species identifier.
    /// </summary>
    /// <remarks>
    /// The dictionary is empty for games that record no forms, and leaves out species whose forms the game doesn't record.
    /// </remarks>
    public IReadOnlyDictionary<int, SpeciesForms> Forms { get; init; } = new Dictionary<int, SpeciesForms>();

    /// <summary>
    /// Gets the Pokémon the player owns now, in the game's order: the party, each box in order, then the other places.
    /// </summary>
    public IReadOnlyList<StoredPokemon> StoredPokemon { get; init; } = [];

    /// <summary>
    /// Gets the names of the PC boxes as the player set them, in box order, with an empty name for a box that keeps the
    /// game's default name.
    /// </summary>
    /// <remarks>The list is empty for games whose boxes can't be named, such as Red, Blue, and Yellow.</remarks>
    public IReadOnlyList<string> BoxNames { get; init; } = [];

    /// <summary>
    /// Gets the items in the bag and the PC's item storage, with their counts, keyed by item identifier in the item
    /// numbering of the save's game.
    /// </summary>
    /// <remarks>The dictionary is empty for a combined collection of saves, whose games number their items differently.</remarks>
    public IReadOnlyDictionary<int, int> Items { get; init; } = new Dictionary<int, int>();

    /// <summary>
    /// Counts the copies of an item the player has: those in the bag and the PC, and those the owned Pokémon hold.
    /// </summary>
    /// <param name="itemId">The item, in the item numbering of the save's game.</param>
    /// <returns>The number of copies, 0 when the player has none.</returns>
    public int CountItem(int itemId) =>
        itemId <= 0 ? 0 : Items.GetValueOrDefault(itemId) + StoredPokemon.Count(pokemon => pokemon.HeldItemId == itemId);

    /// <summary>
    /// Counts the Pokémon the player owns of each species.
    /// </summary>
    /// <returns>The number of stored Pokémon of each owned species, keyed by species identifier.</returns>
    public IReadOnlyDictionary<int, int> CountOwned() =>
        StoredPokemon.GroupBy(pokemon => pokemon.SpeciesId).ToDictionary(group => group.Key, group => group.Count());
}
