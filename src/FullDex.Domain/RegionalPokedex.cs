namespace FullDex.Domain;

/// <summary>
/// Identifies a regional Pokédex, which numbers species in the order of its region.
/// </summary>
/// <remarks>
/// A regional Pokédex only numbers species. <see cref="GameFamily"/> identifies the games that use it.
/// </remarks>
public enum RegionalPokedex
{
    /// <summary>
    /// The Kanto Pokédex used by FireRed and LeafGreen.
    /// </summary>
    Kanto,

    /// <summary>
    /// The original Johto Pokédex used by Gold, Silver, and Crystal.
    /// </summary>
    OriginalJohto,

    /// <summary>
    /// The Hoenn Pokédex used by Ruby, Sapphire, and Emerald.
    /// </summary>
    Hoenn,

    /// <summary>
    /// The original Sinnoh Pokédex used by Diamond and Pearl.
    /// </summary>
    OriginalSinnoh,

    /// <summary>
    /// The extended Sinnoh Pokédex used by Platinum.
    /// </summary>
    ExtendedSinnoh,

    /// <summary>
    /// The updated Johto Pokédex used by HeartGold and SoulSilver.
    /// </summary>
    UpdatedJohto,

    /// <summary>
    /// The original Unova Pokédex used by Black and White.
    /// </summary>
    OriginalUnova,

    /// <summary>
    /// The updated Unova Pokédex used by Black 2 and White 2.
    /// </summary>
    UpdatedUnova,

    /// <summary>
    /// The Central Kalos Pokédex used by X and Y.
    /// </summary>
    CentralKalos,

    /// <summary>
    /// The Coastal Kalos Pokédex used by X and Y.
    /// </summary>
    CoastalKalos,

    /// <summary>
    /// The Mountain Kalos Pokédex used by X and Y.
    /// </summary>
    MountainKalos,

    /// <summary>
    /// The updated Hoenn Pokédex used by Omega Ruby and Alpha Sapphire.
    /// </summary>
    UpdatedHoenn,

    /// <summary>
    /// The Alola Pokédex used by Sun and Moon.
    /// </summary>
    OriginalAlola,

    /// <summary>
    /// The Melemele Pokédex used by Sun and Moon.
    /// </summary>
    OriginalMelemele,

    /// <summary>
    /// The Akala Pokédex used by Sun and Moon.
    /// </summary>
    OriginalAkala,

    /// <summary>
    /// The Ula'ula Pokédex used by Sun and Moon.
    /// </summary>
    OriginalUlaula,

    /// <summary>
    /// The Poni Pokédex used by Sun and Moon.
    /// </summary>
    OriginalPoni,

    /// <summary>
    /// The updated Alola Pokédex used by Ultra Sun and Ultra Moon.
    /// </summary>
    UpdatedAlola,

    /// <summary>
    /// The updated Melemele Pokédex used by Ultra Sun and Ultra Moon.
    /// </summary>
    UpdatedMelemele,

    /// <summary>
    /// The updated Akala Pokédex used by Ultra Sun and Ultra Moon.
    /// </summary>
    UpdatedAkala,

    /// <summary>
    /// The updated Ula'ula Pokédex used by Ultra Sun and Ultra Moon.
    /// </summary>
    UpdatedUlaula,

    /// <summary>
    /// The updated Poni Pokédex used by Ultra Sun and Ultra Moon.
    /// </summary>
    UpdatedPoni
}
