using PKHeX.Core;

namespace FullDex.Infrastructure;

/// <summary>
/// Gives the location of the Red, Blue, and Yellow gifts, one-time encounters, and in-game trades.
/// </summary>
/// <remarks>
/// PKHeX.Core gives these encounters no location, because the Generation I games don't record where a Pokémon was
/// caught. The numbers are the FireRed and LeafGreen location numbers that PKHeX.Core also uses for the Generation I
/// wild encounters, and the places follow the Serebii pages of Red, Blue, and Yellow. A fossil lists Cinnabar Island,
/// where the lab revives it, and a Celadon Game Corner prize lists Celadon City. PKHeX.Core has no Yellow encounter for
/// the Bulbasaur, Charmander, and Squirtle that Yellow gives as gifts, so their starter place applies to Red and Blue
/// only.
/// </remarks>
internal static class GenerationOneLocations
{
    private const ushort PalletTown = 88;
    private const ushort CeruleanCity = 91;
    private const ushort VermilionCity = 93;
    private const ushort CeladonCity = 94;
    private const ushort CinnabarIsland = 96;
    private const ushort SaffronCity = 98;
    private const ushort RouteFourPokemonCenter = 99;
    private const ushort RouteTwo = 102;
    private const ushort RouteFive = 105;
    private const ushort RouteEleven = 111;
    private const ushort RouteTwelve = 112;
    private const ushort RouteSixteen = 116;
    private const ushort RouteEighteen = 118;
    private const ushort VictoryRoad = 132;
    private const ushort SilphCo = 134;
    private const ushort SeafoamIslands = 139;
    private const ushort CeruleanCave = 141;
    private const ushort PowerPlant = 142;

    private static readonly Dictionary<Species, ushort[]> OneTimeEncounters = new()
    {
        [Species.Bulbasaur] = [PalletTown],
        [Species.Charmander] = [PalletTown],
        [Species.Squirtle] = [PalletTown],
        [Species.Nidorina] = [CeladonCity],
        [Species.Nidorino] = [CeladonCity],
        [Species.Clefairy] = [CeladonCity],
        [Species.Clefable] = [CeladonCity],
        [Species.Vulpix] = [CeladonCity],
        [Species.Wigglytuff] = [CeladonCity],
        [Species.Abra] = [CeladonCity],
        [Species.Voltorb] = [PowerPlant],
        [Species.Electrode] = [PowerPlant],
        [Species.Hitmonlee] = [SaffronCity],
        [Species.Hitmonchan] = [SaffronCity],
        [Species.Horsea] = [CeladonCity],
        [Species.Scyther] = [CeladonCity],
        [Species.Pinsir] = [CeladonCity],
        [Species.Magikarp] = [RouteFourPokemonCenter],
        [Species.Lapras] = [SilphCo],
        [Species.Eevee] = [CeladonCity],
        [Species.Porygon] = [CeladonCity],
        [Species.Omanyte] = [CinnabarIsland],
        [Species.Kabuto] = [CinnabarIsland],
        [Species.Aerodactyl] = [CinnabarIsland],
        [Species.Snorlax] = [RouteTwelve, RouteSixteen],
        [Species.Articuno] = [SeafoamIslands],
        [Species.Zapdos] = [PowerPlant],
        [Species.Moltres] = [VictoryRoad],
        [Species.Dratini] = [CeladonCity],
        [Species.Dragonair] = [CeladonCity],
        [Species.Mewtwo] = [CeruleanCave]
    };

    private static readonly Dictionary<Species, ushort[]> RedBlueTrades = new()
    {
        [Species.MrMime] = [RouteTwo],
        [Species.NidoranF] = [RouteFive],
        [Species.NidoranM] = [RouteFive],
        [Species.Nidorina] = [RouteEleven],
        [Species.Lickitung] = [RouteEighteen],
        [Species.Jynx] = [CeruleanCity],
        [Species.Farfetchd] = [VermilionCity],
        [Species.Seel] = [CinnabarIsland],
        [Species.Electrode] = [CinnabarIsland],
        [Species.Tangela] = [CinnabarIsland]
    };

    private static readonly Dictionary<Species, ushort[]> YellowTrades = new()
    {
        [Species.MrMime] = [RouteTwo],
        [Species.Machoke] = [RouteFive],
        [Species.Dugtrio] = [RouteEleven],
        [Species.Parasect] = [RouteEighteen],
        [Species.Rhydon] = [CinnabarIsland],
        [Species.Dewgong] = [CinnabarIsland],
        [Species.Muk] = [CinnabarIsland]
    };

    /// <summary>
    /// Gets the locations of a Generation I encounter that PKHeX.Core gives no location.
    /// </summary>
    /// <param name="encounter">The gift, one-time encounter, or in-game trade.</param>
    /// <param name="version">The game the encounter is listed for.</param>
    /// <returns>The FireRed and LeafGreen location numbers of the places, or none when the place isn't known.</returns>
    public static IReadOnlyList<ushort> Get(IEncounterable encounter, GameVersion version)
    {
        var species = (Species)encounter.Species;
        var isYellow = version == GameVersion.YW;
        return encounter switch
        {
            EncounterStatic1 { IsStarterPikachu: true } => [PalletTown],
            EncounterStatic1 when OneTimeEncounters.TryGetValue(species, out var places) => places,
            EncounterTrade1 when (isYellow ? YellowTrades : RedBlueTrades).TryGetValue(species, out var trade) => trade,
            _ => []
        };
    }
}
