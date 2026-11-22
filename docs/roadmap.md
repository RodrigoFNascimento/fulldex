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
