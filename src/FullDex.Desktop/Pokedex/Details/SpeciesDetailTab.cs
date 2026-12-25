namespace FullDex.Desktop;

/// <summary>
/// Identifies a tab of the species detail panel, in the order the tabs appear.
/// </summary>
/// <remarks>
/// A tab is shown only when it has data for the save's game and the selected species' state.
/// </remarks>
internal enum SpeciesDetailTab
{
    /// <summary>
    /// The Pokédex entry and the species' general reference data.
    /// </summary>
    Info,

    /// <summary>
    /// Base stats and type effectiveness.
    /// </summary>
    Stats,

    /// <summary>
    /// The moves the species learns in the save's game.
    /// </summary>
    Moves,

    /// <summary>
    /// The species' evolution chain.
    /// </summary>
    Evolution,

    /// <summary>
    /// The save's game locations where the species is found.
    /// </summary>
    Area,

    /// <summary>
    /// The forms the save records for the species, each seen or not seen.
    /// </summary>
    Forms
}
