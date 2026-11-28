using System.Globalization;
using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Identifies a save between launches by its platform, game family, and trainer.
/// </summary>
/// <remarks>
/// The file path isn't part of the identity, because players move and rename their saves, and an emulator may keep
/// several copies. Two saves of one trainer in the same game family share an identity.
/// </remarks>
/// <param name="Kind">The platform of the save.</param>
/// <param name="Family">The family of the save's game, or <see langword="null"/> when it is not known.</param>
/// <param name="TrainerName">The trainer's name as the save records it.</param>
/// <param name="TrainerId">The trainer's full ID: the visible trainer ID in the low 16 bits and, from Generation III on, the secret ID in the high 16 bits.</param>
public sealed record SaveIdentity(SaveFileKind Kind, GameFamily? Family, string TrainerName, uint TrainerId)
{
    /// <summary>
    /// Gets a stable text key for the identity, used to store data about the save.
    /// </summary>
    public string Key => string.Join(
        '/',
        Kind.ToString(),
        Family?.ToString() ?? "Unknown",
        TrainerId.ToString(CultureInfo.InvariantCulture),
        TrainerName);
}

/// <summary>
/// Remembers the Pokédex progress of each save the last time it was read, so a later launch can show what changed.
/// </summary>
/// <remarks>
/// The history is a convenience, so implementations don't fail when storage is unavailable:
/// <see cref="Load"/> returns <see langword="null"/> and <see cref="Save"/> leaves the stored history unchanged.
/// </remarks>
public interface ISaveHistoryStore
{
    /// <summary>
    /// Loads the progress recorded the last time the save was read.
    /// </summary>
    /// <param name="identity">The save's identity.</param>
    /// <returns>The recorded progress, or <see langword="null"/> when the save hasn't been read before or the history can't be read.</returns>
    PokedexProgress? Load(SaveIdentity identity);

    /// <summary>
    /// Records the save's current progress.
    /// </summary>
    /// <param name="identity">The save's identity.</param>
    /// <param name="progress">The progress read from the save.</param>
    void Save(SaveIdentity identity, PokedexProgress progress);
}
