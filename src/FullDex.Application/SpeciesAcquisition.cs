using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Describes how the player can get a species in the save's game, or where else it comes from.
/// </summary>
/// <param name="Sources">
/// The ways to get the species, in the order of <see cref="SpeciesSource"/>. The ways inside the save's game come first;
/// when there are none, the list holds one of <see cref="SpeciesSource.VersionExclusive"/>,
/// <see cref="SpeciesSource.Event"/>, or <see cref="SpeciesSource.AnotherGame"/>.
/// </param>
/// <param name="FromSpeciesId">
/// The species it evolves from, for <see cref="SpeciesSource.Evolution"/> and <see cref="SpeciesSource.TradeEvolution"/>,
/// or the species whose eggs hatch into it, for <see cref="SpeciesSource.Breeding"/>; otherwise <see langword="null"/>.
/// </param>
/// <param name="EvolutionConditions">The ways <paramref name="FromSpeciesId"/> evolves into the species, or an empty list.</param>
/// <param name="OnlyIn">
/// The games of the family that have the species: for <see cref="SpeciesSource.VersionExclusive"/>, the other games; for
/// a save that doesn't record its game, the games it may come from that have the species. Empty when it doesn't matter.
/// </param>
/// <param name="NeedsEndedOnlineService">
/// A value indicating whether the species came only from events that needed an online service that has ended, such as
/// Nintendo Wi-Fi Connection.
/// </param>
public sealed record SpeciesAcquisition(
    IReadOnlyList<SpeciesSource> Sources,
    int? FromSpeciesId,
    IReadOnlyList<EvolutionCondition> EvolutionConditions,
    IReadOnlyList<SaveGame> OnlyIn,
    bool NeedsEndedOnlineService)
{
    /// <summary>
    /// Gets a value indicating whether the player can get the species in the save's game.
    /// </summary>
    /// <remarks>
    /// For a save that doesn't record its game, a species that only one of its possible games has counts as obtainable,
    /// and <see cref="OnlyIn"/> names that game.
    /// </remarks>
    public bool IsObtainable => Sources.Any(source => source < SpeciesSource.VersionExclusive);

    /// <inheritdoc />
    public bool Equals(SpeciesAcquisition? other) =>
        other is not null
        && Sources.SequenceEqual(other.Sources)
        && FromSpeciesId == other.FromSpeciesId
        && EvolutionConditions.SequenceEqual(other.EvolutionConditions)
        && OnlyIn.SequenceEqual(other.OnlyIn)
        && NeedsEndedOnlineService == other.NeedsEndedOnlineService;

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(Sources.Count, FromSpeciesId, OnlyIn.Count, NeedsEndedOnlineService);
}

/// <summary>
/// Identifies a way to get a species.
/// </summary>
/// <remarks>
/// The values before <see cref="VersionExclusive"/> are ways inside the save's game.
/// </remarks>
public enum SpeciesSource
{
    /// <summary>
    /// Caught in the wild, by any encounter method.
    /// </summary>
    Wild,

    /// <summary>
    /// Received as a gift or met once, such as a legendary Pokémon.
    /// </summary>
    Gift,

    /// <summary>
    /// Received in an in-game trade.
    /// </summary>
    InGameTrade,

    /// <summary>
    /// Evolved from a species the game has, without trading.
    /// </summary>
    Evolution,

    /// <summary>
    /// Evolved from a species the game has by trading it.
    /// </summary>
    TradeEvolution,

    /// <summary>
    /// Hatched from an egg of a later stage of its family.
    /// </summary>
    Breeding,

    /// <summary>
    /// Found only in another game of the family, such as the other version of a pair.
    /// </summary>
    VersionExclusive,

    /// <summary>
    /// Distributed only through events, such as Mystery Gifts or the tickets that open an island.
    /// </summary>
    Event,

    /// <summary>
    /// Traded from another game of the generation or transferred from an earlier one.
    /// </summary>
    AnotherGame
}

/// <summary>
/// Works out how the player can get each species of the save's game from its locations and evolution families.
/// </summary>
internal static class SpeciesAcquisitions
{
    private const int Ditto = 132;

