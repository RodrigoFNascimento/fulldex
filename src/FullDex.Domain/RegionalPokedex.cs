namespace FullDex.Domain;

/// <summary>
/// Identifies a regional Pokédex, which numbers species in the order of its region.
/// </summary>
/// <remarks>
/// A regional Pokédex only numbers species. <see cref="GameFamily"/> identifies the games that use it.
/// </remarks>
public enum RegionalPokedex
{
    /// <summary>The Kanto Pokédex used by FireRed and LeafGreen.</summary>
    Kanto,

    /// <summary>The Hoenn Pokédex used by Ruby, Sapphire, and Emerald.</summary>
    Hoenn,

    /// <summary>The original Sinnoh Pokédex used by Diamond and Pearl.</summary>
    OriginalSinnoh,

    /// <summary>The extended Sinnoh Pokédex used by Platinum.</summary>
    ExtendedSinnoh,

    /// <summary>The updated Johto Pokédex used by HeartGold and SoulSilver.</summary>
    UpdatedJohto,

    /// <summary>The original Unova Pokédex used by Black and White.</summary>
    OriginalUnova,

    /// <summary>The updated Unova Pokédex used by Black 2 and White 2.</summary>
    UpdatedUnova,

    /// <summary>The Central Kalos Pokédex used by X and Y.</summary>
    CentralKalos,

    /// <summary>The Coastal Kalos Pokédex used by X and Y.</summary>
    CoastalKalos,

    /// <summary>The Mountain Kalos Pokédex used by X and Y.</summary>
    MountainKalos,

    /// <summary>The updated Hoenn Pokédex used by Omega Ruby and Alpha Sapphire.</summary>
    UpdatedHoenn
}
