using FullDex.Application;

namespace FullDex.Desktop;

/// <summary>
/// Describes an evolution the player can do now: a species not caught yet whose previous stage is caught.
/// </summary>
/// <param name="FromSpeciesId">The caught previous stage.</param>
/// <param name="Conditions">The ways the previous stage evolves into the species.</param>
internal sealed record ReadyEvolution(int FromSpeciesId, IReadOnlyList<EvolutionCondition> Conditions);

/// <summary>
/// Finds the evolutions the player can do now across the species of a save.
/// </summary>
internal static class ReadyEvolutions
{
    /// <summary>
    /// Finds the species that aren't caught but whose previous evolution stage is.
    /// </summary>
    /// <remarks>
    /// Each family is read once. Only the stage right before a species counts, so a caught Charmander makes Charmeleon
    /// ready, not Charizard.
    /// </remarks>
    /// <param name="speciesIds">The species of the save.</param>
    /// <param name="getState">Gets how far the save has progressed with a species.</param>
    /// <param name="getChain">Gets the evolution family of a species in the save's game, or <see langword="null"/>.</param>
    /// <returns>The ready evolutions, by the species they evolve into.</returns>
    public static IReadOnlyDictionary<int, ReadyEvolution> Find(
        IEnumerable<int> speciesIds,
        Func<int, SpeciesProgressState> getState,
        Func<int, EvolutionChain?> getChain)
    {
        ArgumentNullException.ThrowIfNull(speciesIds);
        ArgumentNullException.ThrowIfNull(getState);
        ArgumentNullException.ThrowIfNull(getChain);

        var species = speciesIds.ToHashSet();
        var visited = new HashSet<int>();
        var ready = new Dictionary<int, ReadyEvolution>();
        foreach (var speciesId in species.Order())
        {
            if (visited.Contains(speciesId) || getState(speciesId) == SpeciesProgressState.Caught)
            {
                continue;
            }

            visited.Add(speciesId);
            if (getChain(speciesId) is not { } chain)
            {
                continue;
            }

            for (var index = 0; index < chain.Stages.Count; index++)
            {
                var stage = chain.Stages[index];
                visited.Add(stage.SpeciesId);
                if (stage.Depth == 0
                    || !species.Contains(stage.SpeciesId)
                    || getState(stage.SpeciesId) == SpeciesProgressState.Caught
                    || FindParent(chain, index) is not { } parent
                    || getState(parent.SpeciesId) != SpeciesProgressState.Caught)
                {
                    continue;
                }

                ready[stage.SpeciesId] = new ReadyEvolution(parent.SpeciesId, stage.Conditions);
            }
        }

        return ready;
    }

    // A stage's parent is the nearest earlier stage one evolution closer to the first stage.
    private static EvolutionStage? FindParent(EvolutionChain chain, int index)
    {
        var depth = chain.Stages[index].Depth;
        for (var previous = index - 1; previous >= 0; previous--)
        {
            if (chain.Stages[previous].Depth == depth - 1)
            {
                return chain.Stages[previous];
            }
        }

        return null;
    }
}
