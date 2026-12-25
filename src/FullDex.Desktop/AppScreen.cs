namespace FullDex.Desktop;

/// <summary>
/// Identifies the screen the navigation shows while a save is open.
/// </summary>
internal enum AppScreen
{
    /// <summary>
    /// The Pokédex screen: what the game has recorded, and each species' data.
    /// </summary>
    Pokedex,

    /// <summary>
    /// The Planner screen: the completion goals and the species they need.
    /// </summary>
    Planner,

    /// <summary>
    /// The Collection screen: what the player owns, how many, and where.
    /// </summary>
    Collection
}
