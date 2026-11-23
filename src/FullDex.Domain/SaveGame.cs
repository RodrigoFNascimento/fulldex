namespace FullDex.Domain;

/// <summary>
/// Identifies the single game that created a save, for the games whose saves tell them apart from the other games that
/// share their regional Pokédex.
/// </summary>
/// <remarks>
/// FireRed and LeafGreen, Ruby and Sapphire, Diamond and Pearl, and HeartGold and SoulSilver saves don't record which
/// game of the pair created them, so they have no value here.
/// </remarks>
public enum SaveGame
{
    /// <summary>Pokémon Emerald.</summary>
    Emerald,

    /// <summary>Pokémon Black.</summary>
    Black,

    /// <summary>Pokémon White.</summary>
    White,

    /// <summary>Pokémon Black 2.</summary>
    Black2,

    /// <summary>Pokémon White 2.</summary>
    White2,

    /// <summary>Pokémon X.</summary>
    X,

    /// <summary>Pokémon Y.</summary>
    Y,

    /// <summary>Pokémon Omega Ruby.</summary>
    OmegaRuby,

    /// <summary>Pokémon Alpha Sapphire.</summary>
    AlphaSapphire,

    /// <summary>Pokémon Sun.</summary>
    Sun,

    /// <summary>Pokémon Moon.</summary>
    Moon,

    /// <summary>Pokémon Ultra Sun.</summary>
    UltraSun,

    /// <summary>Pokémon Ultra Moon.</summary>
    UltraMoon
}
