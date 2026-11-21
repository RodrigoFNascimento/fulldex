using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Infrastructure;

/// <summary>
/// Builds the schematic region maps drawn for FullDex.
/// </summary>
/// <remarks>
/// The layouts are subway-style diagrams drawn in FullDex's own style. They show the towns and the places that have
/// encounters, with the lines that connect them, and leave out places without encounters. They have no names; the
/// Area tab lists them.
/// </remarks>
internal static class SchematicRegionMaps
{
    /// <summary>
    /// Creates the map of a region.
    /// </summary>
    /// <param name="game">The regional Pokédex of the save's game.</param>
    /// <returns>The map, or <see langword="null"/> when FullDex has no map of the region.</returns>
    public static RegionMap? Create(RegionalPokedex game) => game switch
    {
        RegionalPokedex.UpdatedUnova => CreateUpdatedUnova(),
        _ => null
    };

    private static RegionMap CreateUpdatedUnova()
    {
        var map = new Builder();

        // Positions and connections follow the layout of the in-game town map, where most areas stand apart from the
        // lines. Nature Preserve, reached only by plane, and Hidden Grottos aren't on it, so they appear only in the
        // Area tab's list.

        // South-west: Aspertia, Floccesy, and Virbank.
        map.Line([124], (62, 765), (62, 655), (155, 632));            // Route 19
        map.Line([125], (155, 632), (340, 632));                      // Route 20
        map.Area([130], 197, 588);                                    // Floccesy Ranch
        map.Area([131], 313, 688);                                    // Virbank Complex

        // Castelia and the desert.
        map.Line([17], (650, 650), (652, 457));                       // Route 4
        map.Line([34], (652, 518), (568, 520));                       // Desert Resort
        map.Area([35], 568, 520);                                     // Relic Castle
        map.Passage([136], (378, 515), (518, 590), (650, 650));       // Relic Passage
        map.Area([136], 518, 590);
        map.Passage([129], (650, 650), (772, 714));                   // Castelia Sewers
        map.Area([129], 772, 714);

        // West: Driftveil up to Mistralton and Icirrus.
        map.Line([65], (362, 457), (555, 457));                       // Driftveil Drawbridge
        map.Line([18], (555, 457), (652, 457));                       // Route 5
        map.Line([19], (193, 335), (362, 457));                       // Route 6
        map.Area([37], 200, 398);                                     // Chargestone Cave
        map.Area([54, 74], 313, 353);                                 // Mistralton Cave and its Guidance Chamber
        map.Line([20], (193, 335), (362, 213));                       // Route 7
        map.Area([56], 262, 248);                                     // Celestial Tower
        map.Area([39], 323, 153);                                     // Dragonspiral Tower
        map.Passage([38], (362, 213), (355, 300));                    // Twist Mountain
        map.Area([38], 353, 273);
        map.Passage([137, 149, 150, 151, 152], (355, 300), (362, 457)); // Clay Tunnel and the ruins inside it
        map.Area([137, 149, 150, 151, 152], 357, 383);

        // North: Icirrus across Opelucid to Lacunosa.
        map.Line([21], (362, 213), (470, 213));                       // Route 8
        map.Area([57], 433, 180);                                     // Moor of Icirrus
        map.Connector((470, 213), (555, 213));                        // Tubeline Bridge
        map.Line([22], (555, 213), (652, 213));                       // Route 9
        map.Line([24], (652, 213), (750, 213));                       // Route 11
        map.Line([67], (750, 213), (835, 213));                       // Village Bridge
        map.Line([25], (835, 213), (940, 213));                       // Route 12

        // North-east: the Pokémon League down to Humilau and Undella.
        map.Line([134, 40], (912, 77), (843, 75));                    // Victory Road
        map.Area([134, 40], 912, 77);
        map.Line([128], (970, 180), (970, 77), (912, 77));            // Route 23
        map.Line([127], (1165, 177), (970, 180));                     // Route 22
        map.Area([61], 1033, 180);                                    // Giant Chasm
        map.Line([126], (1165, 177), (1168, 265));                    // Route 21
        map.Area([141], 1168, 265);                                   // Seaside Cave
        map.Line([71], (1168, 265), (1113, 333));                     // Undella Bay
        map.Line([26], (940, 213), (1113, 333));                      // Route 13
        map.Line([132], (1113, 333), (928, 333));                     // Reversal Mountain
        map.Area([132], 1022, 335);
        map.Area([133], 983, 295);                                    // Strange House

        // Middle: Nimbasa east to White Forest and Undella.
        map.Line([29], (652, 457), (750, 457));                       // Route 16
        map.Area([72], 722, 420);                                     // Lostlorn Forest
        map.Line([68], (750, 457), (830, 457));                       // Marvelous Bridge
        map.Line([28], (830, 457), (940, 457));                       // Route 15
        map.Line([27], (940, 457), (1113, 333));                      // Route 14
        map.Area([70], 978, 383);                                     // Abundant Shrine

        // South-east: Skyarrow Bridge to Nuvema.
        map.Connector((650, 650), (900, 600));                        // Skyarrow Bridge
        map.Line([33], (900, 600), (1007, 590));                      // Pinwheel Forest
        map.Area([33], 962, 625);
        map.Line([16], (1007, 590), (1133, 590));                     // Route 3
        map.Area([53], 1068, 548);                                    // Wellspring Cave
        map.Area([32], 1188, 590);                                    // Dreamyard
        map.Line([15], (1133, 590), (1155, 688));                     // Route 2
        map.Line([14], (1155, 688), (1155, 782));                     // Route 1
        map.Line([30], (1155, 790), (1060, 790));                     // Route 17
        map.Area([63], 1062, 752);                                    // P2 Laboratory
        map.Line([31], (1060, 790), (1005, 790));                     // Route 18

        // Towns last, so they draw over the lines.
        map.Town([117], 62, 765);                                     // Aspertia City
        map.Town([122], 155, 632);                                    // Floccesy Town
        map.Town([118], 340, 632);                                    // Virbank City
        map.Town([8], 650, 650);                                      // Castelia City
        map.Town([9], 652, 457);                                      // Nimbasa City
        map.Town([10], 362, 457);                                     // Driftveil City
        map.Town([11], 193, 335);                                     // Mistralton City
        map.Town([12], 362, 213);                                     // Icirrus City
        map.Town([13], 652, 213);                                     // Opelucid City
        map.Town([41], 940, 213);                                     // Lacunosa Town
        map.Town([44], 843, 75);                                      // Pokémon League
        map.Town([119], 1165, 177);                                   // Humilau City
        map.Town([42], 1113, 333);                                    // Undella Town
        map.Town([123], 928, 333);                                    // Lentimas Town
        map.Town([51, 50], 940, 457);                                 // White Forest, Black City in Black 2
        map.Town([7], 1007, 590);                                     // Nacrene City
        map.Town([6], 1133, 590);                                     // Striaton City
        map.Town([5], 1155, 688);                                     // Accumula Town
        map.Town([4], 1155, 782);                                     // Nuvema Town

        return map.Build(1275, 835);
    }

    private sealed class Builder
    {
        private readonly List<RegionMapLine> lines = [];
        private readonly List<RegionMapStop> stops = [];

        public void Line(int[] locationIds, params (double X, double Y)[] points) => Add(locationIds, points, isPassage: false);

        public void Passage(int[] locationIds, params (double X, double Y)[] points) => Add(locationIds, points, isPassage: true);

        public void Connector(params (double X, double Y)[] points) => Add([], points, isPassage: false);

        public void Area(int[] locationIds, double x, double y) => stops.Add(new RegionMapStop(locationIds, new MapPoint(x, y), false));

        public void Town(int[] locationIds, double x, double y) => stops.Add(new RegionMapStop(locationIds, new MapPoint(x, y), true));

        public RegionMap Build(double width, double height) => new(width, height, lines.ToArray(), stops.ToArray());

        private void Add(int[] locationIds, (double X, double Y)[] points, bool isPassage) =>
            lines.Add(new RegionMapLine(locationIds, points.Select(point => new MapPoint(point.X, point.Y)).ToArray(), isPassage));
    }
}
