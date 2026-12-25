namespace FullDex.Domain;

/// <summary>
/// Identifies whether a move deals physical or special damage, or no direct damage.
/// </summary>
public enum MoveCategory
{
    /// <summary>
    /// A move that uses Attack and Defense.
    /// </summary>
    Physical,

    /// <summary>
    /// A move that uses Special Attack and Special Defense.
    /// </summary>
    Special,

    /// <summary>
    /// A move that deals no direct damage.
    /// </summary>
    Status
}

/// <summary>
/// Applies the move category rules of each generation.
/// </summary>
public static class MoveCategoryRules
{
    /// <summary>
    /// Gets the category a move has in the save's game.
    /// </summary>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="damageClass">The move's own category, as Generation IV and later games define it.</param>
    /// <param name="type">The move's type in the save's generation, or <see langword="null"/> for a move without one, such as Curse before Generation V.</param>
    /// <returns>
    /// The category. Generation I to III games set the category of a damaging move by its type, so Fire moves are special
    /// and Fighting moves are physical. Later games use each move's own category.
    /// </returns>
    public static MoveCategory ForGame(GameFamily game, MoveCategory damageClass, PokemonType? type)
    {
        if (damageClass == MoveCategory.Status
            || game is not (GameFamily.RedBlue
                or GameFamily.Yellow
                or GameFamily.GoldSilver
                or GameFamily.Crystal
                or GameFamily.FireRedLeafGreen
                or GameFamily.RubySapphireEmerald)
            || type is null)
        {
            return damageClass;
        }

        return type is PokemonType.Fire
            or PokemonType.Water
            or PokemonType.Grass
            or PokemonType.Electric
            or PokemonType.Psychic
            or PokemonType.Ice
            or PokemonType.Dragon
            or PokemonType.Dark
                ? MoveCategory.Special
                : MoveCategory.Physical;
    }
}
