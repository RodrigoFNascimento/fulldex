namespace FullDex.Domain;

/// <summary>
/// Lists the species that no game or event of a generation ever gave as a shiny Pokémon, not even through a transfer from
/// an earlier game.
/// </summary>
/// <remarks>
/// These are facts about the games, checked against Bulbapedia's list of unobtainable Shiny Pokémon in January 2027. The
/// list covers whole species, not single forms, such as Cosplay Pikachu. Generation II has none.
/// </remarks>
public static class UnobtainableShinies
{
    private static readonly Dictionary<int, int[]> GenerationsBySpecies = new()
    {
        [251] = [3, 4, 5, 6], // Celebi
        [493] = [4, 5], // Arceus
        [494] = [5, 6, 7], // Victini
        [643] = [5], // Reshiram
        [644] = [5], // Zekrom
        [647] = [5, 6, 7], // Keldeo
        [648] = [5, 6, 7], // Meloetta
        [718] = [6], // Zygarde
        [720] = [6, 7], // Hoopa
        [721] = [6, 7], // Volcanion
        [789] = [7], // Cosmog
        [790] = [7], // Cosmoem
        [801] = [7], // Magearna
        [802] = [7], // Marshadow
        [807] = [7] // Zeraora
    };

    /// <summary>
    /// Returns a value indicating whether a species was never available as a shiny Pokémon in a generation.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="generation">The generation of the save's game.</param>
    /// <returns><see langword="true"/> when no game or event of the generation gave a shiny one.</returns>
    public static bool Contains(int speciesId, int generation) =>
        GenerationsBySpecies.TryGetValue(speciesId, out var generations) && generations.Contains(generation);
}
