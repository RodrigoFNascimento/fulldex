using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Holds the saves the player added to their games, and combines their progress into one National Pokédex.
/// </summary>
/// <remarks>
/// A species is seen when any save has seen it, caught when any save has caught it, and owned when any save holds one.
/// The saves keep the order they were added in, and a path is added once.
/// </remarks>
public sealed class SaveCollection
{
    private readonly IEqualityComparer<string> pathComparer;
    private readonly List<CollectedSave> saves = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="SaveCollection"/> class with no saves.
    /// </summary>
    /// <param name="pathComparer">Compares the saves' paths, for example case-insensitively on Windows and macOS.</param>
    public SaveCollection(IEqualityComparer<string> pathComparer)
    {
        ArgumentNullException.ThrowIfNull(pathComparer);
        this.pathComparer = pathComparer;
    }

    /// <summary>
    /// Gets the saves in the order they were added.
    /// </summary>
    public IReadOnlyList<CollectedSave> Saves => saves;

    /// <summary>
    /// Determines whether a save with the path is in the collection.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <returns><see langword="true"/> when the collection holds a save with the path.</returns>
    public bool Contains(string path) => IndexOf(path) >= 0;

    /// <summary>
    /// Adds a save, or replaces the save with the same path in its place, for example after it was read again.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <param name="save">The opened save.</param>
    public void Add(string path, LoadedSave save)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(save);

        var collected = new CollectedSave(path, save);
        var index = IndexOf(path);
        if (index >= 0)
        {
            saves[index] = collected;
        }
        else
        {
            saves.Add(collected);
        }
    }

    /// <summary>
    /// Removes the save with the path.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <returns><see langword="true"/> when a save was removed; <see langword="false"/> when none has the path.</returns>
    public bool Remove(string path)
    {
        var index = IndexOf(path);
        if (index < 0)
        {
            return false;
        }

        saves.RemoveAt(index);
        return true;
    }

    /// <summary>
    /// Combines the progress of every save into one National Pokédex.
    /// </summary>
    /// <returns>
    /// The progress, tracking species up to the highest species number of the saves, with every species any save has
    /// seen or caught, and the Pokémon of every save in the order of the saves. It records no forms or box names, which
    /// belong to one game.
    /// </returns>
    public PokedexProgress CombineProgress()
    {
        var seen = new HashSet<int>();
        var caught = new HashSet<int>();
        var stored = new List<StoredPokemon>();
        var total = 0;
        foreach (var progress in saves.Select(collected => collected.Save.Result.Progress))
        {
            caught.UnionWith(progress.CaughtSpecies);
            seen.UnionWith(progress.SeenSpecies);
            seen.UnionWith(progress.CaughtSpecies);
            stored.AddRange(progress.StoredPokemon);
            total = Math.Max(total, progress.TotalSpecies);
        }

        return new PokedexProgress(seen.Count, caught.Count, total, seen, caught) { StoredPokemon = stored };
    }

    /// <summary>
    /// Finds the saves that have caught a species.
    /// </summary>
    /// <param name="speciesId">The species.</param>
    /// <returns>The saves, in the order they were added.</returns>
    public IReadOnlyList<CollectedSave> FindSavesThatCaught(int speciesId) =>
        [.. saves.Where(collected => collected.Save.Result.Progress.CaughtSpecies.Contains(speciesId))];

    /// <summary>
    /// Finds the saves that hold a Pokémon of a species.
    /// </summary>
    /// <param name="speciesId">The species.</param>
    /// <returns>The saves, in the order they were added.</returns>
    public IReadOnlyList<CollectedSave> FindSavesThatOwn(int speciesId) =>
        [.. saves.Where(collected => collected.Save.Result.Progress.StoredPokemon.Any(pokemon => pokemon.SpeciesId == speciesId))];

    /// <summary>
    /// Finds the saves whose game can get a species.
    /// </summary>
    /// <param name="speciesId">The species.</param>
    /// <param name="findAcquisition">
    /// Finds how a species is obtained in a save's game, for example from the save's <see cref="SpeciesGameIndex"/>,
    /// or returns <see langword="null"/> when that isn't known yet.
    /// </param>
    /// <returns>The saves whose game can get the species, each with how, in the order the saves were added.</returns>
    public IReadOnlyList<CollectedAcquisition> FindSavesThatCanGet(
        int speciesId,
        Func<CollectedSave, int, SpeciesAcquisition?> findAcquisition)
    {
        ArgumentNullException.ThrowIfNull(findAcquisition);

        var found = new List<CollectedAcquisition>();
        foreach (var collected in saves)
        {
            if (findAcquisition(collected, speciesId) is { IsObtainable: true } acquisition)
            {
                found.Add(new CollectedAcquisition(collected, acquisition));
            }
        }

        return found;
    }

    private int IndexOf(string path) => saves.FindIndex(collected => pathComparer.Equals(collected.Path, path));
}

/// <summary>
/// Pairs a save of a <see cref="SaveCollection"/> with its local path.
/// </summary>
/// <param name="Path">The save's local path.</param>
/// <param name="Save">The opened save.</param>
public sealed record CollectedSave(string Path, LoadedSave Save);

/// <summary>
/// Says how a save of a <see cref="SaveCollection"/> can get a species.
/// </summary>
/// <param name="Save">The save whose game can get the species.</param>
/// <param name="Acquisition">How the species is obtained in that game.</param>
public sealed record CollectedAcquisition(CollectedSave Save, SpeciesAcquisition Acquisition);
