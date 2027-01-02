using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Holds the locations, encounter methods, evolution families, moves, and abilities of every species in the save's game,
/// so that the catch planner and the list filters can look across all species at once.
/// </summary>
/// <remarks>
/// Reading the locations of every species runs the encounter generator once per species and game, which takes up to a
/// few hundred milliseconds, so build the index off the UI thread. The locations of every game of the family are read,
/// so that the index can tell version exclusives apart. The index doesn't depend on the save's progress, so a reloaded
/// save of the same game keeps it.
/// </remarks>
public sealed class SpeciesGameIndex
{
    private readonly IReadOnlyDictionary<int, IReadOnlyList<SpeciesLocation>> locations;
    private readonly IReadOnlyDictionary<int, EvolutionChain> evolutionChains;
    private readonly IReadOnlyDictionary<int, IReadOnlyList<int>> speciesByLocation;
    private readonly IReadOnlyDictionary<int, SpeciesAcquisition> acquisitions;
    private readonly IReadOnlyDictionary<int, IReadOnlySet<int>> speciesByMove;
    private readonly IReadOnlyDictionary<int, IReadOnlySet<int>> speciesByAbility;
    private readonly IReadOnlySet<int> shinyLocked;

    private SpeciesGameIndex(
        GameFamily game,
        SaveGame? saveGame,
        string languageCode,
        IReadOnlyDictionary<int, IReadOnlyList<SpeciesLocation>> locations,
        IReadOnlyDictionary<int, EvolutionChain> evolutionChains,
        IReadOnlyDictionary<int, SpeciesAcquisition> acquisitions,
        SpeciesMovesAndAbilities movesAndAbilities,
        IReadOnlySet<int> shinyLocked)
    {
        Game = game;
        SaveGame = saveGame;
        LanguageCode = languageCode;
        this.locations = locations;
        this.evolutionChains = evolutionChains;
        this.acquisitions = acquisitions;
        this.shinyLocked = shinyLocked;
        speciesByMove = movesAndAbilities.SpeciesByMove;
        speciesByAbility = movesAndAbilities.SpeciesByAbility;
        Moves = movesAndAbilities.Moves;
        Abilities = movesAndAbilities.Abilities;
        speciesByLocation = locations
            .SelectMany(entry => entry.Value
                .Where(location => location.IsIn(saveGame))
                .Select(location => (location.LocationId, SpeciesId: entry.Key)))
            .GroupBy(item => item.LocationId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<int>)group.Select(item => item.SpeciesId).Distinct().Order().ToArray());
        Places = locations
            .SelectMany(entry => entry.Value.Where(location => location.IsIn(saveGame)))
            .GroupBy(location => location.AreaName, StringComparer.Ordinal)
            .Select(group =>
            {
                var locationIds = group.Select(location => location.LocationId).Distinct().Order().ToArray();
                return new SpeciesPlace(
                    group.Key,
                    locationIds,
                    [.. locationIds.SelectMany(locationId => speciesByLocation[locationId]).Distinct().Order()]);
            })
            .OrderBy(place => place.LocationIds[0])
            .ThenBy(place => place.Name, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// Gets the family of the game the index was built for.
    /// </summary>
    public GameFamily Game { get; }

    /// <summary>
    /// Gets the single game that created the save, or <see langword="null"/> when the index covers every game of the family
    /// that the save may come from.
    /// </summary>
    public SaveGame? SaveGame { get; }

    /// <summary>
    /// Gets the two-letter code of the language of the area names and evolution items.
    /// </summary>
    public string LanguageCode { get; }

    /// <summary>
    /// Gets the location numbers where at least one species is found, in ascending order.
    /// </summary>
    public IReadOnlyList<int> LocationIds => [.. speciesByLocation.Keys.Order()];

    /// <summary>
    /// Gets the places where at least one species is found, ordered by their lowest location number, which follows the
    /// game's own order of its locations.
    /// </summary>
    /// <remarks>
    /// A place groups the location numbers that share an area name, so that an area the game numbers more than once is
    /// listed once.
    /// </remarks>
    public IReadOnlyList<SpeciesPlace> Places { get; }

    /// <summary>
    /// Gets the moves that at least one species learns in the save's game, by any learn method the Moves tab shows, in
    /// identifier order.
    /// </summary>
    public IReadOnlyList<GameObjectName> Moves { get; }

    /// <summary>
    /// Gets the abilities that at least one species has in the save's game, hidden abilities included, in identifier
    /// order. The list is empty for games without abilities, such as Red, Blue, and Yellow.
    /// </summary>
    public IReadOnlyList<GameObjectName> Abilities { get; }

    /// <summary>
    /// Reads the locations, evolution family, moves, and abilities of each species of the save's game.
    /// </summary>
    /// <param name="provider">The provider of per-game species reference data.</param>
    /// <param name="speciesIds">The species to index, usually every species of the save.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="languageCode">The two-letter code of the preferred language of area, game, item, move, and ability names.</param>
    /// <param name="saveGame">
    /// The single game that created the save, which limits the locations to that game's encounters and the evolutions to
    /// that game's, or <see langword="null"/> for every game of the family.
    /// </param>
    /// <param name="cancellationToken">Stops the build between species, for example when another save is opened.</param>
    /// <returns>The index. A species the game doesn't have is left out.</returns>
    /// <exception cref="OperationCanceledException">Thrown when the build is canceled.</exception>
    public static SpeciesGameIndex Build(
        ISpeciesGameDataProvider provider,
        IEnumerable<int> speciesIds,
        GameFamily game,
        string languageCode,
        SaveGame? saveGame = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(speciesIds);
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);

        var species = speciesIds.ToHashSet();
        var locations = new Dictionary<int, IReadOnlyList<SpeciesLocation>>();
        var evolutionChains = new Dictionary<int, EvolutionChain>();
        var movesAndAbilities = new SpeciesMovesAndAbilities();
        var shinyLocked = new HashSet<int>();
        foreach (var speciesId in species.Order())
        {
            cancellationToken.ThrowIfCancellationRequested();
            movesAndAbilities.Add(speciesId, provider.GetLearnset(speciesId, game, languageCode), provider.GetAbilities(speciesId, game));
            if (provider.IsShinyLocked(speciesId, game, saveGame))
            {
                shinyLocked.Add(speciesId);
            }

            // Every game's locations are read, so that a species found only in the other game of a pair is known.
            if (provider.GetLocations(speciesId, game, languageCode) is { } speciesLocations)
            {
                locations[speciesId] = speciesLocations;
            }

            if (evolutionChains.ContainsKey(speciesId))
            {
                continue;
            }

            // Every stage of a family shares its chain, so each family is read once.
            if (provider.GetEvolutionChain(speciesId, game, languageCode, saveGame) is { } chain)
            {
                evolutionChains[speciesId] = chain;
                foreach (var stage in chain.Stages.Where(stage => species.Contains(stage.SpeciesId)))
                {
                    evolutionChains.TryAdd(stage.SpeciesId, chain);
                }
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        var acquisitions = SpeciesAcquisitions.Find(
            provider,
            species,
            game,
            saveGame,
            speciesId => locations.GetValueOrDefault(speciesId) ?? [],
            evolutionChains.GetValueOrDefault);
        movesAndAbilities.NameAbilities(abilityId => provider.GetAbilityName(abilityId, languageCode));
        return new SpeciesGameIndex(game, saveGame, languageCode, locations, evolutionChains, acquisitions, movesAndAbilities, shinyLocked);
    }

    /// <summary>
    /// Gets the areas and encounter methods where a species is found.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <returns>The locations, which are empty when the species can't be found in the game or isn't in the index.</returns>
    public IReadOnlyList<SpeciesLocation> GetLocations(int speciesId) =>
        locations.TryGetValue(speciesId, out var speciesLocations)
            ? [.. speciesLocations.Where(location => location.IsIn(SaveGame))]
            : [];

    /// <summary>
    /// Gets how the player can get a species in the save's game, or where else it comes from.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <returns>How to get the species, or <see langword="null"/> when it isn't in the index.</returns>
    public SpeciesAcquisition? GetAcquisition(int speciesId) => acquisitions.GetValueOrDefault(speciesId);

    /// <summary>
    /// Returns a value indicating whether the save's game gives a species only in ways that can never be shiny.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <returns><see langword="true"/> when a shiny one can come only from another game or an event.</returns>
    public bool IsShinyLocked(int speciesId) => shinyLocked.Contains(speciesId);

    /// <summary>
    /// Gets the evolution family of a species.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <returns>The family, or <see langword="null"/> when the species isn't in the index.</returns>
    public EvolutionChain? GetEvolutionChain(int speciesId) => evolutionChains.GetValueOrDefault(speciesId);

    /// <summary>
    /// Gets the species found in a location.
    /// </summary>
    /// <param name="locationId">The game's location number, as <see cref="SpeciesLocation.LocationId"/> gives it.</param>
    /// <returns>The species in ascending order, or an empty list when none is found there.</returns>
    public IReadOnlyList<int> GetSpeciesAt(int locationId) =>
        speciesByLocation.TryGetValue(locationId, out var speciesIds) ? speciesIds : [];

    /// <summary>
    /// Gets the species that learn a move in the save's game.
    /// </summary>
    /// <param name="moveId">The move identifier, as <see cref="Moves"/> gives it.</param>
    /// <returns>The species, or an empty set when none learns the move.</returns>
    public IReadOnlySet<int> GetSpeciesWithMove(int moveId) =>
        speciesByMove.TryGetValue(moveId, out var speciesIds) ? speciesIds : new HashSet<int>();

    /// <summary>
    /// Gets the species that can have an ability in the save's game, as a regular or a hidden ability.
    /// </summary>
    /// <param name="abilityId">The ability identifier, as <see cref="Abilities"/> gives it.</param>
    /// <returns>The species, or an empty set when none has the ability.</returns>
    public IReadOnlySet<int> GetSpeciesWithAbility(int abilityId) =>
        speciesByAbility.TryGetValue(abilityId, out var speciesIds) ? speciesIds : new HashSet<int>();

    /// <summary>
    /// Collects the moves and abilities of each species while the index is built.
    /// </summary>
    private sealed class SpeciesMovesAndAbilities
    {
        private readonly Dictionary<int, HashSet<int>> speciesByMove = [];
        private readonly Dictionary<int, HashSet<int>> speciesByAbility = [];
        private readonly Dictionary<int, string> moveNames = [];

        public IReadOnlyDictionary<int, IReadOnlySet<int>> SpeciesByMove =>
            speciesByMove.ToDictionary(entry => entry.Key, entry => (IReadOnlySet<int>)entry.Value);

        public IReadOnlyDictionary<int, IReadOnlySet<int>> SpeciesByAbility =>
            speciesByAbility.ToDictionary(entry => entry.Key, entry => (IReadOnlySet<int>)entry.Value);

        public IReadOnlyList<GameObjectName> Moves =>
            [.. moveNames.OrderBy(entry => entry.Key).Select(entry => new GameObjectName(entry.Key, entry.Value))];

        public IReadOnlyList<GameObjectName> Abilities { get; private set; } = [];

        public void Add(int speciesId, SpeciesLearnset? learnset, SpeciesAbilities? abilities)
        {
            // A learn method the games of the family disagree on is null, and the Moves tab leaves it out too.
            var moves = new[] { learnset?.LevelUp, learnset?.Machines, learnset?.Egg, learnset?.Tutor }
                .SelectMany(list => list ?? []);
            foreach (var move in moves)
            {
                moveNames.TryAdd(move.MoveId, move.Name);
                AddSpecies(speciesByMove, move.MoveId, speciesId);
            }

            if (abilities is null)
            {
                return;
            }

            foreach (var abilityId in abilities.HiddenAbilityId is { } hidden ? abilities.Regular.Append(hidden) : abilities.Regular)
            {
                AddSpecies(speciesByAbility, abilityId, speciesId);
            }
        }

        public void NameAbilities(Func<int, string?> name)
        {
            Abilities =
            [
                .. speciesByAbility.Keys.Order()
                    .Select(abilityId => name(abilityId) is { } abilityName ? new GameObjectName(abilityId, abilityName) : null)
                    .OfType<GameObjectName>()
            ];
        }

        private static void AddSpecies(Dictionary<int, HashSet<int>> speciesByValue, int value, int speciesId)
        {
            if (!speciesByValue.TryGetValue(value, out var speciesIds))
            {
                speciesIds = [];
                speciesByValue[value] = speciesIds;
            }

            speciesIds.Add(speciesId);
        }
    }
}
