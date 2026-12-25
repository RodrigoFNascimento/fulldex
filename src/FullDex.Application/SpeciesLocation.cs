using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Describes one way to find a species in an area of the save's game.
/// </summary>
/// <param name="AreaName">The localized area name, for example "Viridian Forest".</param>
/// <param name="Method">How the species is found there.</param>
/// <param name="LevelMin">The lowest level it's found at.</param>
/// <param name="LevelMax">The highest level it's found at.</param>
/// <param name="VersionNames">
/// The localized names of the games that have this encounter, or an empty list when every game that shares the save's
/// regional Pokédex has it.
/// </param>
/// <param name="LocationId">The game's location number of the area, which differs between generations.</param>
/// <param name="Games">
/// The games that have this encounter, or <see langword="null"/> for every game the locations were read for. It lists
/// the same games as <paramref name="VersionNames"/>.
/// </param>
public sealed record SpeciesLocation(
    string AreaName,
    EncounterMethod Method,
    int LevelMin,
    int LevelMax,
    IReadOnlyList<string> VersionNames,
    int LocationId,
    IReadOnlyList<SaveGame>? Games = null)
{
    /// <summary>
    /// Gets the games that have this encounter, or an empty list for every game the locations were read for.
    /// </summary>
    public IReadOnlyList<SaveGame> Games { get; init; } = Games ?? [];

    /// <summary>
    /// Returns a value indicating whether a game has this encounter.
    /// </summary>
    /// <param name="game">The game, or <see langword="null"/> for any game the locations were read for.</param>
    /// <returns><see langword="true"/> when the encounter isn't limited to other games.</returns>
    public bool IsIn(SaveGame? game) => game is not { } single || Games.Count == 0 || Games.Contains(single);

    /// <inheritdoc />
    public bool Equals(SpeciesLocation? other) =>
        other is not null
        && LocationId == other.LocationId
        && AreaName == other.AreaName
        && Method == other.Method
        && LevelMin == other.LevelMin
        && LevelMax == other.LevelMax
        && VersionNames.SequenceEqual(other.VersionNames)
        && Games.SequenceEqual(other.Games);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(AreaName, Method, LevelMin, LevelMax);
}

/// <summary>
/// Identifies how a species is found in an area.
/// </summary>
public enum EncounterMethod
{
    /// <summary>
    /// Walking in grass, caves, or other wild areas.
    /// </summary>
    Walking,

    /// <summary>
    /// Surfing on water.
    /// </summary>
    Surfing,

    /// <summary>
    /// Fishing with the Old Rod.
    /// </summary>
    OldRod,

    /// <summary>
    /// Fishing with the Good Rod.
    /// </summary>
    GoodRod,

    /// <summary>
    /// Fishing with the Super Rod.
    /// </summary>
    SuperRod,

    /// <summary>
    /// Smashing rocks with Rock Smash.
    /// </summary>
    RockSmash,

    /// <summary>
    /// Using Headbutt on trees.
    /// </summary>
    Headbutt,

    /// <summary>
    /// A swarm or mass outbreak.
    /// </summary>
    Swarm,

    /// <summary>
    /// Slathering Honey on a tree.
    /// </summary>
    HoneyTree,

    /// <summary>
    /// The Bug-Catching Contest.
    /// </summary>
    BugContest,

    /// <summary>
    /// A Hidden Grotto.
    /// </summary>
    HiddenGrotto,

    /// <summary>
    /// A horde of five wild Pokémon at once.
    /// </summary>
    Horde,

    /// <summary>
    /// A hidden Pokémon that only the DexNav finds.
    /// </summary>
    DexNav,

    /// <summary>
    /// An ambush by a Pokémon that drops from a tree or cave ceiling, or leaps out of a bush, a rock, or the sky.
    /// </summary>
    Ambush,

    /// <summary>
    /// A Generation VII wild encounter while walking, surfing, or fishing. The tables PKHeX.Core bundles for these games
    /// don't tell those apart.
    /// </summary>
    Wild,

    /// <summary>
    /// An ally that a wild Pokémon calls for help in an SOS battle.
    /// </summary>
    Sos,

    /// <summary>
    /// A Pokémon the Island Scan reveals on one day of the week.
    /// </summary>
    IslandScan,

    /// <summary>
    /// A Pokémon met in Ultra Space, through an Ultra Wormhole.
    /// </summary>
    UltraWormhole,

    /// <summary>
    /// A gift or a one-time encounter, such as a legendary Pokémon.
    /// </summary>
    Special,

    /// <summary>
    /// A one-time encounter at a place that only an event item opens, such as Lugia at Navel Rock, which the Mystery
    /// Gift ticket of an event gave.
    /// </summary>
    EventItem,

    /// <summary>
    /// An in-game trade.
    /// </summary>
    Trade
}
