using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Describes how likely an encounter is in an area, and when it happens.
/// </summary>
/// <param name="MinPercent">The lowest chance, in percent, among the shown games and the parts of the area.</param>
/// <param name="MaxPercent">The highest chance, in percent, among the shown games and the parts of the area.</param>
/// <param name="Conditions">
/// The conditions under which the chance applies, in <see cref="EncounterCondition"/> order, or an empty list when it
/// always applies.
/// </param>
public sealed record EncounterChance(int MinPercent, int MaxPercent, IReadOnlyList<EncounterCondition> Conditions)
{
    /// <inheritdoc />
    public bool Equals(EncounterChance? other) =>
        other is not null
        && MinPercent == other.MinPercent
        && MaxPercent == other.MaxPercent
        && Conditions.SequenceEqual(other.Conditions);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(MinPercent, MaxPercent, Conditions.Count);
}

/// <summary>
/// Identifies a condition that an encounter chance depends on.
/// </summary>
public enum EncounterCondition
{
    /// <summary>
    /// In the morning.
    /// </summary>
    Morning,

    /// <summary>
    /// During the day.
    /// </summary>
    Day,

    /// <summary>
    /// At night.
    /// </summary>
    Night,

    /// <summary>
    /// In spring.
    /// </summary>
    Spring,

    /// <summary>
    /// In summer.
    /// </summary>
    Summer,

    /// <summary>
    /// In autumn.
    /// </summary>
    Autumn,

    /// <summary>
    /// In winter.
    /// </summary>
    Winter,

    /// <summary>
    /// During a swarm or mass outbreak.
    /// </summary>
    Swarm,

    /// <summary>
    /// With the Poké Radar.
    /// </summary>
    PokeRadar,

    /// <summary>
    /// With Pokémon Ruby in the Nintendo DS's Game Boy Advance slot.
    /// </summary>
    RubyInserted,

    /// <summary>
    /// With Pokémon Sapphire in the Nintendo DS's Game Boy Advance slot.
    /// </summary>
    SapphireInserted,

    /// <summary>
    /// With Pokémon Emerald in the Nintendo DS's Game Boy Advance slot.
    /// </summary>
    EmeraldInserted,

    /// <summary>
    /// With Pokémon FireRed in the Nintendo DS's Game Boy Advance slot.
    /// </summary>
    FireRedInserted,

    /// <summary>
    /// With Pokémon LeafGreen in the Nintendo DS's Game Boy Advance slot.
    /// </summary>
    LeafGreenInserted,

    /// <summary>
    /// With the Hoenn Sound playing on the Pokégear radio.
    /// </summary>
    HoennSound,

    /// <summary>
    /// With the Sinnoh Sound playing on the Pokégear radio.
    /// </summary>
    SinnohSound,

    /// <summary>
    /// In dark grass.
    /// </summary>
    DarkGrass,

    /// <summary>
    /// In shaking grass.
    /// </summary>
    ShakingGrass,

    /// <summary>
    /// In a dust cloud.
    /// </summary>
    DustCloud,

    /// <summary>
    /// In the shadow of a flying Pokémon on a bridge.
    /// </summary>
    BridgeShadow,

    /// <summary>
    /// In rippling water.
    /// </summary>
    RipplingWater,

    /// <summary>
    /// In yellow flowers.
    /// </summary>
    YellowFlowers,

    /// <summary>
    /// In purple flowers.
    /// </summary>
    PurpleFlowers,

    /// <summary>
    /// In red flowers.
    /// </summary>
    RedFlowers,

    /// <summary>
    /// In rough terrain.
    /// </summary>
    RoughTerrain,

    /// <summary>
    /// Walking in grass, caves, sand, or other wild areas, as one of the Generation VII wild tables.
    /// </summary>
    Walking,

    /// <summary>
    /// Surfing, as one of the Generation VII wild tables.
    /// </summary>
    Surfing,

    /// <summary>
    /// Fishing, as one of the Generation VII wild tables.
    /// </summary>
    Fishing,

    /// <summary>
    /// Fishing at a bubbling spot, as one of the Generation VII wild tables.
    /// </summary>
    BubblingSpot
}

/// <summary>
/// Provides how likely a species' encounters are in the save's game, and when they happen.
/// </summary>
public interface IEncounterChanceProvider
{
    /// <summary>
    /// Gets the encounter chances of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that game's encounters.</param>
    /// <param name="saveGame">
    /// The single game that created the save, which limits the chances to that game, or <see langword="null"/> for every
    /// game of the family.
    /// </param>
    /// <param name="form">The regional form the save's game uses for the species, whose encounters are wanted, or <see langword="null"/> for the regular form.</param>
    /// <param name="cancellationToken">The token used to cancel the request.</param>
    /// <returns>
    /// The chances of each area and encounter method, keyed like <see cref="SpeciesLocation.LocationId"/> and
    /// <see cref="SpeciesLocation.Method"/>. An area or method without known chances is missing.
    /// </returns>
    /// <exception cref="EncounterChanceUnavailableException">Thrown when the data cannot be retrieved or is invalid.</exception>
    ValueTask<IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>> GetChancesAsync(
        int speciesId,
        GameFamily game,
        SaveGame? saveGame,
        RegionalForm? form = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Indicates that the encounter chances of a species could not be retrieved or failed validation.
/// </summary>
public sealed class EncounterChanceUnavailableException : Exception
{
    /// <summary>
    /// Initializes the exception with a message.
    /// </summary>
    /// <param name="message">The failure message.</param>
    public EncounterChanceUnavailableException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes the exception with a message and the exception that caused it.
    /// </summary>
    /// <param name="message">The failure message.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public EncounterChanceUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
