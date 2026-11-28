using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Contains the platform and Pokédex progress parsed from a save file.
/// </summary>
/// <param name="Kind">The platform associated with the save file.</param>
/// <param name="Progress">The Pokédex progress parsed from the save file.</param>
/// <param name="Family">The family of the save's game, or <see langword="null"/> when it is not known.</param>
/// <param name="Game">The single game that created the save, or <see langword="null"/> when the save doesn't tell it apart from the other games of its family.</param>
/// <param name="Identity">The trainer that identifies the save between launches, or <see langword="null"/> when the save doesn't record one.</param>
public sealed record SaveFileReadResult(
    SaveFileKind Kind,
    PokedexProgress Progress,
    GameFamily? Family = null,
    SaveGame? Game = null,
    SaveIdentity? Identity = null);
