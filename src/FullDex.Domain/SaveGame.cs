namespace FullDex.Domain;

/// <summary>
/// Identifies the single game that created a save, among the games of its <see cref="GameFamily"/>.
/// </summary>
/// <remarks>
/// Emerald, HeartGold and SoulSilver, Black and White, Black 2 and White 2, and the Nintendo 3DS saves record which game
/// created them. Red and Blue, Gold and Silver, Ruby and Sapphire, FireRed and LeafGreen, and Diamond and Pearl saves
/// don't, so the player chooses their game. Yellow, Crystal, and Platinum are the only games of their family, so they
/// have no value here.
/// </remarks>
public enum SaveGame
{
    /// <summary>
    /// Pokémon Emerald.
    /// </summary>
    Emerald,

    /// <summary>
    /// Pokémon Black.
    /// </summary>
    Black,

    /// <summary>
    /// Pokémon White.
    /// </summary>
    White,

    /// <summary>
    /// Pokémon Black 2.
    /// </summary>
    Black2,

    /// <summary>
    /// Pokémon White 2.
    /// </summary>
    White2,

    /// <summary>
    /// Pokémon X.
    /// </summary>
    X,

    /// <summary>
    /// Pokémon Y.
    /// </summary>
    Y,

    /// <summary>
    /// Pokémon Omega Ruby.
    /// </summary>
    OmegaRuby,

    /// <summary>
    /// Pokémon Alpha Sapphire.
    /// </summary>
    AlphaSapphire,

    /// <summary>
    /// Pokémon Sun.
    /// </summary>
    Sun,

    /// <summary>
    /// Pokémon Moon.
    /// </summary>
    Moon,

    /// <summary>
    /// Pokémon Ultra Sun.
    /// </summary>
    UltraSun,

    /// <summary>
    /// Pokémon Ultra Moon.
    /// </summary>
    UltraMoon,

    /// <summary>
    /// Pokémon Red.
    /// </summary>
    Red,

    /// <summary>
    /// Pokémon Blue.
    /// </summary>
    Blue,

    /// <summary>
    /// Pokémon Gold.
    /// </summary>
    Gold,

    /// <summary>
    /// Pokémon Silver.
    /// </summary>
    Silver,

    /// <summary>
    /// Pokémon Ruby.
    /// </summary>
    Ruby,

    /// <summary>
    /// Pokémon Sapphire.
    /// </summary>
    Sapphire,

    /// <summary>
    /// Pokémon FireRed.
    /// </summary>
    FireRed,

    /// <summary>
    /// Pokémon LeafGreen.
    /// </summary>
    LeafGreen,

    /// <summary>
    /// Pokémon Diamond.
    /// </summary>
    Diamond,

    /// <summary>
    /// Pokémon Pearl.
    /// </summary>
    Pearl,

    /// <summary>
    /// Pokémon HeartGold.
    /// </summary>
    HeartGold,

    /// <summary>
    /// Pokémon SoulSilver.
    /// </summary>
    SoulSilver
}

/// <summary>
/// Provides the games of each game family.
/// </summary>
public static class GameFamilyGames
{
    /// <summary>
    /// Gets the games of a family.
    /// </summary>
    /// <param name="family">The game family.</param>
    /// <returns>The games in release order, or an empty list for Yellow, Crystal, and Platinum, which are the only game of their family.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the game family isn't supported.</exception>
    public static IReadOnlyList<SaveGame> GetGames(this GameFamily family) => family switch
    {
        GameFamily.RedBlue => [SaveGame.Red, SaveGame.Blue],
        GameFamily.Yellow or GameFamily.Crystal or GameFamily.Platinum => [],
        GameFamily.GoldSilver => [SaveGame.Gold, SaveGame.Silver],
        GameFamily.FireRedLeafGreen => [SaveGame.FireRed, SaveGame.LeafGreen],
        GameFamily.RubySapphireEmerald => [SaveGame.Ruby, SaveGame.Sapphire, SaveGame.Emerald],
        GameFamily.DiamondPearl => [SaveGame.Diamond, SaveGame.Pearl],
        GameFamily.HeartGoldSoulSilver => [SaveGame.HeartGold, SaveGame.SoulSilver],
        GameFamily.BlackWhite => [SaveGame.Black, SaveGame.White],
        GameFamily.Black2White2 => [SaveGame.Black2, SaveGame.White2],
        GameFamily.XY => [SaveGame.X, SaveGame.Y],
        GameFamily.OmegaRubyAlphaSapphire => [SaveGame.OmegaRuby, SaveGame.AlphaSapphire],
        GameFamily.SunMoon => [SaveGame.Sun, SaveGame.Moon],
        GameFamily.UltraSunUltraMoon => [SaveGame.UltraSun, SaveGame.UltraMoon],
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, "The game family is not supported.")
    };

    /// <summary>
    /// Gets the generation of a family's games.
    /// </summary>
    /// <param name="family">The game family.</param>
    /// <returns>The generation, from 1 for Red, Blue, and Yellow.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the game family isn't supported.</exception>
    public static int GetGeneration(this GameFamily family) => family switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => 1,
        GameFamily.GoldSilver or GameFamily.Crystal => 2,
        GameFamily.FireRedLeafGreen or GameFamily.RubySapphireEmerald => 3,
        GameFamily.DiamondPearl or GameFamily.Platinum or GameFamily.HeartGoldSoulSilver => 4,
        GameFamily.BlackWhite or GameFamily.Black2White2 => 5,
        GameFamily.XY or GameFamily.OmegaRubyAlphaSapphire => 6,
        GameFamily.SunMoon or GameFamily.UltraSunUltraMoon => 7,
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, "The game family is not supported.")
    };

    /// <summary>
    /// Gets the games a save of the family may come from when it doesn't record which game created it.
    /// </summary>
    /// <param name="family">The game family.</param>
    /// <returns>
    /// The games the player chooses between, or an empty list when every save of the family records its game or the
    /// family has one game. Emerald saves are told apart, so a Ruby, Sapphire, or Emerald save that doesn't record its
    /// game is Ruby or Sapphire. HeartGold and SoulSilver saves record their game, but the player still chooses when the
    /// recorded value is neither game.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the game family isn't supported.</exception>
    public static IReadOnlyList<SaveGame> GetUnrecordedGames(this GameFamily family) => family switch
    {
        GameFamily.RedBlue or GameFamily.GoldSilver or GameFamily.FireRedLeafGreen or GameFamily.DiamondPearl or GameFamily.HeartGoldSoulSilver =>
            family.GetGames(),
        GameFamily.RubySapphireEmerald => [SaveGame.Ruby, SaveGame.Sapphire],
        GameFamily.Yellow or GameFamily.Crystal or GameFamily.Platinum or GameFamily.BlackWhite or GameFamily.Black2White2
            or GameFamily.XY or GameFamily.OmegaRubyAlphaSapphire or GameFamily.SunMoon or GameFamily.UltraSunUltraMoon => [],
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, "The game family is not supported.")
    };
}
