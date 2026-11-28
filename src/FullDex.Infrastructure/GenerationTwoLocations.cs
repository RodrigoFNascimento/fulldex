using PKHeX.Core;

namespace FullDex.Infrastructure;

/// <summary>
/// Gives the location of the Gold, Silver, and Crystal encounters whose PKHeX.Core location isn't where the game gives them.
/// </summary>
/// <remarks>
/// PKHeX.Core gives every Generation II in-game trade the location that the games record for a traded Pokémon, which
/// names no place, and puts the roaming legendary Pokémon on Route 29. In-game trades list the place of the trade,
/// following Serebii's Gold, Silver, and Crystal pages, and roaming Pokémon list Burned Tower, where the player first
/// meets them before they roam Johto. The numbers are PKHeX.Core's Generation II location numbers.
/// </remarks>
internal static class GenerationTwoLocations
{
    private const ushort VioletCity = 6;
    private const ushort GoldenrodCity = 16;
    private const ushort RouteThirtyFive = 18;
    private const ushort BurnedTower = 24;
    private const ushort OlivineCity = 27;
    private const ushort CianwoodCity = 33;
    private const ushort BlackthornCity = 41;
    private const ushort PewterCity = 51;
    private const ushort PowerPlant = 68;
    private const ushort RouteFourteen = 76;

    // Each traded species comes from one place. Kenya the Spearow is handed over in the Route 35 gate, and Kirk lends his
    // Shuckle in Cianwood City.
    private static readonly Dictionary<Species, ushort> Trades = new()
    {
        [Species.Spearow] = RouteThirtyFive,
        [Species.Machop] = GoldenrodCity,
        [Species.Rapidash] = PewterCity,
        [Species.Magneton] = PowerPlant,
        [Species.Dodrio] = BlackthornCity,
        [Species.Onix] = VioletCity,
        [Species.Voltorb] = OlivineCity,
        [Species.Rhydon] = BlackthornCity,
        [Species.Aerodactyl] = RouteFourteen,
        [Species.Xatu] = PewterCity,
        [Species.Shuckle] = CianwoodCity
    };

    /// <summary>
    /// Gets the location of a Generation II encounter whose PKHeX.Core location isn't where the game gives it.
    /// </summary>
    /// <param name="encounter">The encounter.</param>
    /// <returns>
    /// The location numbers, none for a trade whose place isn't known, or <see langword="null"/> when the PKHeX.Core
    /// location applies.
    /// </returns>
    public static IReadOnlyList<ushort>? Get(IEncounterable encounter) => encounter switch
    {
        EncounterTrade2 => Trades.TryGetValue((Species)encounter.Species, out var place) ? [place] : [],
        EncounterStatic2 { IsRoaming: true } => [BurnedTower],
        _ => null
    };
}
