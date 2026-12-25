namespace FullDex.Domain;

/// <summary>
/// Identifies the platform associated with a save file.
/// </summary>
public enum SaveFileKind
{
    /// <summary>
    /// Indicates that the save-file platform is unknown.
    /// </summary>
    Unknown,

    /// <summary>
    /// Indicates a Game Boy save file.
    /// </summary>
    GameBoy,

    /// <summary>
    /// Indicates a Game Boy Color save file.
    /// </summary>
    GameBoyColor,

    /// <summary>
    /// Indicates a Game Boy Advance save file.
    /// </summary>
    GameBoyAdvance,

    /// <summary>
    /// Indicates a Nintendo DS save file.
    /// </summary>
    NintendoDs,

    /// <summary>
    /// Indicates a Nintendo 3DS save file.
    /// </summary>
    Nintendo3ds
}
