using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Holds the locations, encounter methods, and evolution families of every species in the save's game, so that the
/// catch planner can look across all species at once.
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

    private SpeciesGameIndex(
        GameFamily game,
        SaveGame? saveGame,
        string languageCode,
        IReadOnlyDictionary<int, IReadOnlyList<SpeciesLocation>> locations,
        IReadOnlyDictionary<int, EvolutionChain> evolutionChains,
        IReadOnlyDictionary<int, SpeciesAcquisition> acquisitions)
    {
        Game = game;
        SaveGame = saveGame;
        LanguageCode = languageCode;
        this.locations = locations;
        this.evolutionChains = evolutionChains;
        this.acquisitions = acquisitions;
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
    /// Reads the locations and evolution family of each species of the save's game.
    /// </summary>
    /// <param name="provider">The provider of per-game species reference data.</param>
    /// <param name="speciesIds">The species to index, usually every species of the save.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="languageCode">The two-letter code of the preferred language of area, game, item, and move names.</param>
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
        foreach (var speciesId in species.Order())
        {
            cancellationToken.ThrowIfCancellationRequested();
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
        return new SpeciesGameIndex(game, saveGame, languageCode, locations, evolutionChains, acquisitions);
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
}
