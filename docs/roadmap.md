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
- [ ] Remember the "Show unseen Pokémon" setting between launches.
- [x] Show readable platform names in the top bar, for example "Nintendo DS" instead of "NintendoDs".
- [ ] Add motion: an animated selection highlight, smooth list scrolling, and a transition when the detail panel changes. Capture a short reference video for each animation first.
- [x] Add a regional Pokédex view next to the national list, with regional numbering retrieved from PokéAPI at runtime. See [UI design](ui-design.md#regional-pokédex).
- [x] Show the Pokédex entry of caught species in the info card: category, types, height, weight, and description, retrieved from PokéAPI at runtime. See [UI design](ui-design.md#species-info).
