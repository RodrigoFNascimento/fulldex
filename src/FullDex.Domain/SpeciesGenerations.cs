namespace FullDex.Domain;

/// <summary>
/// Provides the generation that introduced each species, by its national number.
/// </summary>
public static class SpeciesGenerations
{
    // The national number of the last species of each generation, from Generation I to VII.
    private static readonly int[] LastSpeciesIds = [151, 251, 386, 493, 649, 721, 809];

    /// <summary>
    /// Gets the highest generation that FullDex knows the species of.
    /// </summary>
    public static int LatestGeneration => LastSpeciesIds.Length;

    /// <summary>
    /// Gets the generation that introduced a species, for example 1 for Pikachu and 5 for Victini.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <returns>The generation number, from 1 to <see cref="LatestGeneration"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the species isn't from Generation I to VII.</exception>
    public static int GetGeneration(int speciesId)
    {
        if (speciesId <= 0 || speciesId > LastSpeciesIds[^1])
        {
            throw new ArgumentOutOfRangeException(nameof(speciesId), speciesId, "The species isn't from Generation I to VII.");
        }

        return Array.FindIndex(LastSpeciesIds, last => speciesId <= last) + 1;
    }
}
