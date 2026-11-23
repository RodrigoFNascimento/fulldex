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
- [x] Add provenance-aware import and validation. See [reference data](reference-data.md).
- [x] Add an external wiki-style mapping boundary. See [reference data](reference-data.md).

## Desktop experience

- [x] Add file selection and drag-and-drop.
- [x] Add progress summary and species-state views.
- [x] Add unsupported-format and malformed-file diagnostics.
- [x] Add accessibility, localization, and platform packaging checks. See [desktop quality checks](desktop-quality-checks.md).
- [x] Display externally hosted PokéSprite assets with documented attribution.

## Pokédex-style interface

The desktop interface takes its look from the Black 2 and White 2 Pokédex and adapts it to a modern desktop app. See [UI design](ui-design.md) for the design direction and decisions.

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

Add a bundled font only if the Linux or macOS builds render text poorly, and a stacked layout for narrow windows only if the 760-pixel minimum width gets in the way.

## Nintendo 3DS games

Support for the mainline Nintendo 3DS games: X and Y, Omega Ruby and Alpha Sapphire, Sun and Moon, and Ultra Sun and Ultra Moon. PKHeX.Core reads their saves and bundles their per-game data, and PokéAPI has their Pokédex entries, move data, and regional Pokédexes. The species keep the PokéSprite pixel-art sprites, which already cover every species of these games, so the look doesn't change. 3D models aren't used, because they have no documented redistribution terms.

### Groundwork

- [x] Separate the game family from its regional Pokédex, so that one family can have several regional Pokédexes. Kalos has three (Central, Coastal, and Mountain), and Alola has the Alola Pokédex and four island Pokédexes. Today `RegionalPokedex` also identifies the game in the type chart, learnsets, locations, evolutions, personal tables, PokéAPI version groups, view options, and region maps.
- [x] Let the Pokédex view selector list more than one regional Pokédex, for example National, Central Kalos, Coastal Kalos, and Mountain Kalos.
- [x] Add the Generation VI type chart, with the Fairy type and without Steel resisting Ghost and Dark.
- [x] Strip accents from PokéSprite names, so that Flabébé loads `flabebe.png`.
- [x] Define the supported Nintendo 3DS save families, sizes, and detection rules in a support contract, add a Nintendo 3DS platform, and document how users get a save from the console or an emulator. See [Nintendo 3DS save support](3ds-save-support.md).

### Save support and species data

Each entry reads the family's saves, maps its seen and caught flags, records which game of the pair created the save, and wires the species reference data of that game: base stats, abilities, training and breeding values, learnsets, evolutions with their methods, and game locations with their encounter methods.

- [ ] X and Y, including hordes, ambush encounters, and the evolution methods new in Generation VI, such as affection, holding the console upside down, rain, and a Dark-type party member. Friend Safari depends on the player, so it's left out.
- [ ] Omega Ruby and Alpha Sapphire, including DexNav and hidden encounters.
- [ ] Sun and Moon, including SOS and Island Scan encounters, and the game-specific evolutions of Cosmoem and Rockruff. Decide whether species with an Alolan form show that form's data, since the [UI design](ui-design.md) doesn't show forms.
- [ ] Ultra Sun and Ultra Moon, including Ultra Wormhole encounters and the expanded move tutors.

### Region maps

- [ ] X and Y: Kalos.
- [ ] Omega Ruby and Alpha Sapphire: Hoenn, adapted from the Ruby and Sapphire map.
- [ ] Sun and Moon: Alola, with its four islands.
- [ ] Ultra Sun and Ultra Moon: Alola.