    /// <summary>
    /// Finds how each species can be obtained.
    /// </summary>
    /// <remarks>
    /// A species is obtainable when the game has it in the wild, as a gift, or in an in-game trade, or when it evolves
    /// from an obtainable species. From Generation II on, the first stage of a family can also be bred from an obtainable
    /// later stage that isn't in the Undiscovered egg group; a genderless or male-only parent needs an obtainable Ditto.
    /// Evolving and breeding are listed only when the game has no wild, gift, or trade encounter of the species, because
    /// the encounter is the shorter way. A place that only an event item opens, such as Navel Rock, makes a species come
    /// from an event. Each game of the family is worked out apart, so a
    /// species found only in the other game of a pair is a version exclusive. Missable encounters, such as a legendary
    /// the player defeated, still count, because detecting them needs each game's event flags.
    /// </remarks>
    /// <param name="provider">The provider of breeding data and event distributions.</param>
    /// <param name="speciesIds">The species of the save.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">The single game that created the save, or <see langword="null"/> when it isn't known.</param>
    /// <param name="getLocations">Gets the locations of a species in every game of the family.</param>
    /// <param name="getChain">Gets the evolution family of a species in the save's game.</param>
    /// <returns>How each species can be obtained.</returns>
    public static IReadOnlyDictionary<int, SpeciesAcquisition> Find(
        ISpeciesGameDataProvider provider,
        IReadOnlyCollection<int> speciesIds,
        GameFamily game,
        SaveGame? saveGame,
        Func<int, IReadOnlyList<SpeciesLocation>> getLocations,
        Func<int, EvolutionChain?> getChain)
    {
        var generation = game.GetGeneration();
        IReadOnlyList<SaveGame?> games = game.GetGames() is { Count: > 0 } familyGames ? [.. familyGames.Cast<SaveGame?>()] : [null];
        var breeders = new Dictionary<int, BreedingParent>();
        var found = games
            .Select(single => FindInGame(provider, speciesIds, game, generation, single, getLocations, getChain, breeders))
            .ToArray();
        var candidates = GetCandidateGames(game, saveGame, games);

        var acquisitions = new Dictionary<int, SpeciesAcquisition>();
        foreach (var speciesId in speciesIds)
        {
            var inCandidates = candidates.Where(index => found[index].ContainsKey(speciesId)).ToArray();
            if (inCandidates.Length > 0)
            {
                var first = found[inCandidates[0]][speciesId];
                acquisitions[speciesId] = new SpeciesAcquisition(
                    [.. inCandidates.SelectMany(index => found[index][speciesId].Sources).Distinct().Order()],
                    first.FromSpeciesId,
                    first.Conditions,
                    inCandidates.Length < candidates.Count ? ToGames(games, inCandidates) : [],
                    false);
                continue;
            }

            var elsewhere = Enumerable.Range(0, games.Count)
                .Where(index => !candidates.Contains(index) && found[index].ContainsKey(speciesId))
                .ToArray();
            acquisitions[speciesId] = elsewhere.Length > 0
                ? new SpeciesAcquisition([SpeciesSource.VersionExclusive], null, [], ToGames(games, elsewhere), false)
                : MythicalPokemon.Contains(speciesId)
                    || getLocations(speciesId).Any(location => location.Method == EncounterMethod.EventItem)
                    || provider.HasEvent(speciesId, game, saveGame)
                    ? new SpeciesAcquisition([SpeciesSource.Event], null, [], [], generation >= 4)
                    : new SpeciesAcquisition([SpeciesSource.AnotherGame], null, [], [], false);
        }

        return acquisitions;
    }

    // The games the save may come from: its own game, or the games a save that doesn't record its game may come from.
    private static IReadOnlyList<int> GetCandidateGames(GameFamily game, SaveGame? saveGame, IReadOnlyList<SaveGame?> games)
    {
        if (saveGame is { } single && games.ToList().IndexOf(single) is var index and >= 0)
        {
            return [index];
        }

        var unrecorded = game.GetUnrecordedGames();
        var candidates = Enumerable.Range(0, games.Count)
            .Where(index => games[index] is { } candidate && unrecorded.Contains(candidate))
            .ToArray();
        return candidates.Length > 0 ? candidates : [.. Enumerable.Range(0, games.Count)];
    }

