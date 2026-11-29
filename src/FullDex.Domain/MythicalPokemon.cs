namespace FullDex.Domain;

/// <summary>
/// Lists the Mythical Pokémon, which the games distributed through events instead of placing them in the game.
/// </summary>
public static class MythicalPokemon
{
    private static readonly int[] GenerationOneTwo = [151, 251];
    private static readonly int[] GenerationThree = [385, 386];
    private static readonly int[] GenerationFour = [489, 490, 491, 492, 493];
    private static readonly int[] GenerationFive = [494, 647, 648, 649];
    private static readonly int[] GenerationSix = [719, 720, 721];
    private static readonly int[] GenerationSeven = [801, 802, 807, 808, 809];

    /// <summary>
    /// Gets the Mythical Pokémon of Generation V.
    /// </summary>
    public static IReadOnlyList<int> OfGenerationFive => GenerationFive;

    /// <summary>
    /// Gets the Mythical Pokémon of Generation VI.
    /// </summary>
    public static IReadOnlyList<int> OfGenerationSix => GenerationSix;

    /// <summary>
    /// Gets the Mythical Pokémon introduced up to a generation.
    /// </summary>
    /// <param name="generation">The latest generation to include, from 1. Generations I and II share Mew and Celebi.</param>
    /// <returns>The species identifiers in ascending order.</returns>
    public static IReadOnlyList<int> UpTo(int generation) =>
    [
        .. GenerationOneTwo,
        .. GenerationThree,
        .. generation >= 4 ? GenerationFour : [],
        .. generation >= 5 ? GenerationFive : [],
        .. generation >= 6 ? GenerationSix : [],
        .. generation >= 7 ? GenerationSeven : []
    ];

    /// <summary>
    /// Returns a value indicating whether a species is a Mythical Pokémon.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <returns><see langword="true"/> for a Mythical Pokémon of any generation.</returns>
    public static bool Contains(int speciesId) => UpTo(7).Contains(speciesId);
}
