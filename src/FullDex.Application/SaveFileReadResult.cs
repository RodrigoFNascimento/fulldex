using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Contains the platform and Pokédex progress parsed from a save file.
/// </summary>
/// <param name="Kind">The platform associated with the save file.</param>
/// <param name="Progress">The Pokédex progress parsed from the save file.</param>
public sealed record SaveFileReadResult(
    SaveFileKind Kind,
    PokedexProgress Progress);
