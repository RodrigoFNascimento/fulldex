---
name: region-maps
description: 'Draw or fix a FullDex region map for the Area tab: the subway-style schematic of a game''s region that highlights where a species is found. Use when adding a map for another game (FireRed and LeafGreen, Ruby and Sapphire, Emerald, Diamond and Pearl, Platinum, HeartGold and SoulSilver, Black and White), moving a town, route, or area on an existing map, or checking a map against in-game town map screenshots. Covers the drawing rules, the screenshot workflow, the region map tools, location numbers, and the shared map tests.'
---

# Region maps

FullDex draws one schematic, subway-style map per region for the Area tab. The places where the selected species is found light up in the accent color. The [UI design notes](../../../docs/ui-design.md#region-map) record what the map shows, and the [roadmap](../../../docs/roadmap.md#region-maps) tracks which games have one. Black 2 and White 2 were the first. Use their layout in `src/FullDex.Infrastructure/SchematicRegionMaps.cs` as the model.

## Rules

These were settled with the project owner while drawing Black 2 and White 2, and HeartGold and SoulSilver. Don't re-decide them.

- **Follow the in-game town map.** Take positions and connections from a screenshot of the game's own town map, not from fan maps or wikis. A remake or sequel has its own town map, so start from its screenshot even when the roadmap says the map is adapted from another game's. Omega Ruby and Alpha Sapphire's Hoenn differs from Ruby and Sapphire's in shape and in which places have squares. Draw them in FullDex's own style: straight lines, plain circles and dots. Never copy, trace, or commit the game's artwork.
- **Straighten the layout around the towns.** The in-game town map draws towns as large squares, but FullDex draws them as dots on the lines. Routes that meet at a town's square meet at its dot, and routes that pass through a town go straight through it: Routes 41 and 47 are one line with Cianwood City in the middle, and Routes 34 and 35 are one line with Goldenrod City in the middle. Keep lines horizontal or vertical, and put towns that share a row or column on the in-game map on the same line. Keep the in-game map's turns only where its routes really turn. The result should still sit on the in-game squares when you run `compare`.
- **No names on the map.** The in-game town map has none either. The list below the map names the places.
- **Towns and places with encounters only.** Draw every town, with or without encounters. Draw any other place only if FullDex lists encounters there. Leave out places without encounters, such as story-only buildings, event places, and item-only places.
- **A place without a square lights up where it's entered from.** When the town map has no square for a place, but you enter it from a route or town that the map does show, add its location number to that line or stop. For example, in Omega Ruby and Alpha Sapphire, Desert Ruins lights up Route 111, Ancient Tomb and Scorched Slab light up Route 120, and Team Aqua Hideout lights up Lilycove City.
- **Places reached from nothing on the map stay in the list only.** For example, Nature Preserve is reached only by plane, Hidden Grottos share one location number, and the Mirage spots move from day to day or are reached only by soaring. Add them to the test's left-out list (see Tests).
- **Areas stand apart from the lines.** Draw an area as a dot with no line to it, unless the in-game map draws a line to it.
- **Dotted or solid follows the in-game map.** Draw a line dotted exactly where the in-game town map draws it dotted, and solid everywhere else, whatever the place is. For example, Unova's town maps dot underground passages such as Clay Tunnel, while Kalos's dots Azure Bay, a water route, and draws Connecting Cave solid. Don't decide from the kind of place.
- **Connectors.** A bridge or path with no encounters, which joins routes that do have them, is a `Connector` with no location numbers. It draws gray and never lights up.
- **Merge sub-areas.** Give a place every location number that belongs to it. For example, Mistralton Cave is `[54, 74]` because Guidance Chamber is inside it, and Clay Tunnel includes the Underground Ruins and its chambers.
- **A town that differs between paired games** goes on one stop with both numbers, for example White Forest and Black City as `[51, 50]`.

## Workflow

Each step is cheap if done in order. Most of the Black 2 and White 2 cost came from confirming placements one screenshot at a time, so batch the questions.

1. **List what must be on the map.** Run `places <game>` (see Tools). It lists every place with encounters, with its location number and species count. Everything on it must end up on the map, in a town, or on the test's left-out list.
2. **Get one clean screenshot** of the in-game town map. Look in `design-references/<game>/` first, because the project owner may already have added one, sometimes with an annotated map of the region. Otherwise ask them for one, and save it under the ignored `design-references/<game>/` folder, and keep it there until the map is done, because `compare` needs it. Its pixel size becomes the map's coordinate space, for example `map.Build(1275, 835)` for a 1275 × 835 screenshot, so positions can be read straight from it.
3. **Label the screenshot.** Find the centres of the squares and circles with `circles`, once for each fill color, rather than reading them by eye, and read line bends from a copy made with `enlarge` and a grid. Write each point as `<number> <x> <y>` to a points file in the scratchpad. Run `labels` to number them on the screenshot, and send the image to the project owner. Ask them to reply with which place each number is, for example "7 = Rock Tunnel", or to give you an annotated map of the region that names the places. Use an annotated map, such as a fan-made one, only to name the numbered points; positions still come from the in-game screenshot. If an annotated map is already in the folder, name the points from it yourself, and ask the project owner only about the ones it doesn't settle. Ask for a cursor screenshot only for the few numbers that are still unnamed. When a number has no encounters, it stays off the map.
4. **Draw the layout** in `SchematicRegionMaps.cs`, with one `Create<Region>` method per region and a comment naming each line and stop. Draw lines first and towns last, so towns draw on top.
5. **Check it.** Run `compare` to draw the map over the screenshot, and look at the result. Every circle and dot should sit on its in-game square. Run `preview` for two or three species with many places to see the highlight.
6. **Run the map tests** (see Tests) and fix anything they report.
7. **Update the docs.** Check the game in the [roadmap](../../../docs/roadmap.md#region-maps), and add anything new about the map to the [UI design notes](../../../docs/ui-design.md#region-map).

## Tools

`tools/FullDex.RegionMapTools` is a console project in the solution. Run it from the repository root:

```powershell
dotnet run --project tools/FullDex.RegionMapTools -- places Black2White2
dotnet run --project tools/FullDex.RegionMapTools -- locations Black2White2 cave
dotnet run --project tools/FullDex.RegionMapTools -- preview Black2White2 550 <scratchpad>/basculin.png
dotnet run --project tools/FullDex.RegionMapTools -- compare Black2White2 design-references/bw2/unova-region-map-a.png <scratchpad>/compare.png
dotnet run --project tools/FullDex.RegionMapTools -- labels design-references/bw2/unova-region-map-a.png <scratchpad>/points.txt <scratchpad>/labels.png
dotnet run --project tools/FullDex.RegionMapTools -- circles design-references/xy/Kalos.png "#0FB4FF"
dotnet run --project tools/FullDex.RegionMapTools -- enlarge design-references/xy/Kalos.png 4 <scratchpad>/kalos-grid.png 10
```

- `places <game>` lists every place with encounters, its species count and some species numbers, and whether the map shows it as a town, a place, or is `MISSING` it.
- `locations <game> [text]` lists the generation's location numbers and names, optionally filtered by name.
- `preview <game> <species> <out.png> [width]` draws the map with a species' places highlighted. Species `0` highlights nothing.
- `compare <game> <screenshot.png> <out.png>` draws the map over the screenshot at the map's coordinates. Add `<x> <y>` to place a screenshot of one part of the region unscaled at that point instead, for a map drawn from several town maps, such as Johto and Kanto.
- `labels <screenshot.png> <points.txt> <out.png>` numbers points on a screenshot. Lines starting with `#` are comments.
- `circles <screenshot.png> <#rrggbb> [tolerance]` lists the centre and pixel count of each patch of a color, such as the fill of the town map's circles. Each channel may differ from the color by the tolerance, 40 by default. Circles of one kind have about the same pixel count, so a patch much smaller is usually a partly matched circle or a line end. On the X and Y town map, towns are `#0FB4FF` and places are `#D27A34`.
- `enlarge <screenshot.png> <factor> <out.png> [grid]` enlarges a screenshot with nearest-neighbor scaling, which `compare` needs for a small screenshot drawn with a builder scale. A grid spacing, in screenshot pixels, adds a numbered grid for reading positions.

`<game>` is a `GameFamily` value. Write output images to the scratchpad, never to the repository. When you add a game family, add it to `GetGeneration` in `tools/FullDex.RegionMapTools/Program.cs`, or `places` and `locations` can't name its places.

## Game data

- **Location numbers differ in every generation.** Always look them up with `locations` for the game you're drawing. Don't reuse numbers from another generation. Red, Blue, and Yellow are the exception: PKHeX.Core numbers their wild encounters like FireRed and LeafGreen, so their map uses the same numbers. Their gifts, one-time encounters, and in-game trades have location 0 in PKHeX.Core and get their place from `GenerationOneLocations`. Gold, Silver, and Crystal use their own Generation II numbers, but PKHeX.Core gives their in-game trades a location that names no place and puts the roaming legendary Pokémon on Route 29, so `GenerationTwoLocations` gives them their places.
- **Names can carry a version suffix** such as "Victory Road (B2/W2)". The map has no names, so it doesn't matter there, but use the number, not the name, to tell places apart.
- **Some places have a story event but no encounters.** For example, the Lake Guardians' event starts at Cave of Being, but you catch them in Nacrene City, Celestial Tower, and on Route 23, where the game data puts them. Trust `places`, not memory.
- **Special locations**, such as in-game trades, aren't places. They start at 2000 in Generation IV and 30000 in Generation V, and the tests ignore everything from 2000 up.
- **Only towns may carry numbers without encounters.** A town can keep a sub-area that has no encounters, such as Hau'oli City's Marina, but the tests fail on any other place that does, such as the Totem's Den of Wela Volcano Park.
- **Which game made the save.** Emerald saves and the Generation V saves of Black, White, Black 2, and White 2 record it, so the Area tab shows only that game's encounters. FireRed and LeafGreen, Ruby and Sapphire, Diamond and Pearl, and HeartGold and SoulSilver saves don't, so both games' encounters light up.
- **Per-game notes for the maps still to draw:**
  - Red, Blue, and Yellow use `CreateKanto`, which shares `DrawKanto` with FireRed and LeafGreen, without the Sevii Islands, because their town map has the same towns, places, and connections. Gold, Silver, and Crystal use `CreateGameBoyJohtoAndKanto`, with the positions of the HeartGold and SoulSilver map and the Generation II location numbers, without the places only the remakes have. Following their own town map, Dragon's Den has a dot of its own above Blackthorn City, the Power Plant has a dot on Route 10, and Routes 40, 41, 20, and 21 are dotted. The named points of both Game Boy town maps are in `design-references/rby/points.txt` and `design-references/gsc/points.txt`, in the screenshots' pixel coordinates.
  - FireRed and LeafGreen have Kanto and the Sevii Islands, which the game shows as four town maps. `CreateKantoAndSeviiIslands` draws each as a panel of one map, at the screenshot's own coordinates moved by `MoveOrigin`. GBA town maps are 240 × 160 with 8-pixel squares, so read positions from a copy made with `enlarge <screenshot> 4 <out.png> 8`, and use `new Builder(scale: 4)` so the dots and lines have room. To check a panel, enlarge its screenshot four times with `enlarge` and run `compare` with the panel's origin times four, for example `compare FireRedLeafGreen <kanto4.png> <out.png> -144 -112`. Ruby, Sapphire, and Emerald can use the same approach. Generation III numbers its in-game trades 254, so the test leaves that number out.
  - Ruby, Sapphire, and Emerald share `CreateHoenn`, drawn from a Ruby and Sapphire town map in `design-references/rse/`. Like Kanto, it uses `new Builder(scale: 4)` at the 240 × 160 screenshot's coordinates, moved by `MoveOrigin(-4, -12)` to leave out the empty sea. To check it, enlarge the screenshot four times with `enlarge` and run `compare RubySapphireEmerald <hoenn4.png> <out.png> -16 -48`. Emerald adds the Battle Frontier, which the Ruby and Sapphire town map doesn't show, so it's a dot south of Route 130 that lights up only for Emerald encounters.
  - Diamond, Pearl, and Platinum share `CreateSinnoh`, which adds Platinum's own places, such as Distortion World, only for Platinum, because the tests fail on a place a game has no encounters at. Its coordinates are the screenshot's minus its empty 96-pixel left margin, so compare it with `compare Platinum <screenshot.png> <out.png> -96 0`.
  - HeartGold and SoulSilver have Johto and Kanto, which the game shows as two maps. FullDex draws them as one, with Kanto 430 to the right so that Tohjo Falls is the same point on both. Generation IV special locations start at 2000.
  - Black and White share Unova's shape with Black 2 and White 2, but many places differ. Start from a new screenshot.
  - X and Y share `CreateKalos`, drawn from a 320 × 210 screenshot of the lower-screen town map in `design-references/xy/`, with `new Builder(scale: 3)`. To check it, enlarge the screenshot three times with `enlarge` and run `compare XY <kalos3.png> <out.png>`. Generation VI numbers its in-game trades from 30000, like Generation V.
  - Omega Ruby and Alpha Sapphire use `CreateUpdatedHoenn`, drawn from a 320 × 210 screenshot of the lower-screen town map in `design-references/oras/` with `new Builder(scale: 3)`, like Kalos. Towns are the pink squares (`circles ... "#F05070"`) and places the green ones (`"#00FF00"`). To check it, enlarge the screenshot three times and run `compare OmegaRubyAlphaSapphire <oras3.png> <out.png>`. Places without a square, such as the Regi chambers and the team hideouts, carry their number on the route or town they're entered from. The Mirage spots and soaring in the sky are on the test's left-out list.
  - Sun and Moon use `CreateAlola`, drawn from a 2500 × 1500 image of the whole-region town map in `design-references/sm/`, with `new Builder(scale: 0.4)` and `MoveOrigin(-40, -120)` to leave out the empty sea. That town map is artwork with no route lines or squares, so `circles` finds nothing. Follow its roads instead, and name the places from the annotated map in the same folder. To check it, shrink the image to 1000 × 600 (see Working tips) and run `compare SunMoon <alola.png> <out.png> -16 -48`.
  - Ultra Sun and Ultra Moon share `CreateAlola` with Sun and Moon, through its `isUltra` flag, because their island town maps in `design-references/usum/` have the same layout. They add Mahalo Trail, a line from Iki Town; Sandy Cave, a dot off Big Wave Beach; and Dividing Peak Tunnel, between Routes 7 and 8. The Trainers' School lights up Route 1 and Team Rocket's Castle lights up Aether Paradise. The altars of Poni Island have no encounters in Ultra Sun and Ultra Moon, so they're drawn for Sun and Moon only. Ultra Deep Sea, Ultra Megalopolis, Megalo Tower, and the Ultra Space worlds are on the test's left-out list. Check it with `compare UltraSunUltraMoon`, like Sun and Moon.

## Tests

`tests/FullDex.Infrastructure.Tests.Integration/SchematicRegionMapTests.cs` runs the same checks on every game with a map. When you add a map, add the game to `MappedGames` with the location numbers it leaves out on purpose. `Every_game_with_a_map_is_checked` fails until you do. The checks are:

- every point is inside the map, and every line has a start and an end
- the map shows exactly the places with encounters, apart from the ones left out on purpose
- the map has towns

Run them with:

```powershell
dotnet test tests/FullDex.Infrastructure.Tests.Integration/FullDex.Infrastructure.Tests.Integration.csproj --filter "FullyQualifiedName~SchematicRegionMapTests"
```

## Code map

- `src/FullDex.Application/RegionMap.cs`: the map records. `RegionMapLine.IsPassage` draws a line dotted.
- `src/FullDex.Infrastructure/SchematicRegionMaps.cs`: the layouts and their builder, with `Line`, `Passage`, `Connector`, `Area`, and `Town`.
- `src/FullDex.Desktop/Controls/RegionMapView.cs`: draws a map and scales it to the panel width.
- `src/FullDex.Desktop/Pokedex/Details/SpeciesAreaMap.cs`: pairs a map with the location numbers to highlight.

## Working tips

- Write long scripts to a file in the scratchpad and run the file. Inline shell heredocs break on code with apostrophes.
- Python imaging libraries aren't installed. Use `circles`, `enlarge`, `compare`, and `labels` to work with images. To crop or shrink a large screenshot, which the tools can't do, use a PowerShell script in the scratchpad that loads `System.Drawing`, and declare its parameters as `[int]` so the coordinates aren't joined as strings.
- Read a screenshot once and note the coordinates you need, rather than reading it again.
- To check which route or town a place without a square is entered from, read its Serebii Pokéarth page, such as `https://www.serebii.net/pokearth/alola/sandycave.shtml`. Bulbapedia refuses automated fetches with HTTP 403. Positions still come from the in-game town map.
