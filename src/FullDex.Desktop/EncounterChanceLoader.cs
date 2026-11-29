using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Loads and keeps the encounter chances of many species of the save's game, for the Catchable now goal.
/// </summary>
internal sealed class EncounterChanceLoader
{
    private readonly IEncounterChanceProvider provider;
    private readonly Dictionary<(int SpeciesId, GameFamily Game, SaveGame? SaveGame), IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>> loaded = [];
    private readonly HashSet<(int SpeciesId, GameFamily Game, SaveGame? SaveGame)> failed = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="EncounterChanceLoader"/> class.
    /// </summary>
    /// <param name="provider">The provider of encounter chances.</param>
    public EncounterChanceLoader(IEncounterChanceProvider provider)
    {
        this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
    }

    /// <summary>
    /// Gets the loaded chances of a species, or <see langword="null"/> when they haven't been loaded.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">The single game the save is limited to, or <see langword="null"/> for every game of the family.</param>
    /// <returns>The chances, keyed by location number and encounter method.</returns>
    public IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>? Get(int speciesId, GameFamily game, SaveGame? saveGame) =>
        loaded.GetValueOrDefault((speciesId, game, saveGame));

    /// <summary>
    /// Returns a value indicating whether the chances of a species couldn't be loaded the last time they were requested.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">The single game the save is limited to, or <see langword="null"/> for every game of the family.</param>
    /// <returns><see langword="true"/> when the last load of the species failed.</returns>
    public bool HasFailed(int speciesId, GameFamily game, SaveGame? saveGame) => failed.Contains((speciesId, game, saveGame));

    /// <summary>
    /// Forgets which loads failed, so that the next load requests those species again.
    /// </summary>
    public void ForgetFailures() => failed.Clear();

    /// <summary>
    /// Loads the chances of the species that are neither loaded nor failed.
    /// </summary>
    /// <param name="species">The species to load, each with the regional form the save's game uses, or <see langword="null"/> for the regular form.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">The single game the save is limited to, or <see langword="null"/> for every game of the family.</param>
    /// <param name="progress">Called after each species, with the number of species done so far.</param>
    /// <param name="cancellationToken">The token used to cancel the load.</param>
    /// <returns>A task that completes when every species is loaded or has failed.</returns>
    /// <remarks>
    /// The species load one at a time, because the provider already requests up to four areas of a species at once, and
    /// PokéAPI's fair use policy asks for few requests at a time.
    /// </remarks>
    public async Task LoadAsync(
        IReadOnlyList<(int SpeciesId, RegionalForm? Form)> species,
        GameFamily game,
        SaveGame? saveGame,
        Action<int> progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(species);
        ArgumentNullException.ThrowIfNull(progress);

        var pending = species.Where(item => !IsKnown(item.SpeciesId, game, saveGame)).ToArray();
        for (var index = 0; index < pending.Length; index++)
        {
            var (speciesId, form) = pending[index];
            try
            {
                loaded[(speciesId, game, saveGame)] = await provider.GetChancesAsync(speciesId, game, saveGame, form, cancellationToken);
            }
            catch (EncounterChanceUnavailableException)
            {
                failed.Add((speciesId, game, saveGame));
            }

            progress(index + 1);
        }
    }

    /// <summary>
    /// Returns a value indicating whether a species is loaded or has failed, so that a load skips it.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">The single game the save is limited to, or <see langword="null"/> for every game of the family.</param>
    /// <returns><see langword="true"/> when the species needs no load.</returns>
    public bool IsKnown(int speciesId, GameFamily game, SaveGame? saveGame) =>
        loaded.ContainsKey((speciesId, game, saveGame)) || failed.Contains((speciesId, game, saveGame));
}