    private static SaveGame[] ToGames(IReadOnlyList<SaveGame?> games, IEnumerable<int> indexes) =>
        [.. indexes.Select(index => games[index]).OfType<SaveGame>()];

    private static Dictionary<int, Entry> FindInGame(
        ISpeciesGameDataProvider provider,
        IReadOnlyCollection<int> speciesIds,
        GameFamily game,
        int generation,
        SaveGame? single,
        Func<int, IReadOnlyList<SpeciesLocation>> getLocations,
        Func<int, EvolutionChain?> getChain,
        Dictionary<int, BreedingParent> breeders)
    {
        var found = new Dictionary<int, Entry>();
        foreach (var speciesId in speciesIds)
        {
            var sources = getLocations(speciesId)
                .Where(location => location.IsIn(single) && location.Method != EncounterMethod.EventItem)
                .Select(location => ToSource(location.Method))
                .Distinct()
                .ToList();
            if (sources.Count > 0)
            {
                found[speciesId] = new Entry(sources, null, []);
            }
        }

        // Evolving and breeding can make more species obtainable, so repeat until nothing changes.
        bool changed;
        do
        {
            changed = false;
            foreach (var speciesId in speciesIds)
            {
                if (getChain(speciesId) is not { } chain || chain.Stages.FirstOrDefault(stage => stage.SpeciesId == speciesId) is not { } stage)
                {
                    continue;
                }

                var entry = found.GetValueOrDefault(speciesId);
                if (stage.Depth > 0)
                {
                    if (entry is null
                        && chain.FindParent(speciesId) is { } parent
                        && found.ContainsKey(parent.SpeciesId))
                    {
                        var source = stage.Conditions.Count > 0 && stage.Conditions.All(condition => IsTrade(condition.Trigger))
                            ? SpeciesSource.TradeEvolution
                            : SpeciesSource.Evolution;
                        found[speciesId] = new Entry([source], parent.SpeciesId, stage.Conditions);
                        changed = true;
                    }
                }
                else if (generation >= 2
                    && entry is null
                    && chain.Stages.FirstOrDefault(member => member.SpeciesId != speciesId
                        && found.ContainsKey(member.SpeciesId)
                        && CanBreed(provider, game, member.SpeciesId, found, breeders)) is { } breeder)
                {
                    found[speciesId] = new Entry([SpeciesSource.Breeding], breeder.SpeciesId, []);
                    changed = true;
                }
            }
        }
        while (changed);

        return found;
    }

    private static bool CanBreed(
        ISpeciesGameDataProvider provider,
        GameFamily game,
        int speciesId,
        Dictionary<int, Entry> found,
        Dictionary<int, BreedingParent> breeders)
    {
        if (!breeders.TryGetValue(speciesId, out var parent))
        {
            var eggGroups = provider.GetBreedingData(speciesId, game)?.EggGroups;
            var femaleFraction = provider.GetGenderRatio(speciesId, game)?.FemaleFraction;
            parent = new BreedingParent(
                eggGroups is not null && !eggGroups.All.Contains(EggGroup.Undiscovered),
                femaleFraction is null or 0m);
            breeders[speciesId] = parent;
        }

        return parent.CanBreed && (!parent.NeedsDitto || found.ContainsKey(Ditto));
    }

    private static bool IsTrade(EvolutionTrigger trigger) =>
        trigger is EvolutionTrigger.Trade or EvolutionTrigger.TradeHoldingItem or EvolutionTrigger.TradeForSpecies;

    private static SpeciesSource ToSource(EncounterMethod method) => method switch
    {
        EncounterMethod.Special => SpeciesSource.Gift,
        EncounterMethod.Trade => SpeciesSource.InGameTrade,
        _ => SpeciesSource.Wild
    };

    private sealed record Entry(IReadOnlyList<SpeciesSource> Sources, int? FromSpeciesId, IReadOnlyList<EvolutionCondition> Conditions);

    // A breeding parent with an unknown gender ratio is treated as one that needs Ditto.
    private sealed record BreedingParent(bool CanBreed, bool NeedsDitto);
}
