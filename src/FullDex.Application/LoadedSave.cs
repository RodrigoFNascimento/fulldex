using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Holds what FullDex knows about one opened save: its latest read, the game the player chose for it, and its
/// progress the last time an earlier session read it.
/// </summary>
/// <remarks>
/// Each read of the save is recorded in the save history, so the next session can show what changed. The progress of
/// the earlier session is loaded once per save in each session, so reading the same save again keeps it.
/// </remarks>
public sealed class LoadedSave
{
    private readonly ISaveHistoryStore? historyStore;

    private LoadedSave(SaveFileReadResult result, SaveGame? chosenGame, PokedexProgress? lastSessionProgress, ISaveHistoryStore? historyStore)
    {
        Result = result;
        ChosenGame = chosenGame;
        LastSessionProgress = lastSessionProgress;
        this.historyStore = historyStore;
    }

    /// <summary>
    /// Gets the latest read of the save.
    /// </summary>
    public SaveFileReadResult Result { get; private set; }

    /// <summary>
    /// Gets the family of the save's game, or <see langword="null"/> when it is not known.
    /// </summary>
    public GameFamily? Family => Result.Family;

    /// <summary>
    /// Gets the single game of the save: the game the save records, or else the game the player chose, or
    /// <see langword="null"/> when neither is known.
    /// </summary>
    public SaveGame? Game => Result.Game ?? ChosenGame;

    /// <summary>
    /// Gets the game the player chose for a save that doesn't record its game, or <see langword="null"/> when the
    /// player hasn't chosen one or the save records its game.
    /// </summary>
    public SaveGame? ChosenGame { get; private set; }

    /// <summary>
    /// Gets the games the player chooses between, or an empty list when the save records its game or has no known family.
    /// </summary>
    public IReadOnlyList<SaveGame> GameChoices => GetGameChoices(Result);

    /// <summary>
    /// Gets the save's progress the last time an earlier session read it, or <see langword="null"/> when the save
    /// has no identity, no history is kept, or no earlier session read it.
    /// </summary>
    public PokedexProgress? LastSessionProgress { get; }

    /// <summary>
    /// Opens a save that was read, and records its progress in the save history.
    /// </summary>
    /// <param name="result">The save as it was read.</param>
    /// <param name="chosenGames">The games players chose for saves that don't record their game, by <see cref="SaveIdentity.Key"/>.</param>
    /// <param name="historyStore">The store that remembers each save's progress between launches, or <see langword="null"/> to keep no history.</param>
    /// <param name="previous">The save that was open before, whose earlier-session progress is kept when it's the same save, or <see langword="null"/>.</param>
    /// <returns>The opened save.</returns>
    public static LoadedSave Open(
        SaveFileReadResult result,
        IReadOnlyDictionary<string, SaveGame> chosenGames,
        ISaveHistoryStore? historyStore,
        LoadedSave? previous = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(chosenGames);

        var chosen = result.Identity is { } identity
            && chosenGames.TryGetValue(identity.Key, out var game)
            && GetGameChoices(result).Contains(game)
                ? game
                : (SaveGame?)null;
        PokedexProgress? lastSession = null;
        if (result.Identity is { } key && historyStore is not null)
        {
            lastSession = previous is not null && previous.Result.Identity == key
                ? previous.LastSessionProgress
                : historyStore.Load(key);
            historyStore.Save(key, result.Progress);
        }

        return new LoadedSave(result, chosen, lastSession, historyStore);
    }

    /// <summary>
    /// Determines whether a new read comes from this save, so it can replace the latest read without opening the save again.
    /// </summary>
    /// <param name="result">The new read.</param>
    /// <returns><see langword="true"/> when the platform, game, species count, and identity match; otherwise <see langword="false"/>.</returns>
    public bool IsSameSave(SaveFileReadResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return Result.Kind == result.Kind
            && Result.Family == result.Family
            && Result.Game == result.Game
            && Result.Progress.TotalSpecies == result.Progress.TotalSpecies
            && Result.Identity == result.Identity;
    }

    /// <summary>
    /// Replaces the latest read with a new read of the same save, and records its progress in the save history.
    /// </summary>
    /// <param name="result">The new read.</param>
    /// <exception cref="ArgumentException">Thrown when the read comes from another save; see <see cref="IsSameSave"/>.</exception>
    public void Reload(SaveFileReadResult result)
    {
        if (!IsSameSave(result))
        {
            throw new ArgumentException("The read comes from another save.", nameof(result));
        }

        Result = result;
        if (result.Identity is { } identity)
        {
            historyStore?.Save(identity, result.Progress);
        }
    }

    /// <summary>
    /// Chooses the game of a save that doesn't record its game.
    /// </summary>
    /// <param name="game">One of <see cref="GameChoices"/>, or <see langword="null"/> for either game.</param>
    /// <returns><see langword="true"/> when the choice changed; <see langword="false"/> when the save records its game or the game was already chosen.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the game isn't one of <see cref="GameChoices"/>.</exception>
    public bool ChooseGame(SaveGame? game)
    {
        if (game is { } chosen && !GameChoices.Contains(chosen))
        {
            throw new ArgumentOutOfRangeException(nameof(game), game, "The game isn't one of the save's game choices.");
        }

        if (Result.Game is not null || ChosenGame == game)
        {
            return false;
        }

        ChosenGame = game;
        return true;
    }

    /// <summary>
    /// Counts the species that became seen or caught since an earlier session last read the save.
    /// </summary>
    /// <param name="speciesIds">The species to count, for example those of the current Pokédex view.</param>
    /// <returns>The counts, which are zero when there is no <see cref="LastSessionProgress"/>.</returns>
    public SessionProgressChange CountChangesSinceLastSession(IEnumerable<int> speciesIds)
    {
        ArgumentNullException.ThrowIfNull(speciesIds);

        if (LastSessionProgress is not { } baseline)
        {
            return new SessionProgressChange(0, 0);
        }

        var progress = Result.Progress;
        var seen = 0;
        var caught = 0;
        foreach (var speciesId in speciesIds)
        {
            var isCaught = progress.CaughtSpecies.Contains(speciesId);
            if ((isCaught || progress.SeenSpecies.Contains(speciesId)) && !baseline.SeenSpecies.Contains(speciesId))
            {
                seen++;
            }

            if (isCaught && !baseline.CaughtSpecies.Contains(speciesId))
            {
                caught++;
            }
        }

        return new SessionProgressChange(seen, caught);
    }

    private static IReadOnlyList<SaveGame> GetGameChoices(SaveFileReadResult result) =>
        result.Game is null && result.Family is { } family ? family.GetUnrecordedGames() : [];
}

/// <summary>
/// Counts the species that became seen or caught since an earlier session last read a save.
/// </summary>
/// <param name="Seen">The number of species seen or caught now that weren't seen then.</param>
/// <param name="Caught">The number of species caught now that weren't caught then.</param>
public sealed record SessionProgressChange(int Seen, int Caught);
