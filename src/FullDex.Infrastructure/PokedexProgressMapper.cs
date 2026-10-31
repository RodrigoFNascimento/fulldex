using FullDex.Domain;

namespace FullDex.Infrastructure;

/// <summary>
/// Maps parallel Pokédex seen and caught flags to domain progress.
/// </summary>
internal static class PokedexProgressMapper
{
    /// <summary>
    /// Creates progress from zero-based flag positions.
    /// </summary>
    /// <param name="seenFlags">The flags indicating species seen by the player.</param>
    /// <param name="caughtFlags">The flags indicating species caught by the player.</param>
    /// <returns>The mapped Pokédex progress.</returns>
    /// <exception cref="ArgumentNullException">Thrown when either flag sequence is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the sequences are empty or have different lengths.</exception>
    public static PokedexProgress Map(
        IReadOnlyList<bool> seenFlags,
        IReadOnlyList<bool> caughtFlags)
    {
        ArgumentNullException.ThrowIfNull(seenFlags);
        ArgumentNullException.ThrowIfNull(caughtFlags);

        if (seenFlags.Count == 0)
        {
            throw new ArgumentException("The Pokédex flag sequences cannot be empty.", nameof(seenFlags));
        }

        if (seenFlags.Count != caughtFlags.Count)
        {
            throw new ArgumentException(
                "The seen and caught flag sequences must have the same length.",
                nameof(caughtFlags));
        }

        var seenSpecies = new HashSet<int>();
        var caughtSpecies = new HashSet<int>();

        for (var index = 0; index < seenFlags.Count; index++)
        {
            var speciesId = index + 1;
            if (seenFlags[index])
            {
                seenSpecies.Add(speciesId);
            }

            if (caughtFlags[index])
            {
                caughtSpecies.Add(speciesId);
            }
        }

        return new PokedexProgress(
            seenSpecies.Count,
            caughtSpecies.Count,
            seenFlags.Count,
            seenSpecies,
            caughtSpecies);
    }
}
