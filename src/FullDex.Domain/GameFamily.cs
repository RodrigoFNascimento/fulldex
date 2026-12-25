namespace FullDex.Domain;

/// <summary>
/// Identifies a family of games that share a save layout and their per-game data, such as learnsets, locations, and the
/// region map.
/// </summary>
/// <remarks>
/// A family can have more than one regional Pokédex. <see cref="SaveGame"/> tells apart the games of a family when
/// the save records which game created it.
/// </remarks>
public enum GameFamily
{
    /// <summary>
    /// Pokémon Red and Blue.
    /// </summary>
    RedBlue,

    /// <summary>
    /// Pokémon Yellow.
    /// </summary>
    Yellow,

    /// <summary>
    /// Pokémon Gold and Silver.
    /// </summary>
    GoldSilver,

    /// <summary>
    /// Pokémon Crystal.
    /// </summary>
    Crystal,

    /// <summary>
    /// Pokémon FireRed and LeafGreen.
    /// </summary>
    FireRedLeafGreen,

    /// <summary>
    /// Pokémon Ruby, Sapphire, and Emerald.
    /// </summary>
    RubySapphireEmerald,

    /// <summary>
    /// Pokémon Diamond and Pearl.
    /// </summary>
    DiamondPearl,

    /// <summary>
    /// Pokémon Platinum.
    /// </summary>
    Platinum,

    /// <summary>
    /// Pokémon HeartGold and SoulSilver.
    /// </summary>
    HeartGoldSoulSilver,

    /// <summary>
    /// Pokémon Black and White.
    /// </summary>
    BlackWhite,

    /// <summary>
    /// Pokémon Black 2 and White 2.
    /// </summary>
    Black2White2,

    /// <summary>
    /// Pokémon X and Y.
    /// </summary>
    XY,

    /// <summary>
    /// Pokémon Omega Ruby and Alpha Sapphire.
    /// </summary>
    OmegaRubyAlphaSapphire,

    /// <summary>
    /// Pokémon Sun and Moon.
    /// </summary>
    SunMoon,

    /// <summary>
    /// Pokémon Ultra Sun and Ultra Moon.
    /// </summary>
    UltraSunUltraMoon
}

/// <summary>
/// Provides the regional Pokédexes of each game family.
/// </summary>
public static class GameFamilyPokedexes
{
    /// <summary>
    /// Gets the regional Pokédexes of a game family, in the order the games list them.
    /// </summary>
    /// <param name="family">The game family.</param>
    /// <returns>
    /// The regional Pokédexes of the family. Red, Blue, and Yellow have none, because their Kanto Pokédex numbers species
    /// like the national one; every other supported family has at least one.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the game family isn't supported.</exception>
    public static IReadOnlyList<RegionalPokedex> GetRegionalPokedexes(this GameFamily family) => family switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => [],
        GameFamily.GoldSilver or GameFamily.Crystal => [RegionalPokedex.OriginalJohto],
        GameFamily.FireRedLeafGreen => [RegionalPokedex.Kanto],
        GameFamily.RubySapphireEmerald => [RegionalPokedex.Hoenn],
        GameFamily.DiamondPearl => [RegionalPokedex.OriginalSinnoh],
        GameFamily.Platinum => [RegionalPokedex.ExtendedSinnoh],
        GameFamily.HeartGoldSoulSilver => [RegionalPokedex.UpdatedJohto],
        GameFamily.BlackWhite => [RegionalPokedex.OriginalUnova],
        GameFamily.Black2White2 => [RegionalPokedex.UpdatedUnova],
        GameFamily.XY => [RegionalPokedex.CentralKalos, RegionalPokedex.CoastalKalos, RegionalPokedex.MountainKalos],
        GameFamily.OmegaRubyAlphaSapphire => [RegionalPokedex.UpdatedHoenn],
        GameFamily.SunMoon =>
        [
            RegionalPokedex.OriginalAlola,
            RegionalPokedex.OriginalMelemele,
            RegionalPokedex.OriginalAkala,
            RegionalPokedex.OriginalUlaula,
            RegionalPokedex.OriginalPoni
        ],
        GameFamily.UltraSunUltraMoon =>
        [
            RegionalPokedex.UpdatedAlola,
            RegionalPokedex.UpdatedMelemele,
            RegionalPokedex.UpdatedAkala,
            RegionalPokedex.UpdatedUlaula,
            RegionalPokedex.UpdatedPoni
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, "The game family is not supported.")
    };
}
