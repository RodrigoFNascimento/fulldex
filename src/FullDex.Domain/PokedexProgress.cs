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
    IReadOnlySet<int> CaughtSpecies);
