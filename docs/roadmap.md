# Roadmap

This roadmap records implementation order, not a promise of feature completeness.

## Foundation

- [x] Establish domain, application, infrastructure, desktop, and test projects.
- [x] Add Avalonia desktop shell.
- [x] Define the parser boundary.
- [x] Add dependency composition and user-facing error handling.

## Save support

- [x] Define supported GBA save revisions and detection rules. See [GBA save support](gba-save-support.md).
- [x] Implement Generation III GBA detection, structural validation, and Pokédex progress extraction. See [GBA save support](gba-save-support.md).
- [x] Define and implement supported Nintendo DS save revisions, including Generation IV and Generation V. See [Nintendo DS save support](nds-save-support.md).
- [x] Implement validated block and bitfield readers through the infrastructure adapter.
- [x] Map seen and caught flags to domain progress.
- [x] Add synthetic and legally distributable test fixtures.

## Reference data

- [x] Choose JSON for the first schema. JSON keeps the initial static reference data readable, diffable, and dependency-free; move to SQLite if query volume or dataset size requires indexed storage.
- [x] Add provenance-aware import and validation.
- [x] Add an external wiki-style mapping boundary.

The JSON schema, the importer, and the mapping boundary were removed in December 2026, because nothing used them: game data comes from PKHeX.Core and PokéAPI. See [architecture](architecture.md#reference-data).

## Desktop experience

- [x] Add file selection and drag-and-drop.
- [x] Add progress summary and species-state views.
- [x] Add unsupported-format and malformed-file diagnostics.
- [x] Add accessibility, localization, and platform packaging checks. See [desktop quality checks](desktop-quality-checks.md).
- [x] Display externally hosted PokéSprite assets with documented attribution.
- [x] Log unexpected errors, tell the player about them, and link to a bug report form. See [UI design](ui-design.md#unexpected-errors-and-bug-reports).

## Pokédex-style interface

The desktop interface takes its look from the Black 2 and White 2 Pokédex and adapts it to a modern desktop app. See [UI design](ui-design.md) for the design direction and decisions. The [interface redesign](#interface-redesign) replaces this look.

- [x] Apply a Pokédex-inspired theme to the species list, with a selected-species detail panel.
- [x] Add an option to show or hide unseen species, hidden by default.
- [x] Add species search by name or number, and seen/caught filters, in a bottom bar styled after the game's search mode.
- [x] Remember the "Show unseen Pokémon" setting between launches. See [UI design](ui-design.md#preferences).
- [x] Show readable platform names in the top bar, for example "Nintendo DS" instead of "NintendoDs".
- [x] Add a regional Pokédex view next to the national list, with regional numbering retrieved from PokéAPI at runtime. See [UI design](ui-design.md#regional-pokédex).
- [x] Show the Pokédex entry of caught species in the info card: category, types, height, weight, and description, retrieved from PokéAPI at runtime. See [UI design](ui-design.md#species-info).

## Species reference data

Each entry adds wiki-style data that the games don't show in their Pokédex, adapted to the [UI design](ui-design.md) theme. The data matches the save's game, and a section is hidden when that game doesn't have the data. Per-game values come from the tables bundled with PKHeX.Core where it has them, because PokéAPI mostly returns current-generation values. Item, move, and location names come from the localized text bundled with PKHeX.Core, because the games number items and locations differently in each generation and PokéAPI can't look them up by those numbers. Ability names, move power where PKHeX.Core doesn't have it, and Pokédex descriptions come from PokéAPI at runtime. Record each source in the [legal and data policy](legal-and-data.md) when the entry is implemented.

- [x] Add the species detail tabs and the "Show all species data" option described in [UI design](ui-design.md#species-reference-data), and remember the option between launches.
- [x] Show base stats, with their total.
- [x] Show type effectiveness against the species, using the type chart of the save's generation.
- [x] Show abilities, including the hidden ability in Generation V games only.
- [x] Show catch rate, EV yield, base experience yield, leveling rate, and base friendship.
- [x] Show gender ratio, or genderless.
- [x] Show breeding data: egg groups and hatch time in steps, using the step count of the save's generation.
- [x] Show the evolution chain with methods, limited to species and methods that exist in the save's game.
- [x] Show the learnset for the save's game: level-up, TM and HM, egg, and tutor moves, with the level or machine number, move name, type, category, and power. Move type, category, and power match the save's generation.
- [x] Show game locations as a list of areas and encounter methods for the save's game, without a map.
- [x] Show encounter rates and their conditions in the Area tab: time of day, season, swarms, the Poké Radar, a GBA cartridge in the DS slot, the Pokégear radio, and Generation V shaking grass, dust clouds, and rippling water. The rates come from PokéAPI at runtime, because the PKHeX.Core tables don't record when their slots apply.

## Region maps

Each entry adds a schematic, subway-style map of the game's region to the Area tab, as described in [UI design](ui-design.md#region-map). Games that share a region and its town map share one entry.

- [x] FireRed and LeafGreen: Kanto and the Sevii Islands.
- [x] Ruby and Sapphire: Hoenn.
- [x] Emerald: Hoenn, with the Battle Frontier.
- [x] Diamond and Pearl: Sinnoh.
- [x] Platinum: Sinnoh.
- [x] HeartGold and SoulSilver: Johto and Kanto.
- [x] Black and White: Unova.
- [x] Black 2 and White 2: Unova.

## Code health

Each item improves the desktop app on its own and also makes a future port easier. Work that only a port needs isn't listed here. See [ADR 0002](adr/0002-desktop-only-until-a-port-is-planned.md) for the decision and [other platforms](platform-ports.md) for the assessment. Keep each item to its simplest version.

- [x] Add continuous integration that runs `dotnet build` and `dotnet test` on Windows, Linux, and macOS, because the desktop project publishes for all three.
- [x] Move `PokeApiRegionalPokedexProvider` and `PokeApiSpeciesDetailsProvider` onto `PokeApiResourceCache`, so that one file cache replaces their own copies of the read, write, and cleanup logic. Keep the cache file-based.
- [x] Add full keyboard navigation: arrow keys through the species list and detail tabs, consistent Enter and Esc behavior, a logical tab order, and visible focus styles. Extend the existing key handling in `MainWindow` without an input-action layer.
- [x] Make information that appears only on hover or in a tooltip available without hovering.
- [x] Review the responsibilities of `MainWindowViewModel` and move those that belong to a detail tab into that tab's view model.
- [x] Add a release workflow that runs on a version tag, tests the solution, publishes a self-contained package for each runtime identifier, and creates a draft GitHub release with checksums and notes from the Conventional Commits. See [releases](desktop-quality-checks.md#releases).
- [x] Update FullDex from its GitHub releases: check on startup or from the settings menu, and install the new version on Windows and Linux. See [updates](ui-design.md#updates).
- [ ] Keep downloaded sprites on disk, so that they show without internet after they've loaded once, as PokéAPI data does. Update the sprite entries of the [legal and data policy](legal-and-data.md#third-party-credits) with it.
- [ ] Check FullDex with a controller mapped to keys, on a 1280 × 800 screen at the 150% interface size, and in a full-screen session without a desktop, such as the Steam Deck's gaming mode: opening a save, the menus, and typing in the search box. Add controller code only if mapped keys aren't enough.

Add a way to download a game's data and sprites in advance only if keeping what was already shown isn't enough for playing without internet. Add a bundled font only if the Linux or macOS builds render text poorly, and a stacked layout for narrow windows only if the 760-pixel minimum width gets in the way.

## Nintendo 3DS games

Support for the mainline Nintendo 3DS games: X and Y, Omega Ruby and Alpha Sapphire, Sun and Moon, and Ultra Sun and Ultra Moon. PKHeX.Core reads their saves and bundles their per-game data, and PokéAPI has their Pokédex entries, move data, and regional Pokédexes. The species keep the PokéSprite pixel-art sprites, which already cover every species of these games, so the look doesn't change. 3D models aren't used, because they have no documented redistribution terms.

### Groundwork

- [x] Separate the game family from its regional Pokédex, so that one family can have several regional Pokédexes. Kalos has three (Central, Coastal, and Mountain), and Alola has the Alola Pokédex and four island Pokédexes. Today `RegionalPokedex` also identifies the game in the type chart, learnsets, locations, evolutions, personal tables, PokéAPI version groups, view options, and region maps.
- [x] Let the Pokédex view selector list more than one regional Pokédex, for example National, Central Kalos, Coastal Kalos, and Mountain Kalos.
- [x] Add the Generation VI type chart, with the Fairy type and without Steel resisting Ghost and Dark.
- [x] Strip accents from PokéSprite names, so that Flabébé loads `flabebe.png`.
- [x] Define the supported Nintendo 3DS save families, sizes, and detection rules in a support contract, add a Nintendo 3DS platform, and document which save file users open. See [Nintendo 3DS save support](3ds-save-support.md).

### Save support and species data

Each entry reads the family's saves, maps its seen and caught flags, records which game of the pair created the save, and wires the species reference data of that game: base stats, abilities, training and breeding values, learnsets, evolutions with their methods, and game locations with their encounter methods.

- [x] X and Y, including hordes, ambush encounters, and the evolution methods new in Generation VI, such as affection, holding the console upside down, rain, and a Dark-type party member. Friend Safari depends on the player, so it's left out.
- [x] Omega Ruby and Alpha Sapphire, including DexNav and hidden encounters.
- [x] Sun and Moon, including SOS and Island Scan encounters, and the game-specific evolutions of Cosmoem and Rockruff. Species with an Alolan form show that form's data and sprite, as decided in the [UI design](ui-design.md#decisions).
- [x] Ultra Sun and Ultra Moon, including Ultra Wormhole encounters and the expanded move tutors.

### Region maps

- [x] X and Y: Kalos.
- [x] Omega Ruby and Alpha Sapphire: Hoenn.
- [x] Sun and Moon: Alola, with its four islands.
- [x] Ultra Sun and Ultra Moon: Alola.

## Game Boy and Game Boy Color games

Support for the mainline Game Boy and Game Boy Color games: Red, Blue, and Yellow, and Gold, Silver, and Crystal. PKHeX.Core reads their saves, including Japanese, Korean, and Nintendo 3DS Virtual Console saves, and bundles their personal tables, learnsets, evolutions, and encounters. PokéAPI has their Pokédex entries, move data, encounter rates, and the Kanto and original Johto Pokédexes. The species keep the PokéSprite sprites, so the look doesn't change.

Red and Blue, Yellow, Gold and Silver, and Crystal are four game families, because their learnsets, encounters, and personal tables differ, as Diamond and Pearl differ from Platinum. Saves record Yellow and Crystal apart from the other games, but don't record Red from Blue or Gold from Silver.

### Groundwork

- [x] Define the supported Red, Blue, and Yellow save families, sizes, and detection rules in a support contract, add the Game Boy platform, and document which save files users open. See [Game Boy save support](gb-save-support.md).
- [x] Extend the support contract to Gold, Silver, and Crystal, and add the Game Boy Color platform. International Gold, Silver, and Crystal saves are `0x8000` bytes, like Red, Blue, and Yellow saves and Japanese Pokémon Stadium saves, so detection rejects Stadium saves. Japanese and Korean Gold, Silver, and Crystal saves are `0x10000` bytes, and each size is also accepted with an emulator's real-time clock footer.
- [x] Build synthetic Red, Blue, and Yellow save fixtures. A blank save that PKHeX.Core creates isn't detected when it's read back, so the fixtures add the end markers of the party and current box lists before PKHeX.Core writes the checksum.
- [x] Build synthetic Gold, Silver, and Crystal save fixtures. A save that PKHeX.Core creates from scratch has the Japanese length, so the fixtures build international saves on a `0x8000`-byte buffer.
- [x] Convert the type numbers of the Generation I and II personal tables, which use the games' internal numbering (Electric is 23), to `PokemonType`.
- [x] Add the Generation I type chart: no Steel or Dark types, Bug and Poison super effective against each other, Ghost with no effect on Psychic, and Ice dealing regular damage to Fire.
- [x] Show the single Special stat of Generation I in the Stats tab, and count it once in the total.
- [x] Hide the data that Red, Blue, and Yellow don't have, instead of showing values from the personal tables: abilities, gender, egg groups, hatch time, base friendship, and the EV yield, which these games replace with stat experience. The Generation I tables report every species as genderless.
- [x] Hide the abilities and the EV yield of Gold, Silver, and Crystal, which these games don't have either.
- [x] Show one Pokédex view when the regional Pokédex numbers species like the national one, as the Kanto Pokédex of Red, Blue, and Yellow does.

### Save support and species data

Each entry reads the family's saves, maps its seen and caught flags, and wires the species reference data of that game: base stats, training and breeding values, learnsets, evolutions with their methods, and game locations with their encounter methods. Gifts and static encounters of Generation I have no location number, so they need a location of their own.

- [x] Red and Blue, with the Kanto Pokédex, TMs and HMs, trade and stone evolutions, Safari Zone, fishing, gift, Game Corner, and in-game trade encounters. Japanese saves are read too, but the Area tab lists the encounters of international Red and Blue, not Japanese Blue's.
- [x] Yellow, including the starter Pikachu, and the catch rates, learnsets, encounters, and in-game trades that differ from Red and Blue. PKHeX.Core has no Yellow encounter for the gift Bulbasaur, Charmander, and Squirtle, so the Area tab doesn't list them.
- [x] Gold and Silver, with the original Johto Pokédex, the Generation II type chart, time-of-day encounters, Headbutt trees, Rock Smash, swarms, the Bug-Catching Contest, egg moves, and the evolution methods new in Generation II, such as friendship, time of day, trading with a held item, and Tyrogue's stats. Which Headbutt trees have rarer species depends on the player's Trainer ID, so those trees are left out. The PKHeX.Core Generation II evolution table lists friendship, time-of-day, held-item, and stat evolutions as plain levels or trades, so these games read the Generation III table, limited to their 251 species.
- [x] Crystal, including its move tutors and its own encounters and level-up moves.

### Region maps

- [x] Red, Blue, and Yellow: Kanto, adapted from the FireRed and LeafGreen map without the Sevii Islands.
- [x] Gold, Silver, and Crystal: Johto and Kanto, adapted from the HeartGold and SoulSilver map without the places that only the remakes have, such as the Safari Zone and Routes 47 and 48.

## Interface redesign

Each item builds part of the approved [redesign](ui-design.md#redesign) and updates the sections of [UI design](ui-design.md) it changes. Each one works in the light and dark themes and at the 760 × 520 minimum window size.

- [x] Move every color to a named token with a light and a dark value, and switch the views to `DynamicResource`. Add a settings menu to the top bar with the theme (System, Light, or Dark, with System by default) and the two spoiler options, which leave the top bar. Remember the theme in `preferences.json`.
- [x] Restyle the Pokédex screen: the red shell and black title tab, the detail card with the overlapping sprite, the underlined detail tabs, the segmented stat bars, the angled rows with pixel markers and the new selection, the "NEW" tag, the type badge colors, the shared message style, and the focus ring.
- [x] Rework the top bar and the list toolbar: the progress readout, the save button and its menu with the path, game choice, recent saves, and Open another save, the Pokédex view drop-down, the search box and state buttons above the list, filter chips in place of the filter drop-downs, a menu with Export missing species, and a status line in place of the bottom bar. Decide where the Sort drop-down goes.
- [x] Add a grid view, with a switch between list and grid, arrow keys in all four directions, and a virtualized grid. See [UI design](ui-design.md#grid-view).
- [x] Add navigation between the Pokédex and a new Planner screen. Move the planner goals and rewards from the Goal drop-down to the Planner, with the region map, the place list, and the species list side by side, and a Turn on button in the hidden-species note.
- [x] Redesign the welcome screen, with the found saves as cards, and add an overlay while a file is dragged over the window.
- [x] Adapt the rest of the layout to small windows: the narrower detail panel, the sprite inside the card in short windows, the state drop-down, and the rows without type badges. The compact top bar and the Planner's stacked map came with the Planner screen, because the navigation and the side-by-side Planner didn't fit at the 760-pixel minimum without them.
- [x] Add an app icon for the window and the Windows executable, with pixel-art small sizes and a vector master. See [UI design](ui-design.md#app-icon).

## Ease of use

Help for players who don't know what a save file is or what the app's words mean, without leaving the app.

- [x] Explain on the welcome screen what a save file is and where to find it. See [UI design](ui-design.md#welcome-screen).
- [x] Say what a file that can't be opened is, such as a game or a save state, and what to do next. See [UI design](ui-design.md#files-that-cant-be-opened).
- [x] Add help inside the app, in English and Spanish, that works without a connection. See [UI design](ui-design.md#help).
- [x] Explain the seen and caught markers on the Pokédex screen and in the help. See [UI design](ui-design.md#list-tools).

## Completion tools

Tools that help players finish the Pokédex by answering what to catch next and where, ordered from easier to harder. Each phase builds on the ones before it.

### Quick wins

These items change only the desktop app and use data FullDex already reads.

- [x] Show the seen or caught marker on each stage in the Evolution tab.
- [x] Remember recent saves and reopen the last one on launch. Keep the save's local path when it's opened, because `MainWindow.LoadStorageFileAsync` keeps only a stream today. Store the paths in `preferences.json`.
- [x] Reload the save when its file changes, and highlight species that are newly caught. Emulators may write a temporary file and rename it, or write the file in chunks, so wait until the writes settle and retry quietly when the save reads as malformed instead of showing an error.
- [x] Export the list of missing species as CSV or plain text.
- [x] Show what changed since the last session, for example "+6 caught". The parser returns a save identity, such as the trainer ID and name, so the same save is recognized between launches.

### Planning helpers

These items use reference data FullDex already reads for one species at a time, applied to the whole list.

- [x] Filter and sort the species list by type and by generation. See [UI design](ui-design.md#list-tools).
- [x] List the evolutions the player can do now: species not yet caught whose earlier stage is caught, with the method. Until FullDex reads boxes, say "You've caught Kadabra", not "You have Kadabra", because a caught species may have been traded away.
- [x] Show diploma and Shiny Charm progress, with the species still needed. Record for each game which species the reward leaves out, such as mythicals, and whether it counts seen or caught species, because some regional Pokédexes complete on seen species.
- [x] Help players find their saves on first launch by detecting the save folders of common emulators on each operating system.

### Catch planner

These items need a view across every species of the save's game.

- [x] Decide how suggestions treat species the player hasn't seen, so that a suggestion such as "Lapras in Union Cave" doesn't reveal a hidden `?????` name. Record the rule in [UI design](ui-design.md). See [UI design](ui-design.md#catch-planner).
- [x] Build an index of the locations, encounter methods, and evolutions of every species in the save's game, in the background after a save loads. `PkhexLocations.Create` runs the PKHeX.Core encounter generator for one species and version at a time. Reading the locations of every species takes between 8 ms (Yellow) and about 375 ms (X and Y, on the first read) in a Release build, so `SpeciesGameIndex` keeps the index in memory, builds it once per opened save on a background task, and keeps it when the same save is read again. For comparison, reading the evolution family and types of all 807 species of Ultra Sun and Ultra Moon through `PkhexSpeciesGameDataProvider` takes about 14 ms, so evolutions alone don't need a background index.
- [x] Tag each missing species with how to get it in the save's game: wild, evolution, breeding, trade evolution, gift or static encounter, version exclusive, transfer from an earlier game, or event only. Add an "Obtainable in this save" filter. See [UI design](ui-design.md#how-to-get-a-species).
  - Many saves don't record which game of the pair created them, so let the player choose the game and remember the choice. Without it, a version exclusive shows as "Only in FireRed".
  - Check whether PKHeX.Core bundles Mystery Gift encounters for every generation before telling event-only species from unobtainable ones. PKHeX.Core 26.12.2 bundles the Mew events of Red, Blue, and Yellow, no Gold, Silver, or Crystal events, and the events of Generations III to VII, so Mythical Pokémon also count as event only.
  - Mark methods that need a discontinued online service, such as the Nintendo DS GTS, Wi-Fi events, and the Dream World.
  - Leave out missable encounters, such as a legendary the player defeated, because detecting them needs each game's event flags.
- [x] List the missing species in a location, color the region map by the number of missing species in each place, and select a place on the map to list its species.
- [x] Filter the species list by move or by ability. See [UI design](ui-design.md#list-tools).
- [x] Show which missing species can be caught now, using the computer's clock for time of day and season. The conditions come from PokéAPI, so this filter needs a connection. The Gold, Silver, and Crystal clock is the cartridge's own and may differ from the computer's, and the save doesn't record today's swarm species.
- [x] Mark the encounter rate that applies at the computer's current time in the Area tab, for example "Night 30% (now)", using the clock rules of the Catchable now goal. The tab already loads the rates, so this needs no new requests.
- [x] Add the rate that applies now to the lines of the Missing by place goal, for example "Walking · Night 85%", or say when a species doesn't appear at this time. Keep every missing species of the place listed, because the goal answers what is missing there at all. The goal works without a connection today, so the rates load in the background and the lines gain them when they arrive.
- [x] Show the region map in the Catchable now goal, colored by the number of species catchable now in each place, and select a place on the map to list its species. Keep the Missing by place map colored by all missing species, so that its colors don't change with the time of day.

### Collection model

These items extend what FullDex reads from a save. Build them after the [interface redesign](#interface-redesign), which gives the living-dex view and the collection of saves their screens.

- [x] Track forms, such as Unown letters, Deoxys forms, and Burmy cloaks, as decided in [UI design](ui-design.md#forms): one row per species with a count of the forms seen and a Forms tab, for the forms the save's game records. Extend the parser port with the seen forms of each species.
- [x] Read the Pokémon in every place that counts as owned, as decided in [UI design](ui-design.md#what-counts-as-owned): the party, the boxes, the Day Care, the Battle Box, Poké Pelago, and Pokémon fused with Kyurem or Necrozma. Show the owned icon and count on the rows and the card, and add the Owned filter. Extend the parser port with the stored Pokémon and their places, and build synthetic fixtures with Pokémon in each place.
- [x] Quiet the Pokédex screen: take the owned icon and count off the rows and the card and the form count off the rows, and count the forms seen in the Forms tab's heading. See [UI design](ui-design.md#owned-on-the-pokédex-screen).
- [x] Add the Collection screen: each species of the view with how many the player owns, where they are, and the forms owned, the All, Owned, and Not owned buttons, which replace the Pokédex screen's Owned filter, and a panel that lists where each Pokémon of the selected species is, with box names and slots as the game shows them. See [UI design](ui-design.md#collection-screen).
- [x] Show the forms the player owns on the Collection screen, for a form living dex. See [UI design](ui-design.md#owned-forms).
- [x] Base Ready to evolve on owned Pokémon, saying "You have Kadabra", and add a Ready to breed goal for the missing species an owned Pokémon can hatch. See [UI design](ui-design.md#suggestions-from-owned-pokémon).
- Load several saves at once, show one combined National Pokédex, and show which of the player's games has each missing species, as decided in [UI design](ui-design.md#all-my-games).
  - [x] Add the application-level model of a collection of saves, `SaveCollection`, which combines the saves' progress and finds the saves that caught, own, or can get a species, and remember the added saves in `preferences.json`.
  - [x] Add and remove the open save from the save button's menu, and show the combined Pokédex screen with **All my games**. `MainWindowViewModel` is built around one save, so let it show a `SaveCollection`'s combined progress without a single `LoadedSave`.
  - [x] Show the combined Collection screen, with the save's name before each place.
  - [x] Show which of the player's games can get each missing species, and add the Planner's In my other games goal. Build the species index of each added save in the background.
- [x] Check the item for item evolutions in Ready to evolve. Read the save's bag and the items held by owned Pokémon, and for evolutions that use or hold an item, such as Pikachu with a Thunder Stone or Onix traded holding a Metal Coat, say whether the player has the item. Keep evolutions without the item in the list, marked with the item they need, because many items can be bought or found later. With **All my games**, the item counts only in the save that has the Pokémon. Extend the parser port with the bag's items and their counts.

### Shiny living dex

These items help players who collect one shiny Pokémon of every species. FullDex already reads whether each owned Pokémon is shiny, and the Collection screen's panel says so. Hunting counters and odds are [out of scope](../README.md#what-fulldex-doesnt-do).

- [x] Decide how the Collection screen shows shiny progress, for a single save and for All my games. See [UI design](ui-design.md#shiny-pokémon).
- [x] Add the Shiny toggle to the Collection screen, which makes its buttons, counts, places, and forms count only shiny Pokémon.
- [x] Show shiny sprites while the toggle is on, and mark the species with a shiny Pokémon while it's off.
- [x] Say which species can't be shiny, in the save's game or at all, and leave the latter out of the total.
- [x] Say when a spare shiny Pokémon can evolve into a missing species.
