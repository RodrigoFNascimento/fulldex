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
    /// <param name="game">The family of the save's game.</param>
    /// <returns>The map, or <see langword="null"/> when FullDex has no map of the region.</returns>
    public static RegionMap? Create(GameFamily game) => game switch
    {
        GameFamily.RedBlue or GameFamily.Yellow => CreateKanto(),
        GameFamily.GoldSilver or GameFamily.Crystal => CreateGameBoyJohtoAndKanto(),
        GameFamily.FireRedLeafGreen => CreateKantoAndSeviiIslands(),
        GameFamily.RubySapphireEmerald => CreateHoenn(),
        GameFamily.DiamondPearl => CreateSinnoh(isPlatinum: false),
        GameFamily.Platinum => CreateSinnoh(isPlatinum: true),
        GameFamily.HeartGoldSoulSilver => CreateJohtoAndKanto(),
        GameFamily.BlackWhite => CreateOriginalUnova(),
        GameFamily.Black2White2 => CreateUpdatedUnova(),
        GameFamily.XY => CreateKalos(),
        GameFamily.OmegaRubyAlphaSapphire => CreateUpdatedHoenn(),
        GameFamily.SunMoon => CreateAlola(isUltra: false),
        GameFamily.UltraSunUltraMoon => CreateAlola(isUltra: true),
        _ => null
    };

    private static RegionMap CreateSinnoh(bool isPlatinum)
    {
        var map = new Builder();

        // Positions and connections follow the Platinum town map, 96 to the left of the screenshot's edge, which is
        // empty. Diamond and Pearl share the layout; Platinum adds Flower Paradise, Newmoon Island, Distortion World,
        // and the three ruins of the legendary golems, which are drawn only for Platinum. Pal Park, Fullmoon Island,
        // and the lakefronts and paths without encounters are left out or drawn as connectors.
        int[] Platinum(int[] common, params int[] platinumOnly) => isPlatinum ? [.. common, .. platinumOnly] : common;

        // South-west: Twinleaf and Sandgem, up to Jubilife, and the sea routes down to Pal Park.
        map.Line([16], (134, 787), (134, 750), (204, 750));          // Route 201
        map.Connector((134, 750), (89, 750));                         // Verity Lakefront
        map.Area([76], 89, 750);                                      // Lake Verity
        map.Line([17], (204, 750), (204, 648));                       // Route 202
        map.Line([34], (204, 750), (204, 822));                       // Route 219
        map.Line([35], (204, 822), (276, 822));                       // Route 220
        map.Line([36], (276, 822), (349, 822));                       // Route 221, to Pal Park
        map.Line([33], (62, 648), (204, 648));                        // Route 218
        map.Area(Platinum([69], 123), 134, 355);                      // Iron Island, with Iron Ruins in Platinum
        if (isPlatinum)
        {
            map.Area([79], 169, 105);                                 // Newmoon Island
        }

        // West: Jubilife east to Oreburgh, and north through Floaroma and Eterna Forest to Eterna.
        map.Line([18], (204, 648), (276, 648));                       // Route 203
        map.Line([59], (276, 648), (349, 648));                       // Oreburgh Gate
        map.Area([59], 304, 648);
        map.Line([19], (204, 648), (204, 525));                       // Route 204
        map.Area([57], 204, 600);                                     // Ravaged Path
        map.Line([20], (204, 525), (204, 392));                       // Route 205, north of Floaroma
        map.Line([20], (204, 525), (276, 525));                       // Route 205, east to Valley Windworks
        map.Area([47], 276, 525);                                     // Valley Windworks
        map.Area([49], 172, 470);                                     // Fuego Ironworks
        map.Line([48], (204, 392), (284, 392));                       // Eterna Forest
        map.Area([48], 257, 392);
        map.Area([70], 257, 420);                                     // Old Chateau
        map.Line([20], (284, 392), (349, 392));                       // Route 205, to Eterna

        // Middle: Eterna down Cycling Road to Oreburgh, Mt. Coronet, and Hearthome.
        map.Line([21], (349, 392), (349, 595));                       // Route 206
        map.Area([65], 324, 484);                                     // Wayward Cave
        map.Line([22], (349, 648), (349, 595), (456, 595));           // Route 207
        map.Line([50, 51], (456, 250), (456, 595));                   // Mt. Coronet, with Spear Pillar
        map.Area([50, 51], 456, 500);
        map.Line([23], (456, 595), (534, 595));                       // Route 208
        map.Line([26], (349, 392), (529, 392));                       // Route 211, across Mt. Coronet

        // North: Mt. Coronet up to Snowpoint.
        map.Line([31], (456, 250), (349, 250));                       // Route 216
        map.Line(Platinum([32], 124), (349, 250), (349, 52));         // Route 217, with Iceberg Ruins in Platinum
        map.Line([74], (349, 52), (421, 52));                         // Acuity Lakefront
        map.Area([78, 89], 369, 52);                                  // Lake Acuity and its cavern

        // Middle-east: Celestic to Solaceon and Veilstone, and back to Hearthome.
        map.Line([25], (529, 392), (644, 392), (644, 537));           // Route 210
        map.Line([30], (644, 470), (809, 470));                       // Route 215
        map.Line([24], (534, 595), (644, 595), (644, 537));           // Route 209

        // South-east: Hearthome down to Pastoria, Lake Valor, and Sunyshore.
        map.Line([27], (534, 595), (534, 745), (689, 745));           // Route 212
        map.Area([68], 504, 650);                                     // Trophy Garden
        map.Line([28], (689, 745), (809, 745));                       // Route 213
        map.Line([73], (809, 745), (809, 668));                       // Valor Lakefront
        map.Area([77, 88], 779, 645);                                 // Lake Valor and its cavern
        map.Line([29], (809, 668), (809, 470));                       // Route 214
        map.Area([66, 67], 782, 545);                                 // Ruin Maniac Cave and Maniac Tunnel
        map.Connector((809, 580), (864, 580));                        // Spring Path
        map.Area([61], 864, 580);                                     // Sendoff Spring
        map.Area(Platinum([62], 117), 892, 560);                      // Turnback Cave, with Distortion World in Platinum
        map.Line([37], (809, 668), (959, 668));                       // Route 222

        // East: Sunyshore up to the Pokémon League, and on to Route 224.
        map.Line([38], (959, 668), (959, 463));                       // Route 223
        map.Line([54], (959, 463), (959, 427));                       // Victory Road
        map.Area([54], 959, 463);
        map.Line([39], (959, 427), (1031, 427), (1031, 300));         // Route 224
        if (isPlatinum)
        {
            map.Connector((1031, 300), (1031, 40));                   // Seabreak Path
            map.Area([63], 1031, 40);                                 // Flower Paradise
        }

        // North-east: the Battle Zone.
        map.Line([40], (739, 285), (739, 177));                       // Route 225
        map.Line([41], (739, 177), (889, 177));                       // Route 226
        map.Line([42], (849, 177), (849, 73));                        // Route 227
        map.Area([84], 849, 73);                                      // Stark Mountain
        map.Line(Platinum([43], 125), (889, 177), (889, 285));        // Route 228, with Rock Peak Ruins in Platinum
        map.Line([45], (739, 285), (889, 285));                       // Route 230
        map.Line([44], (889, 285), (924, 285), (924, 320));           // Route 229

        // Towns last, so they draw over the lines.
        map.Town([1], 134, 787);                                      // Twinleaf Town
        map.Town([2], 204, 750);                                      // Sandgem Town
        map.Town([6], 204, 648);                                      // Jubilife City
        map.Town([7], 62, 648);                                       // Canalave City
        map.Town([8, 94], 349, 648);                                  // Oreburgh City, with the Mining Museum's fossils
        map.Town([3], 204, 525);                                      // Floaroma Town
        map.Town([9], 349, 392);                                      // Eterna City
        map.Town([5], 529, 392);                                      // Celestic Town
        map.Town([14], 421, 52);                                      // Snowpoint City
        map.Town([4], 644, 537);                                      // Solaceon Town
        map.Town([12], 809, 470);                                     // Veilstone City
        map.Town([10], 534, 595);                                     // Hearthome City
        map.Town([11], 689, 745);                                     // Pastoria City
        map.Town([13], 959, 668);                                     // Sunyshore City
        map.Town([15], 959, 427);                                     // Pokémon League
        map.Town([81], 739, 285);                                     // Fight Area
        map.Town([82], 739, 177);                                     // Survival Area
        map.Town([83], 924, 320);                                     // Resort Area

        // Places inside a town's square on the town map, drawn after the towns so they stay visible.
        map.Area([46], 349, 680);                                     // Oreburgh Mine
        map.Area([58], 204, 498);                                     // Floaroma Meadow
        map.Area([64], 421, 26);                                      // Snowpoint Temple
        map.Area([53], 674, 537);                                     // Solaceon Ruins
        map.Area([52], 689, 715);                                     // Great Marsh

        return map.Build(1106, 860);
    }

    private static RegionMap CreateKanto()
    {
        var map = new Builder(scale: 4);

        // Red, Blue, and Yellow have the same towns, places, and connections as FireRed and LeafGreen's Kanto, so they
        // share its panel without the Sevii Islands. Their encounters use the same location numbers, and the Magikarp
        // salesman in the Route 4 Pokémon Center lights up Route 4.
        map.MoveOrigin(-36, -28);
        DrawKanto(map, isGenerationOne: true);
        return map.Build(164, 140);
    }

    private static RegionMap CreateKantoAndSeviiIslands()
    {
        var map = new Builder(scale: 4);

        // Positions and connections follow the FireRed and LeafGreen town maps: one of Kanto and three of the Sevii
        // Islands. Each is drawn in its own panel at the town map's own pixel coordinates, moved by the panel's origin,
        // with Kanto at the top left. The town maps are 240 × 160 screenshots with 8-pixel squares, so the map is four
        // times their size. Navel Rock and Birth Island have no square on any town map, so they appear only in the
        // list.
        map.MoveOrigin(-36, -28);

        DrawKanto(map, isGenerationOne: false);

        // Sevii Islands, top right: One, Two, and Three Island.
        map.MoveOrigin(136, -44);
        map.Line([150], (48, 100), (48, 60));                         // Kindle Road
        map.Area([175], 48, 60);                                      // Mt. Ember
        map.Line([151], (48, 100), (48, 118));                        // Treasure Beach
        map.Line([152], (108, 108), (108, 90));                       // Cape Brink
        map.Line([153], (176, 132), (148, 132));                      // Bond Bridge
        map.Area([176], 148, 132);                                    // Berry Forest
        map.Line([154], (176, 132), (176, 140), (188, 140));          // Three Isle Port
        map.Town([143], 48, 100);                                     // One Island
        map.Town([144], 108, 108);                                    // Two Island
        map.Town([145], 176, 132);                                    // Three Island

        // Sevii Islands, bottom left: Four and Five Island.
        map.MoveOrigin(-44, 84);
        map.Line([160], (164, 124), (164, 116), (148, 116));          // Water Labyrinth
        map.Line([159], (164, 116), (164, 108), (180, 108));          // Resort Gorgeous
        map.Area([181], 180, 108);                                    // Lost Cave
        map.Line([161], (164, 124), (172, 124), (172, 132));          // Five Isle Meadow
        map.Line([162], (172, 132), (180, 132), (180, 148));          // Memorial Pillar
        map.Town([146], 58, 66);                                      // Four Island
        map.Town([147], 164, 124);                                    // Five Island
        map.Area([177], 64, 70);                                      // Icefall Cave, inside Four Island's square

        // Sevii Islands, bottom right: Six and Seven Island.
        map.MoveOrigin(120, 92);
        map.Line([164], (172, 76), (172, 60));                        // Green Path
        map.Area([182], 172, 60);                                     // Pattern Bush
        map.Line([163], (172, 60), (156, 60), (156, 36));             // Outcast Island
        map.Area([183], 156, 36);                                     // Altering Cave
        map.Line([165], (172, 76), (172, 92));                        // Water Path
        map.Line([166], (172, 92), (172, 100), (164, 100));           // Ruin Valley
        map.Line([167], (76, 100), (76, 82));                         // Trainer Tower, outside
        map.Line([168], (76, 100), (76, 108), (84, 108));             // Canyon Entrance
        map.Line([169], (84, 108), (84, 132));                        // Sevault Canyon
        map.Line([170], (56, 132), (108, 132));                       // Tanoby Ruins
        map.Area([188, 189, 190, 191, 192, 193, 194], 108, 132);      // Tanoby Chambers
        map.Town([149], 172, 76);                                     // Six Island
        map.Town([148], 76, 100);                                     // Seven Island

        return map.Build(340, 248);
    }

    /// <summary>
    /// Draws Kanto as the FireRed and LeafGreen town map shows it, at the map's current origin.
    /// </summary>
    /// <param name="map">The map to draw on.</param>
    /// <param name="isGenerationOne">Whether the map is for Red, Blue, and Yellow, which add the Route 4 Pokémon Center.</param>
    private static void DrawKanto(Builder map, bool isGenerationOne)
    {
        // Kanto, west: Indigo Plateau down Route 23 to Viridian, and up to Pewter.
        map.Line([123], (52, 60), (52, 100));                         // Route 23
        map.Area([132], 52, 68);                                      // Victory Road
        map.Line([122], (52, 100), (68, 100));                        // Route 22
        map.Line([102], (68, 68), (68, 100));                         // Route 2
        map.Area([131], 68, 76);                                      // Diglett's Cave, entrance from Route 2
        map.Area([126], 68, 84);                                      // Viridian Forest

        // Kanto, south-west: Viridian down to Pallet and Cinnabar, and across the sea to Fuchsia.
        map.Line([101], (68, 100), (68, 124));                        // Route 1
        map.Line([121], (68, 124), (68, 148));                        // Route 21
        map.Line([120], (68, 148), (128, 148));                       // Route 20
        map.Area([139], 100, 148);                                    // Seafoam Islands
        map.Line([119], (128, 148), (128, 132));                      // Route 19

        // Kanto, north: Pewter east to Cerulean, on to Bill's house, and to Rock Tunnel.
        map.Line([103], (68, 68), (108, 68), (108, 60));              // Route 3
        map.Area([127], 108, 60);                                     // Mt. Moon
        map.Line(isGenerationOne ? [104, 99] : [104], (108, 60), (148, 60)); // Route 4, with its Pokémon Center
        map.Line([124], (148, 60), (148, 44));                        // Route 24
        map.Line([125], (148, 44), (168, 44));                        // Route 25
        map.Line([109], (148, 60), (180, 60));                        // Route 9
        map.Area([138], 180, 60);                                     // Rock Tunnel
        map.Line([110], (180, 60), (180, 84));                        // Route 10
        map.Area([142], 180, 68);                                     // Power Plant

        // Kanto, middle: the roads around Saffron.
        map.Line([105], (148, 60), (148, 84));                        // Route 5
        map.Line([106], (148, 84), (148, 108));                       // Route 6
        map.Line([107], (124, 84), (148, 84));                        // Route 7
        map.Line([108], (148, 84), (180, 84));                        // Route 8

        // Kanto, south-east: Vermilion and Lavender down to Fuchsia, and Cycling Road back to Celadon.
        map.Line([111], (148, 108), (180, 108));                      // Route 11
        map.Area([131], 156, 108);                                    // Diglett's Cave, entrance from Route 11
        map.Line([112], (180, 84), (180, 124));                       // Route 12
        map.Line([113], (180, 124), (156, 124));                      // Route 13
        map.Line([114], (156, 124), (156, 132));                      // Route 14
        map.Line([115], (156, 132), (128, 132));                      // Route 15
        map.Line([116], (124, 84), (92, 84));                         // Route 16
        map.Line([117], (92, 84), (92, 132));                         // Route 17
        map.Line([118], (92, 132), (128, 132));                       // Route 18

        // Kanto towns last, so they draw over the lines.
        map.Town([97], 52, 60);                                       // Indigo Plateau
        map.Town([90], 68, 68);                                       // Pewter City
        map.Town([89], 68, 100);                                      // Viridian City
        map.Town([88], 68, 124);                                      // Pallet Town
        map.Town([96], 68, 148);                                      // Cinnabar Island
        map.Town([91], 148, 60);                                      // Cerulean City
        map.Town([98, 134], 148, 84);                                 // Saffron City, with Silph Co.
        map.Town([92], 180, 84);                                      // Lavender Town
        map.Town([93, 128], 148, 108);                                // Vermilion City, with the S.S. Anne
        map.Town([94], 124, 84);                                      // Celadon City
        map.Town([95], 128, 132);                                     // Fuchsia City

        // Places inside a town's square on the town map, drawn after the towns so they stay visible.
        map.Area([141], 152, 64);                                     // Cerulean Cave
        map.Area([140], 184, 88);                                     // Pokémon Tower
        map.Area([136], 132, 132);                                    // Safari Zone
        map.Area([135], 72, 152);                                     // Pokémon Mansion
    }

    private static RegionMap CreateHoenn()
    {
        var map = new Builder(scale: 4);

        // Positions and connections follow the Ruby and Sapphire town map, a 240 × 160 screenshot with 8-pixel squares,
        // at its own pixel coordinates moved to leave out the empty sea around the region. Ruby, Sapphire, and Emerald
        // share this map; Emerald's places, such as the Battle Frontier, light up only where the game has encounters.
        // Birth Island, Faraway Island, and Navel Rock have no square on the town map, and Marine Cave and Terra Cave
        // move between routes, so they appear only in the list.
        map.MoveOrigin(-4, -12);

        // West: Rustboro up Route 115 to Meteor Falls and along Route 114 to Fallarbor, and down Route 104 to Petalburg.
        map.Line([29], (12, 20), (36, 20));                           // Route 114
        map.Area([63], 20, 20);                                       // Meteor Falls
        map.Area([209], 28, 20);                                      // Desert Underpass, from the Fossil Maniac's house
        map.Line([30], (12, 60), (12, 20));                           // Route 115
        map.Line([19], (12, 60), (12, 92), (20, 92));                 // Route 104
        map.Area([59], 12, 76);                                       // Petalburg Woods

        // South-west: Petalburg to Littleroot, and across the sea to Dewford and Slateport.
        map.Line([17], (20, 92), (44, 92));                           // Route 102
        map.Line([16], (44, 92), (44, 108));                          // Route 101
        map.Line([18], (44, 92), (44, 84), (76, 84));                 // Route 103
        map.Area([210], 52, 84);                                      // Altering Cave
        map.Line([20], (12, 92), (12, 124));                          // Route 105
        map.Area([81], 12, 108);                                      // Island Cave
        map.Line([21], (12, 124), (28, 124), (28, 132));              // Route 106
        map.Area([55], 20, 132);                                      // Granite Cave
        map.Line([22], (28, 132), (52, 132));                         // Route 107
        map.Line([23], (52, 132), (76, 132));                         // Route 108
        map.Area([61], 68, 132);                                      // Abandoned Ship
        map.Line([24], (76, 132), (76, 100));                         // Route 109

        // Middle: Rustboro east to Verdanturf and Mauville, and the roads north of Mauville to Fallarbor and Lavaridge.
        map.Line([31], (12, 60), (36, 60));                           // Route 116
        map.Passage([60], (36, 60), (44, 60), (44, 68));              // Rusturf Tunnel
        map.Line([32], (44, 68), (76, 68));                           // Route 117
        map.Line([25], (76, 100), (76, 68));                          // Route 110
        map.Area([62], 84, 84);                                       // New Mauville
        map.Line([26], (76, 68), (76, 20));                           // Route 111
        map.Area([199], 76, 28);                                      // Mirage Tower
        map.Area([82], 76, 36);                                       // Desert Ruins
        map.Line([28], (36, 20), (76, 20));                           // Route 113
        map.Line([27], (76, 44), (52, 44));                           // Route 112
        map.Area([74], 68, 36);                                       // Fiery Path
        map.Area([76], 52, 36);                                       // Jagged Pass
        map.Area([198], 60, 28);                                      // Magma Hideout

        // North-east: Mauville east to Fortree and Lilycove, and Mt. Pyre between them.
        map.Line([33], (76, 68), (100, 68));                          // Route 118
        map.Line([34], (100, 68), (100, 20), (108, 20));              // Route 119
        map.Line([35], (108, 20), (116, 20), (116, 44));              // Route 120
        map.Area([83], 116, 36);                                      // Ancient Tomb
        map.Line([36], (116, 44), (160, 44));                         // Route 121
        map.Area([57], 132, 36);                                      // Safari Zone
        map.Line([37], (140, 44), (140, 68));                         // Route 122
        map.Area([65], 140, 56);                                      // Mt. Pyre
        map.Line([38], (100, 68), (140, 68));                         // Route 123
        map.Area([66, 197], 172, 36);                                 // Team Magma's or Team Aqua's hideout

        // East: the sea from Lilycove to Mossdeep, Sootopolis, and Ever Grande.
        map.Line([39, 50], (160, 44), (180, 44), (180, 60), (204, 60)); // Route 124, with its underwater part
        map.Line([41, 51], (180, 60), (180, 76));                     // Route 126, with its underwater part
        map.Line([40], (204, 60), (204, 44));                         // Route 125
        map.Area([67], 212, 44);                                      // Shoal Cave
        map.Line([42], (204, 60), (204, 92));                         // Route 127
        map.Line([43], (204, 92), (228, 92));                         // Route 128
        map.Area([68], 196, 92);                                      // Seafloor Cavern

        // South: the sea west from Route 128 past Pacifidlog to Slateport.
        map.Line([44], (204, 92), (204, 100), (196, 100));            // Route 129
        map.Line([45], (196, 100), (172, 100));                       // Route 130
        map.Line([46], (172, 100), (148, 100));                       // Route 131
        map.Area([85], 172, 92);                                      // Sky Pillar
        map.Area([73], 156, 116);                                     // Southern Island
        map.Area([58, 202], 188, 116);                                // Battle Tower or Battle Frontier, with Artisan Cave
        map.Line([47], (148, 100), (124, 100));                       // Route 132
        map.Line([48], (124, 100), (108, 100));                       // Route 133
        map.Line([49], (108, 100), (76, 100));                        // Route 134

        // Towns last, so they draw over the lines.
        map.Town([4], 36, 20);                                        // Fallarbor Town
        map.Town([11], 108, 20);                                      // Fortree City
        map.Town([5], 52, 44);                                        // Lavaridge Town
        map.Town([12], 160, 44);                                      // Lilycove City
        map.Town([10], 12, 60);                                       // Rustboro City
        map.Town([3], 44, 68);                                        // Verdanturf Town
        map.Town([9], 76, 68);                                        // Mauville City
        map.Town([13], 204, 60);                                      // Mossdeep City
        map.Town([14], 180, 76);                                      // Sootopolis City
        map.Town([7], 20, 92);                                        // Petalburg City
        map.Town([1], 44, 92);                                        // Oldale Town
        map.Town([15], 228, 92);                                      // Ever Grande City
        map.Town([8], 76, 100);                                       // Slateport City
        map.Town([6], 148, 100);                                      // Pacifidlog Town
        map.Town([0], 44, 108);                                       // Littleroot Town
        map.Town([2], 28, 132);                                       // Dewford Town

        // Places inside a town's square on the town map, drawn after the towns so they stay visible.
        map.Area([72], 184, 80);                                      // Cave of Origin
        map.Area([70], 232, 84);                                      // Victory Road

        return map.Build(232, 128);
    }

    private static RegionMap CreateUpdatedHoenn()
    {
        var map = new Builder(scale: 3);

        // Positions and connections follow the Omega Ruby and Alpha Sapphire town map, a 320 × 210 screenshot of the
        // lower screen, at its own pixel coordinates. Places the town map has no square for light up the route or town
        // they're entered from: Desert Ruins Route 111, Ancient Tomb and Scorched Slab Route 120, Island Cave Route 105,
        // Sealed Chamber Route 134, Team Magma Hideout Jagged Pass, and Team Aqua Hideout Lilycove City. The Mirage spots
        // move from day to day or are reached only by soaring, so they appear only in the list.

        // West: Rustboro up Route 115 to Meteor Falls, and along Route 114 to Fallarbor and Route 113 to Route 111.
        map.Line([232], (9, 80), (9, 47));                            // Route 115
        map.Line([230], (9, 47), (26, 47), (26, 24), (42, 24));       // Route 114
        map.Area([272], 15, 47);                                      // Meteor Falls
        map.Line([228], (42, 24), (97, 24));                          // Route 113

        // South-west: Rustboro down Route 104 to Petalburg, then Oldale, Littleroot, and the sea to Dewford.
        map.Line([210], (9, 80), (9, 134), (20, 134));                // Route 104
        map.Area([282], 9, 110);                                      // Petalburg Woods
        map.Line([206], (20, 134), (53, 134));                        // Route 102
        map.Line([204], (53, 134), (53, 156));                        // Route 101
        map.Line([208], (53, 134), (53, 123), (97, 123));             // Route 103
        map.Line([212, 306], (9, 134), (9, 177));                     // Route 105, with Island Cave
        map.Line([214], (9, 177), (31, 177), (31, 189));              // Route 106
        map.Area([280], 19, 189);                                     // Granite Cave
        map.Line([216], (31, 189), (70, 189));                        // Route 107
        map.Line([218], (70, 189), (97, 189));                        // Route 108
        map.Area([304], 80, 178);                                     // Sea Mauville
        map.Line([220], (97, 189), (97, 145));                        // Route 109

        // Middle: Rustboro east through Rusturf Tunnel to Verdanturf and Mauville, and Route 111 north of Mauville.
        map.Line([234], (9, 80), (53, 80));                           // Route 116
        map.Line([274], (53, 80), (53, 90));                          // Rusturf Tunnel
        map.Line([236], (53, 90), (97, 90));                          // Route 117
        map.Line([222], (97, 145), (97, 90));                         // Route 110
        map.Area([302], 108, 102);                                    // New Mauville
        map.Line([224, 278], (97, 90), (97, 24));                     // Route 111, with Desert Ruins
        map.Line([226], (97, 68), (65, 68));                          // Route 112
        map.Area([286, 314], 70, 57);                                 // Jagged Pass, with Team Magma Hideout
        map.Area([288], 81, 57);                                      // Fiery Path

        // North-east: Mauville east to Fortree and Lilycove, with Mt. Pyre on Route 122.
        map.Line([238], (97, 90), (130, 90));                         // Route 118
        map.Line([240], (130, 90), (130, 24), (141, 24));             // Route 119
        map.Line([242, 308, 312], (141, 24), (152, 24), (152, 57));   // Route 120, with Ancient Tomb and Scorched Slab
        map.Line([244], (152, 57), (224, 57));                        // Route 121
        map.Area([324], 180, 46);                                     // Safari Zone
        map.Line([246], (194, 57), (194, 90));                        // Route 122
        map.Area([290], 194, 77);                                     // Mt. Pyre
        map.Line([248], (130, 90), (194, 90));                        // Route 123

        // East: the sea from Lilycove to Mossdeep, Sootopolis, and Ever Grande.
        map.Line([250], (224, 57), (246, 57), (246, 75), (285, 75));  // Route 124
        map.Line([254], (246, 75), (246, 116));                       // Route 126
        map.Area([296], 230, 101);                                    // Cave of Origin
        map.Line([252], (285, 75), (285, 59));                        // Route 125
        map.Area([300], 292, 59);                                     // Shoal Cave
        map.Line([256], (285, 75), (285, 134));                       // Route 127
        map.Line([258], (285, 134), (306, 134));                      // Route 128
        map.Area([294], 276, 134);                                    // Seafloor Cavern
        map.Area([298], 306, 122);                                    // Victory Road

        // South: the sea west from Route 128 past Pacifidlog to Slateport.
        map.Line([260], (285, 134), (285, 145), (279, 145));          // Route 129
        map.Line([262], (279, 145), (247, 145));                      // Route 130
        map.Line([264], (247, 145), (207, 145));                      // Route 131
        map.Area([316], 232, 133);                                    // Sky Pillar
        map.Area([318], 256, 168);                                    // Battle Resort
        map.Line([266], (207, 145), (170, 145));                      // Route 132
        map.Line([268], (170, 145), (136, 145));                      // Route 133
        map.Area([320], 148, 184);                                    // Southern Island
        map.Line([270, 310], (136, 145), (97, 145));                  // Route 134, with Sealed Chamber

        // Towns last, so they draw over the lines.
        map.Town([178], 42, 24);                                      // Fallarbor Town
        map.Town([192], 141, 24);                                     // Fortree City
        map.Town([176], 65, 68);                                      // Lavaridge Town
        map.Town([194, 292], 224, 57);                                // Lilycove City, with Team Aqua Hideout
        map.Town([190], 9, 80);                                       // Rustboro City
        map.Town([180], 53, 90);                                      // Verdanturf Town
        map.Town([188], 97, 90);                                      // Mauville City
        map.Town([196], 285, 75);                                     // Mossdeep City
        map.Town([198], 246, 116);                                    // Sootopolis City
        map.Town([202], 306, 110);                                    // Pokémon League
        map.Town([184], 20, 134);                                     // Petalburg City
        map.Town([172], 53, 134);                                     // Oldale Town
        map.Town([200], 306, 134);                                    // Ever Grande City
        map.Town([186], 97, 145);                                     // Slateport City
        map.Town([182], 207, 145);                                    // Pacifidlog Town
        map.Town([170], 53, 156);                                     // Littleroot Town
        map.Town([174], 31, 189);                                     // Dewford Town

        return map.Build(320, 210);
    }

    private static RegionMap CreateJohtoAndKanto()
    {
        var map = new Builder();

        // Positions and connections follow the HeartGold and SoulSilver town maps, which show Johto and Kanto apart.
        // Johto keeps its own coordinates and Kanto sits 430 to the right, so that Tohjo Falls on Route 27 is the same
        // point on both. The town maps draw towns as large squares, so routes that meet at one square are straightened
        // to meet at the town's dot. Sinjoh Ruins and Embedded Tower have no square on either map, so they appear only
        // in the list.

        // Johto, south: Cherrygrove east past New Bark to Kanto, and north to Violet and Blackthorn.
        map.Line([177], (352, 291), (435, 291));                      // Route 29
        map.Line([175], (435, 291), (578, 291));                      // Route 27
        map.Area([223], 475, 291);                                    // Tohjo Falls
        map.Line([178], (352, 291), (352, 185));                      // Route 30
        map.Line([179], (352, 185), (290, 185));                      // Route 31
        map.Line([194], (410, 291), (410, 250));                      // Route 46
        map.Line([193], (410, 250), (410, 145));                      // Route 45
        map.Area([220], 352, 185);                                    // Dark Cave, entrance from Route 31
        map.Area([220], 410, 250);                                    // Dark Cave, entrance from Route 46
        map.Area([220], 410, 168);                                    // Dark Cave, entrance from Route 45

        // Johto, middle: Violet down to Azalea, and Ecruteak down through Goldenrod to Ilex Forest.
        map.Line([180], (290, 185), (290, 332));                      // Route 32
        map.Area([210], 290, 312);                                    // Union Cave
        map.Line([181], (290, 332), (260, 332));                      // Route 33
        map.Area([211], 275, 332);                                    // Slowpoke Well
        map.Line([214], (260, 332), (230, 332));                      // Ilex Forest
        map.Area([214], 230, 332);
        map.Line([182], (230, 332), (230, 258));                      // Route 34
        map.Line([183], (230, 258), (230, 185));                      // Route 35
        map.Line([185], (230, 185), (230, 145));                      // Route 37
        map.Line([184], (230, 185), (290, 185));                      // Route 36
        map.Area([207], 205, 178);                                    // National Park
        map.Area([209], 262, 220);                                    // Ruins of Alph

        // Johto, west: Ecruteak to Olivine, across the sea to Cianwood, and up to the Safari Zone.
        map.Line([186], (230, 145), (175, 145));                      // Route 38
        map.Line([187], (175, 145), (175, 200));                      // Route 39
        map.Line([188], (175, 200), (175, 262));                      // Route 40
        map.Line([189], (175, 262), (108, 262));                      // Route 41
        map.Area([218], 145, 262);                                    // Whirl Islands
        map.Line([195, 228, 234], (108, 262), (55, 262));             // Route 47, with Cliff Cave and Cliff Edge Gate
        map.Line([196], (55, 262), (55, 222));                        // Route 48
        map.Area([202, 227], 55, 222);                                // Safari Zone and its gate

        // Johto, north: Ecruteak east to Mahogany, Lake of Rage, and Blackthorn.
        map.Line([190], (230, 145), (330, 145));                      // Route 42
        map.Area([216], 285, 145);                                    // Mt. Mortar
        map.Line([191], (330, 145), (330, 90));                       // Route 43
        map.Area([135], 330, 75);                                     // Lake of Rage
        map.Line([192], (330, 145), (410, 145));                      // Route 44

        // Kanto, west: the Pokémon League junction, Mt. Silver, and Viridian.
        map.Line([174], (578, 291), (578, 210));                      // Route 26
        map.Line([176], (578, 210), (518, 210));                      // Route 28
        map.Area([137, 219], 518, 210);                               // Mt. Silver and its cave
        map.Connector((578, 210), (578, 160));                        // Route 23
        map.Area([221], 578, 185);                                    // Victory Road
        map.Line([170], (578, 210), (660, 210));                      // Route 22

        // Kanto, south-west: Pewter down to Cinnabar, and across the sea to Fuchsia.
        map.Line([150], (660, 106), (660, 210));                      // Route 2
        map.Area([197], 660, 130);                                    // Diglett's Cave, entrance from Route 2
        map.Area([224], 660, 155);                                    // Viridian Forest
        map.Line([149], (660, 210), (660, 270));                      // Route 1
        map.Line([169], (660, 270), (660, 352));                      // Route 21
        map.Line([168], (660, 352), (770, 352));                      // Route 20
        map.Area([203], 715, 352);                                    // Seafoam Islands
        map.Line([167], (770, 352), (770, 300));                      // Route 19

        // Kanto, north: Pewter east to Cerulean, and on to Bill's house and Lavender.
        map.Line([151], (660, 106), (742, 106));                      // Route 3
        map.Area([198], 742, 106);                                    // Mt. Moon
        map.Line([152], (742, 106), (833, 106));                      // Route 4
        map.Area([199], 815, 90);                                     // Cerulean Cave
        map.Line([172], (833, 106), (833, 65));                       // Route 24
        map.Line([173], (833, 65), (910, 65));                        // Route 25
        map.Line([157], (833, 106), (905, 106));                      // Route 9
        map.Area([200], 905, 106);                                    // Rock Tunnel
        map.Line([158], (905, 106), (905, 188));                      // Route 10

        // Kanto, middle: the roads around Saffron.
        map.Line([153], (833, 106), (833, 188));                      // Route 5
        map.Line([154], (833, 188), (833, 250));                      // Route 6
        map.Line([155], (770, 188), (833, 188));                      // Route 7
        map.Line([156], (833, 188), (905, 188));                      // Route 8

        // Kanto, south-east: Vermilion and Lavender down to Fuchsia, and Cycling Road back to Celadon.
        map.Line([159], (833, 250), (905, 250));                      // Route 11
        map.Area([197], 860, 250);                                    // Diglett's Cave, entrance from Route 11
        map.Line([160], (905, 188), (905, 270));                      // Route 12
        map.Line([161], (905, 270), (860, 270));                      // Route 13
        map.Line([162], (860, 270), (860, 300));                      // Route 14
        map.Line([163], (860, 300), (770, 300));                      // Route 15
        map.Line([164], (770, 188), (720, 188));                      // Route 16
        map.Line([165], (720, 188), (720, 300));                      // Route 17
        map.Line([166], (720, 300), (770, 300));                      // Route 18

        // Towns last, so they draw over the lines.
        map.Town([126], 435, 291);                                    // New Bark Town
        map.Town([127], 352, 291);                                    // Cherrygrove City
        map.Town([128], 290, 185);                                    // Violet City
        map.Town([129], 260, 332);                                    // Azalea Town
        map.Town([130], 108, 262);                                    // Cianwood City
        map.Town([131], 230, 258);                                    // Goldenrod City
        map.Town([132], 175, 200);                                    // Olivine City
        map.Town([133], 230, 145);                                    // Ecruteak City
        map.Town([134, 213], 330, 145);                               // Mahogany Town, with Team Rocket HQ
        map.Town([136, 222], 410, 145);                               // Blackthorn City, with Dragon's Den
        map.Town([147], 578, 160);                                    // Indigo Plateau
        map.Town([140], 660, 106);                                    // Pewter City
        map.Town([139], 660, 210);                                    // Viridian City
        map.Town([138], 660, 270);                                    // Pallet Town
        map.Town([146], 660, 352);                                    // Cinnabar Island
        map.Town([141], 833, 106);                                    // Cerulean City
        map.Town([148], 833, 188);                                    // Saffron City
        map.Town([142], 905, 188);                                    // Lavender Town
        map.Town([143], 833, 250);                                    // Vermilion City
        map.Town([144], 770, 188);                                    // Celadon City
        map.Town([145], 770, 300);                                    // Fuchsia City

        // Places inside a town's square on the town map, drawn after the towns so they stay visible.
        map.Area([206], 216, 129);                                    // Burned Tower
        map.Area([205], 244, 129);                                    // Bell Tower
        map.Area([204], 304, 169);                                    // Sprout Tower
        map.Area([217], 426, 129);                                    // Ice Path

        return map.Build(949, 399);
    }

    private static RegionMap CreateGameBoyJohtoAndKanto()
    {
        var map = new Builder();

        // Gold, Silver, and Crystal have the towns and connections of the HeartGold and SoulSilver map, so they share its
        // positions, with the Generation II location numbers. The places only the remakes have, such as the Safari Zone
        // and Routes 47 and 48, are left out, and so are Viridian Forest, Cerulean Cave, and Seafoam Islands, which have no
        // encounters in these games. The town map dots Routes 40, 41, 20, and 21, and gives Dragon's Den and the Power
        // Plant squares of their own.

        // Johto, south: Cherrygrove east past New Bark to Kanto, and north to Violet and Blackthorn.
        map.Line([2], (352, 291), (435, 291));                        // Route 29
        map.Line([92], (435, 291), (578, 291));                       // Route 27
        map.Area([93], 475, 291);                                     // Tohjo Falls
        map.Line([4], (352, 291), (352, 185));                        // Route 30
        map.Line([5], (352, 185), (290, 185));                        // Route 31
        map.Line([45], (410, 291), (410, 250));                       // Route 46
        map.Line([43], (410, 250), (410, 145));                       // Route 45
        map.Area([44], 352, 185);                                     // Dark Cave, entrance from Route 31
        map.Area([44], 410, 250);                                     // Dark Cave, entrance from Route 46

        // Johto, middle: Violet down to Azalea, and Ecruteak down through Goldenrod to Ilex Forest.
        map.Line([8], (290, 185), (290, 332));                        // Route 32
        map.Area([10], 290, 312);                                     // Union Cave
        map.Line([11], (290, 332), (260, 332));                       // Route 33
        map.Area([13], 275, 332);                                     // Slowpoke Well
        map.Line([14], (260, 332), (230, 332));                       // Ilex Forest
        map.Area([14], 230, 332);
        map.Line([15], (230, 332), (230, 258));                       // Route 34
        map.Line([18], (230, 258), (230, 185));                       // Route 35
        map.Line([21], (230, 185), (230, 145));                       // Route 37
        map.Line([20], (230, 185), (290, 185));                       // Route 36
        map.Area([19], 205, 178);                                     // National Park
        map.Area([9], 262, 220);                                      // Ruins of Alph

        // Johto, west: Ecruteak to Olivine, and across the sea to Cianwood.
        map.Line([25], (230, 145), (175, 145));                       // Route 38
        map.Line([26], (175, 145), (175, 200));                       // Route 39
        map.Passage([30], (175, 200), (175, 262));                    // Route 40
        map.Passage([32], (175, 262), (108, 262));                    // Route 41
        map.Area([31], 145, 262);                                     // Whirl Islands

        // Johto, north: Ecruteak east to Mahogany, Lake of Rage, and Blackthorn.
        map.Line([34], (230, 145), (330, 145));                       // Route 42
        map.Area([35], 285, 145);                                     // Mt. Mortar
        map.Line([37], (330, 145), (330, 90));                        // Route 43
        map.Area([38], 330, 75);                                      // Lake of Rage
        map.Line([39], (330, 145), (410, 145));                       // Route 44

        // Kanto, west: the Pokémon League junction, Mt. Silver, and Viridian.
        map.Line([91], (578, 291), (578, 210));                       // Route 26
        map.Line([94], (578, 210), (518, 210));                       // Route 28
        map.Area([46], 518, 210);                                     // Silver Cave
        map.Connector((578, 210), (578, 160));                        // Route 23
        map.Area([88], 578, 185);                                     // Victory Road
        map.Line([87], (578, 210), (660, 210));                       // Route 22

        // Kanto, south-west: Pewter down to Cinnabar, and across the sea to Fuchsia.
        map.Line([50], (660, 106), (660, 210));                       // Route 2
        map.Area([62], 660, 130);                                     // Diglett's Cave, entrance from Route 2
        map.Line([48], (660, 210), (660, 270));                       // Route 1
        map.Passage([86], (660, 270), (660, 352));                    // Route 21
        map.Passage([83], (660, 352), (770, 352));                    // Route 20
        map.Line([82], (770, 352), (770, 300));                       // Route 19

        // Kanto, north: Pewter east to Cerulean, and on to Bill's house and Lavender.
        map.Line([52], (660, 106), (742, 106));                       // Route 3
        map.Area([53], 742, 106);                                     // Mt. Moon
        map.Line([54], (742, 106), (833, 106));                       // Route 4
        map.Line([56], (833, 106), (833, 65));                        // Route 24
        map.Line([57], (833, 65), (910, 65));                         // Route 25
        map.Line([65], (833, 106), (905, 106));                       // Route 9
        map.Area([66], 905, 106);                                     // Rock Tunnel
        map.Line([67], (905, 106), (905, 188));                       // Route 10
        map.Area([68], 905, 135);                                     // Power Plant

        // Kanto, middle: the roads around Saffron.
        map.Line([58], (833, 106), (833, 188));                       // Route 5
        map.Line([60], (833, 188), (833, 250));                       // Route 6
        map.Line([63], (770, 188), (833, 188));                       // Route 7
        map.Line([64], (833, 188), (905, 188));                       // Route 8

        // Kanto, south-east: Vermilion and Lavender down to Fuchsia, and Cycling Road back to Celadon.
        map.Line([73], (833, 250), (905, 250));                       // Route 11
        map.Area([62], 860, 250);                                     // Diglett's Cave, entrance from Route 11
        map.Line([74], (905, 188), (905, 270));                       // Route 12
        map.Line([75], (905, 270), (860, 270));                       // Route 13
        map.Line([76], (860, 270), (860, 300));                       // Route 14
        map.Line([77], (860, 300), (770, 300));                       // Route 15
        map.Line([78], (770, 188), (720, 188));                       // Route 16
        map.Line([79], (720, 188), (720, 300));                       // Route 17
        map.Line([80], (720, 300), (770, 300));                       // Route 18

        // Towns last, so they draw over the lines.
        map.Town([1], 435, 291);                                      // New Bark Town
        map.Town([3], 352, 291);                                      // Cherrygrove City
        map.Town([6], 290, 185);                                      // Violet City
        map.Town([12], 260, 332);                                     // Azalea Town
        map.Town([33], 108, 262);                                     // Cianwood City
        map.Town([16, 17], 230, 258);                                 // Goldenrod City, with the Radio Tower
        map.Town([27, 28], 175, 200);                                 // Olivine City, with its lighthouse
        map.Town([22], 230, 145);                                     // Ecruteak City
        map.Town([36], 330, 145);                                     // Mahogany Town, with Team Rocket's hideout
        map.Town([41], 410, 145);                                     // Blackthorn City
        map.Town([90], 578, 160);                                     // Indigo Plateau
        map.Town([51], 660, 106);                                     // Pewter City
        map.Town([49], 660, 210);                                     // Viridian City
        map.Town([47], 660, 270);                                     // Pallet Town
        map.Town([85], 660, 352);                                     // Cinnabar Island
        map.Town([55], 833, 106);                                     // Cerulean City
        map.Town([72], 833, 188);                                     // Saffron City
        map.Town([69, 70], 905, 188);                                 // Lavender Town, with the Radio Tower
        map.Town([61, 95], 833, 250);                                 // Vermilion City, with the Fast Ship
        map.Town([71], 770, 188);                                     // Celadon City
        map.Town([81], 770, 300);                                     // Fuchsia City

        // Places inside a town's square on the town map, drawn after the towns so they stay visible.
        map.Area([24], 216, 129);                                     // Burned Tower
        map.Area([23], 244, 129);                                     // Tin Tower
        map.Area([7], 304, 169);                                      // Sprout Tower
        map.Area([40], 426, 129);                                     // Ice Path
        map.Area([42], 410, 118);                                     // Dragon's Den, with a square of its own above Blackthorn

        return map.Build(949, 399);
    }

    private static RegionMap CreateOriginalUnova()
    {
        var map = new Builder();

        // Positions and connections follow the layout of the Black and White town map, where the areas stand apart
        // from the lines. Liberty Garden has no square on it, so it appears only in the Area tab's list.

        // West: Driftveil up to Mistralton and Icirrus.
        map.Line([65], (185, 229), (282, 229));                       // Driftveil Drawbridge
        map.Line([18], (282, 229), (333, 230));                       // Route 5
        map.Area([36], 186, 260);                                     // Cold Storage
        map.Line([19], (185, 229), (97, 167));                        // Route 6
        map.Area([37], 104, 201);                                     // Chargestone Cave
        map.Area([54, 74], 172, 185);                                 // Mistralton Cave and its Guidance Chamber
        map.Line([20], (97, 167), (185, 104));                        // Route 7
        map.Area([56], 134, 124);                                     // Celestial Tower
        map.Area([38], 181, 136);                                     // Twist Mountain
        map.Area([39], 163, 74);                                      // Dragonspiral Tower

        // North: Icirrus across Opelucid to Lacunosa, and Route 10 up to the Pokémon League.
        map.Line([21], (185, 104), (239, 104));                       // Route 8
        map.Area([57], 222, 88);                                      // Moor of Icirrus
        map.Connector((239, 104), (282, 104));                        // Tubeline Bridge
        map.Line([22], (282, 104), (333, 104));                       // Route 9
        map.Line([23], (333, 104), (345, 75), (405, 75), (413, 57));  // Route 10
        map.Line([40, 59, 73], (413, 57), (430, 35));                 // Victory Road, Challenger's Cave, and Trial Chamber
        map.Area([40, 59, 73], 413, 57);
        map.Line([24], (333, 104), (381, 104));                       // Route 11
        map.Line([67], (381, 104), (424, 104));                       // Village Bridge
        map.Line([25], (424, 104), (483, 104));                       // Route 12
        map.Area([61], 500, 74);                                      // Giant Chasm

        // East: Lacunosa and White Forest down to Undella.
        map.Line([26], (483, 104), (569, 167));                       // Route 13
        map.Line([27], (483, 228), (569, 167));                       // Route 14
        map.Area([70], 500, 192);                                     // Abundant Shrine
        map.Area([71], 629, 170);                                     // Undella Bay

        // Middle: Nimbasa east to White Forest, and south through the desert to Castelia.
        map.Line([29], (333, 230), (381, 230));                       // Route 16
        map.Area([72], 370, 211);                                     // Lostlorn Forest
        map.Line([68], (381, 230), (422, 229));                       // Marvelous Bridge
        map.Line([28], (422, 229), (483, 228));                       // Route 15
        map.Line([17], (335, 328), (333, 230));                       // Route 4
        map.Line([34], (333, 263), (289, 262));                       // Desert Resort
        map.Area([35], 289, 262);                                     // Relic Castle

        // South-east: Skyarrow Bridge to Nuvema.
        map.Connector((335, 328), (457, 302));                        // Skyarrow Bridge
        map.Line([33, 55], (457, 302), (515, 298));                   // Pinwheel Forest and its Rumination Field
        map.Area([33, 55], 493, 316);
        map.Line([16], (515, 298), (580, 298));                       // Route 3
        map.Area([53], 546, 277);                                     // Wellspring Cave
        map.Area([32], 608, 298);                                     // Dreamyard
        map.Line([15], (580, 298), (590, 348));                       // Route 2
        map.Line([14], (590, 348), (590, 401));                       // Route 1
        map.Line([30], (590, 401), (539, 401));                       // Route 17
        map.Area([63], 565, 381);                                     // P2 Laboratory
        map.Line([31], (539, 401), (515, 401));                       // Route 18

        // Towns last, so they draw over the lines.
        map.Town([10], 185, 229);                                     // Driftveil City
        map.Town([11], 97, 167);                                      // Mistralton City
        map.Town([12], 185, 104);                                     // Icirrus City
        map.Town([13], 333, 104);                                     // Opelucid City
        map.Town([41], 483, 104);                                     // Lacunosa Town
        map.Town([44, 45], 430, 35);                                  // Pokémon League, where N's Castle rises
        map.Town([42], 569, 167);                                     // Undella Town
        map.Town([51, 50], 483, 228);                                 // White Forest, Black City in Black
        map.Town([9], 333, 230);                                      // Nimbasa City
        map.Town([8], 335, 328);                                      // Castelia City
        map.Town([7], 515, 298);                                      // Nacrene City
        map.Town([6], 580, 298);                                      // Striaton City
        map.Town([5], 590, 348);                                      // Accumula Town
        map.Town([4], 590, 401);                                      // Nuvema Town

        return map.Build(648, 426);
    }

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

    private static RegionMap CreateKalos()
    {
        var map = new Builder(scale: 3);

        // Positions and connections follow the X and Y town map, a 320 × 210 screenshot of the lower screen, at its own
        // pixel coordinates, and only Azure Bay is dotted, as there. Kalos's routes meet at Lumiose City and run
        // diagonally there, as on the town map. Tower of Mastery lights up Shalour City, Team Flare Secret HQ lights up
        // Lumiose City, and Unknown Dungeon, which has no circle on the town map, lights up Pokémon Village, where it's
        // entered.

        // North: Lumiose up Route 14 to Laverre, and east to Dendemille by Route 15 or Route 16.
        map.Line([68], (165, 23), (165, 77));                         // Route 14
        map.Line([74], (165, 23), (218, 62));                         // Route 15
        map.Line([78], (165, 77), (218, 62));                         // Route 16
        map.Area([142], 190, 54);                                     // Lost Hotel
        map.Area([82], 231, 48);                                      // Frost Cavern

        // East: Dendemille to Anistar, Couriway, and Snowbelle, and the Pokémon League above Victory Road.
        map.Line([84], (218, 62), (281, 80));                         // Route 17
        map.Area([140], 307, 78);                                     // Terminus Cave
        map.Line([88], (281, 80), (297, 96));                         // Route 18
        map.Line([92], (297, 96), (270, 117));                        // Route 19
        map.Line([96], (270, 117), (258, 158));                       // Route 20
        map.Area([98, 168], 258, 158);                                // Pokémon Village, with Unknown Dungeon
        map.Line([100], (270, 117), (234, 117));                      // Route 21
        map.Line([104], (234, 117), (234, 92));                       // Victory Road
        map.Area([104], 234, 117);
        map.Line([102], (234, 117), (196, 117));                      // Route 22

        // South: Lumiose down Route 4 to Santalune, and through Santalune Forest to Aquacorde and Vaniville.
        map.Line([20], (165, 77), (196, 117));                        // Route 4
        map.Line([16], (196, 117), (211, 134));                       // Route 3
        map.Area([14], 211, 134);                                     // Santalune Forest
        map.Line([12], (211, 134), (211, 155));                       // Route 2
        map.Connector((211, 155), (211, 179));                        // Route 1

        // West: Lumiose down Route 5 to Camphrier, and on to Parfum Palace, Cyllage, and Ambrette.
        map.Line([28], (165, 77), (131, 120));                        // Route 5
        map.Line([34], (131, 120), (94, 93));                         // Route 6
        map.Area([36], 94, 93);                                       // Parfum Palace
        map.Line([38], (131, 120), (71, 120));                        // Route 7
        map.Line([134], (71, 120), (56, 120));                        // Connecting Cave, solid as on the town map
        map.Area([134], 71, 120);
        map.Line([42], (56, 120), (72, 158));                         // Route 8
        map.Line([46], (72, 158), (116, 158));                        // Route 9
        map.Area([132], 116, 158);                                    // Glittering Cave

        // North-west: Cyllage up the coast to Geosenge, Shalour, and Coumarine, and back to Lumiose by Route 13.
        map.Line([50], (56, 120), (29, 100));                         // Route 10
        map.Line([54], (29, 100), (39, 83), (48, 76));                // Route 11
        map.Area([56], 39, 83);                                       // Reflection Cave
        map.Line([62], (48, 76), (110, 63));                          // Route 12
        map.Line([66], (110, 63), (165, 77));                         // Route 13
        map.Passage([112], (110, 63), (80, 38));                      // Azure Bay, dotted as on the town map
        map.Area([146], 80, 38);                                      // Sea Spirit's Den

        // Towns last, so they draw over the lines.
        map.Town([70], 165, 23);                                      // Laverre City
        map.Town([22, 138], 165, 77);                                 // Lumiose City, with Team Flare Secret HQ
        map.Town([76], 218, 62);                                      // Dendemille Town
        map.Town([86], 281, 80);                                      // Anistar City
        map.Town([90], 297, 96);                                      // Couriway Town
        map.Town([94], 270, 117);                                     // Snowbelle City
        map.Town([106], 234, 92);                                     // Pokémon League
        map.Town([18], 196, 117);                                     // Santalune City
        map.Town([10], 211, 155);                                     // Aquacorde Town
        map.Town([6], 211, 179);                                      // Vaniville Town
        map.Town([108], 240, 193);                                    // Kiloude City
        map.Town([30], 131, 120);                                     // Camphrier Town
        map.Town([40], 56, 120);                                      // Cyllage City
        map.Town([44], 72, 158);                                      // Ambrette Town
        map.Town([52], 29, 100);                                      // Geosenge Town
        map.Town([58, 60], 48, 76);                                   // Shalour City, with Tower of Mastery
        map.Town([64], 110, 63);                                      // Coumarine City

        return map.Build(320, 210);
    }

    private static RegionMap CreateAlola(bool isUltra)
    {
        var map = new Builder(scale: 0.4);
        map.MoveOrigin(-40, -120);

        // Positions follow the Sun and Moon town map of the whole region, a 2500 × 1500 image, at its own pixel
        // coordinates moved by the origin to leave out the empty sea. The town map is artwork with no route lines or
        // squares, so the lines follow its roads and are all solid, and places off the roads stand apart as dots near
        // where they're entered. Ultra Sun and Ultra Moon's island town maps have the same layout; they add Mahalo
        // Trail, the Trainers' School on Route 1, Sandy Cave, Dividing Peak Tunnel between Routes 7 and 8, and Team
        // Rocket's Castle in Aether Paradise, and have no encounters at the altars of Poni Island.
        int[] Ultra(int[] common, params int[] ultraOnly) => isUltra ? [.. common, .. ultraOnly] : common;

        // Melemele Island: Hau'oli City east along Route 1 to Iki Town, and round the north by Routes 2 and 3.
        map.Line(Ultra([6], 230), (720, 425), (1038, 425));           // Route 1 (Hau'oli Outskirts), with the Trainers' School
        map.Line([8], (1038, 425), (1038, 370), (860, 370), (860, 330)); // Route 1
        map.Line([10], (940, 370), (940, 214), (805, 214));           // Route 3
        map.Line([12], (720, 425), (673, 425), (673, 214), (805, 214)); // Route 2
        if (isUltra)
        {
            map.Line([28], (860, 330), (860, 282));                   // Mahalo Trail, up to the Ruins of Conflict
            map.Area([200], 1090, 470);                               // Sandy Cave, off Big Wave Beach
        }

        map.Area([46], 805, 194);                                     // Verdant Cavern
        map.Area([40], 880, 194);                                     // Melemele Meadow
        map.Area([42], 912, 176);                                     // Seaward Cave
        map.Area([30], 840, 262);                                     // Ruins of Conflict
        map.Area([14], 975, 258);                                     // Kala'e Bay
        map.Area([44], 707, 273);                                     // Berry Fields
        map.Area([38], 751, 327);                                     // Hau'oli Cemetery
        map.Area([34, 36], 999, 500);                                 // Ten Carat Hill
        map.Area([16], 1124, 560);                                    // Melemele Sea

        // Akala Island: Heahea City up Route 4 to Paniola Town, Route 5 north to Route 8, and Royal Avenue to Route 7.
        map.Connector((1477, 561), (1730, 561));                      // Heahea City's road to Hano Grand Resort
        map.Line([50], (1540, 561), (1540, 420), (1605, 420));        // Route 4
        map.Line([52], (1605, 420), (1605, 363), (1665, 363), (1665, 166)); // Route 5
        map.Line([54], (1665, 363), (1665, 561));                     // Route 6
        map.Connector((1665, 363), (1798, 363));                      // Royal Avenue
        if (isUltra)
        {
            map.Line([56], (1798, 363), (1798, 260));                 // Route 7
            map.Line([232], (1798, 260), (1798, 200));                // Dividing Peak Tunnel
            map.Line([58], (1798, 200), (1798, 166), (1605, 166));    // Route 8
        }
        else
        {
            map.Line([56], (1798, 363), (1798, 220));                 // Route 7
            map.Line([58], (1798, 220), (1798, 166), (1605, 166));    // Route 8
        }

        map.Area([78], 1640, 390);                                    // Paniola Ranch
        map.Area([86, 88], 1573, 285);                                // Brooklet Hill
        map.Area([90], 1640, 200);                                    // Lush Jungle
        map.Area([82], 1747, 276);                               // Wela Volcano Park
        map.Area([64], 1790, 590);                                    // Hano Beach

        // South Akala: Diglett's Tunnel down to Route 9 and Konikoni City, then Memorial Hill and Akala Outskirts.
        map.Line([100], (1578, 561), (1578, 650));                    // Diglett's Tunnel
        map.Line([60], (1578, 650), (1440, 650));                     // Route 9
        map.Line([76], (1440, 650), (1440, 717), (1557, 717));        // Memorial Hill
        map.Line([94], (1557, 717), (1610, 717));                     // Akala Outskirts
        map.Area([92], 1610, 640);                                    // Ruins of Life

        // Ula'ula Island: Malie City round the east by Routes 11, 12, and 13 to Tapu Village, and back north by
        // Routes 15, 16, and 17 to Po Town.
        map.Line([106], (2202, 960), (2090, 960));                    // Route 10
        map.Line([136], (2090, 960), (2090, 905));                    // Mount Hokulani
        map.Line([108], (2202, 960), (2384, 960));                    // Route 11
        map.Line([122], (2384, 960), (2384, 1209));                   // Route 12
        map.Line([112], (2384, 1209), (2110, 1209));                  // Route 13
        map.Line([146], (2110, 1209), (2110, 1045));                  // Mount Lanakila
        map.Line([126], (2110, 1209), (2110, 1300));                  // Route 14
        map.Line([116], (2110, 1209), (1970, 1209), (1970, 1070));    // Route 15
        map.Line([118], (1970, 1070), (1970, 1020));                  // Route 16
        map.Line([128], (1970, 1020), (1970, 960));                   // Ula'ula Meadow
        map.Line([120], (1970, 960), (1970, 900), (2014, 900), (2014, 823)); // Route 17
        map.Area([134], 2255, 915);                                   // Malie Garden
        map.Area([138], 2340, 1105);                                  // Blush Mountain
        map.Area([110], 2410, 1240);                                  // Ula'ula Beach
        map.Area([124], 2190, 1150);                                  // Haina Desert
        map.Area([140], 2200, 1040);                                  // Ruins of Abundance
        map.Area([142, 144], 2033, 974);                              // Lake of the Sunne and Lake of the Moone
        map.Area([150], 2140, 1260);                                  // Thrifty Megamart (Abandoned Site)

        // Poni Island: Seafolk Village north through Poni Wilds and along Ancient Poni Path, up Vast Poni Canyon, and
        // east through Poni Grove and Poni Plains to Poni Gauntlet.
        map.Line([158], (234, 816), (234, 728));                      // Poni Wilds
        map.Line([160], (234, 728), (300, 728), (300, 776), (420, 776)); // Ancient Poni Path
        map.Line([174], (365, 776), (365, 600));                      // Vast Poni Canyon
        map.Line([162], (420, 776), (420, 805), (445, 805));          // Poni Breaker Coast
        map.Line([164], (420, 776), (474, 776));                      // Poni Grove
        map.Line([166], (474, 776), (474, 620));                      // Poni Plains
        map.Line([170], (474, 620), (474, 552), (400, 552));          // Poni Gauntlet
        if (!isUltra)
        {
            map.Area([176, 178], 322, 555);                           // Altar of the Sunne and Altar of the Moone
        }

        map.Area([180], 465, 812);                                    // Ruins of Hope
        map.Area([156], 450, 650);                                    // Poni Meadow
        map.Area([168], 520, 620);                                    // Poni Coast
        map.Area([182], 437, 590);                                    // Resolution Cave
        map.Area([184], 95, 790);                                     // Exeggutor Island

        // Towns last, so they draw over the lines.
        map.Town([20, 18, 22], 720, 425);                             // Hau'oli City
        map.Town([24], 860, 330);                                     // Iki Town
        map.Town([70], 1477, 561);                                    // Heahea City
        map.Town([68], 1605, 420);                                    // Paniola Town
        map.Town([72], 1440, 650);                                    // Konikoni City
        map.Town([132, 192], 2202, 960);                              // Malie City, with the Outer Cape
        map.Town([114], 2110, 1209);                                  // Tapu Village
        map.Town([130], 2014, 823);                                   // Po Town
        map.Town([154], 2110, 1045);                                  // Pokémon League
        map.Town([172], 234, 816);                                    // Seafolk Village
        map.Town(Ultra([188], 224), 990, 880);                        // Aether Paradise, with Team Rocket's Castle

        return map.Build(2420, 1230);
    }

    /// <summary>
    /// Collects the lines and stops of a map.
    /// </summary>
    /// <param name="scale">
    /// The factor that every coordinate, and the map's size, is multiplied by, so that a small town map screenshot
    /// gives the map enough room for its dots and lines.
    /// </param>
    private sealed class Builder(double scale = 1)
    {
        private readonly List<RegionMapLine> lines = [];
        private readonly List<RegionMapStop> stops = [];
        private (double X, double Y) origin;

        /// <summary>
        /// Moves every point drawn from now on by the given offset, so that a panel can use its town map's own
        /// coordinates.
        /// </summary>
        /// <param name="x">The horizontal offset.</param>
        /// <param name="y">The vertical offset.</param>
        public void MoveOrigin(double x, double y) => origin = (x, y);

        public void Line(int[] locationIds, params (double X, double Y)[] points) => Add(locationIds, points, isPassage: false);

        public void Passage(int[] locationIds, params (double X, double Y)[] points) => Add(locationIds, points, isPassage: true);

        public void Connector(params (double X, double Y)[] points) => Add([], points, isPassage: false);

        public void Area(int[] locationIds, double x, double y) => stops.Add(new RegionMapStop(locationIds, Moved(x, y), false));

        public void Town(int[] locationIds, double x, double y) => stops.Add(new RegionMapStop(locationIds, Moved(x, y), true));

        public RegionMap Build(double width, double height) => new(width * scale, height * scale, lines.ToArray(), stops.ToArray());

        private void Add(int[] locationIds, (double X, double Y)[] points, bool isPassage) =>
            lines.Add(new RegionMapLine(locationIds, points.Select(point => Moved(point.X, point.Y)).ToArray(), isPassage));

        private MapPoint Moved(double x, double y) => new((x + origin.X) * scale, (y + origin.Y) * scale);
    }
}
