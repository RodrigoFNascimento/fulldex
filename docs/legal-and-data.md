# Legal and data policy

FullDex is a tool for reading save files supplied by the user. The repository distributes software and schemas, not game copies or game assets.

## Do not commit

- ROMs, firmware, emulator files, or proprietary binaries
- User save files or personal save metadata
- Sprites, music, extracted game text, map artwork, or other copyrighted assets
- Decompiled or redistributed proprietary game code
- Reference datasets without documented provenance and redistribution rights

## Allowed implementation inputs

- Publicly documented technical facts needed to interpret save structures
- PKHeX.Core as a package dependency, subject to its own license and terms
- Synthetic test bytes created specifically to test parser behavior
- User-provided files used locally and excluded by `.gitignore`
- External reference data whose source, version, license, and update process are documented
- Region maps drawn for FullDex as original schematic diagrams. They record only which towns and places connect, and their approximate layout, and don't copy or trace the games' map artwork. Screenshots used as references stay in the ignored `design-references/` folder.
- Screenshots of FullDex for the documentation, in `docs/images/`, that show made-up progress and a plain tile in place of each Pokémon sprite. Names of species, places, categories, and types, and numbers such as base stats, can appear. Sprites, including blurred ones and silhouettes, and Pokédex descriptions can't.
- The FullDex app icon and the caught marker, original designs drawn for FullDex. The caught marker is a ball split corner to corner like the app icon. Neither uses Pokémon artwork, logos, or symbols, such as the Poké Ball, and the UI's own icons and markers don't either.

## Third-party credits

- [PKHeX.Core](https://github.com/kwsch/PKHeX) reads supported save-file formats. It remains an infrastructure dependency. It's licensed under the GNU GPL version 3 or later, so FullDex builds are distributed under that license while FullDex's own source code stays under the MIT License. See [License](../README.md#license) and [third-party notices](../THIRD-PARTY-NOTICES.md).
- [PokéSprite](https://github.com/msikma/pokesprite) supplies the regular and shiny Pokémon sprites that FullDex shows. FullDex references the `pokemon-gen8/regular` and `pokemon-gen8/shiny` assets from the repository's raw GitHub URL, including the Alolan form sprites for Sun and Moon saves, and does not redistribute sprite files. It downloads each sprite the first time it's needed, keeps the file unchanged in the user's local application data folder (`FullDex/pokesprite`), and reuses it without expiry. Requests carry only the sprite's address and the generic `FullDex` user agent. PokéSprite is published under the [MIT License](https://github.com/msikma/pokesprite/blob/master/license.md).

- [PokéAPI](https://pokeapi.co/) supplies regional Pokédex numbering for the regional view. FullDex requests the `pokedex` resource for the save's game at runtime, in line with the [PokéAPI fair use policy](https://pokeapi.co/docs/v2#fairuse), and doesn't commit or redistribute the data. Each response is cached in the user's local application data folder (`FullDex/pokeapi`) and reused without expiry, so each regional Pokédex is downloaded at most once per machine. Requests carry only the Pokédex name and a generic `FullDex` user agent.
- [PKHeX.Core](https://github.com/kwsch/PKHeX) also supplies per-game base stats, types, ability identifiers, gender ratios, catching and training values, egg groups, and egg cycles from the personal tables bundled with the package, evolution methods from its evolution tables, learnsets, machine numbers, and move types from its learn sources, wild encounters, gifts, and in-game trades from its encounter tables, which species its bundled event distributions give, which encounters can't be shiny, and localized item, move, area, form, and game names from its bundled text, as well as the ability names of the list's ability filter, which names every ability of the game at once without a request per ability. FullDex reads them in memory and doesn't commit, export, or cache them. PKHeX.Core embeds this data as resources in its own assembly (1,739 in version 26.12.2), so every FullDex build ships all of it, whatever FullDex reads, and trimming doesn't remove it. Reading the same data from PokéAPI instead wouldn't take it out of builds. The embedded text is names and short labels in about ten languages, with no Pokédex descriptions.
- PokéAPI also supplies the Pokédex entry of caught species: category, types, height, weight, and description. FullDex requests the `pokemon-species` and `pokemon` resources of a species the first time the user selects it as a caught species. The descriptions are game text, so FullDex doesn't commit or redistribute them. It keeps only the fields it shows and caches them per species in the same folder (`species-<number>.json`), without expiry. For a species shown in its Alolan form, it requests that form's `pokemon` resource, such as `pokemon/rattata-alola`, and caches it apart (`species-<number>-alola.json`). Requests carry only the species number and the generic `FullDex` user agent.
- PokéAPI also supplies move power and category for the Moves tab. FullDex requests the `move` resource of a move the first time the Moves tab shows it. It keeps only the identifier, power, category, and earlier powers, and caches them per move in the same folder (`move-<number>.json`), without expiry. Requests carry only the move number and the generic `FullDex` user agent, and at most four run at once.
- PokéAPI also supplies localized ability names. FullDex requests the `ability` resource of an ability the first time a species with that ability shows its reference data. It keeps only the identifier and the names, and caches them per ability in the same folder (`ability-<number>.json`), without expiry. Requests carry only the ability number and the generic `FullDex` user agent.
- PokéAPI also supplies encounter rates and their conditions for the Area tab and the Catchable now and Missing by place goals. FullDex requests the `pokemon/{id}/encounters` resource of a species the first time the Area tab shows it, or the first time one of those goals needs it, one species at a time, and the `location-area` and `location` resources of each of its areas, to match them to PKHeX.Core location numbers. It keeps only the area, version, method, chance, and condition names of the supported games (`encounters-v3-<number>.json`; the earlier `encounters-<number>.json` and `encounters-v2-<number>.json` files kept only some of those games and are no longer read), the location of each area (`location-area-<number>.json`), and the game indices of each location (`location-<number>.json`), in the same folder and without expiry. For a species shown in its Alolan form, it requests that form's encounters, such as `pokemon/rattata-alola/encounters`, and caches them apart (`encounters-v3-<number>-alola.json`). FullDex doesn't commit or redistribute the data. Requests carry only the species, area, or location number and the generic `FullDex` user agent, and at most four run at once. `PokeApiEncounterChanceProvider` already requests up to four areas of a species at once, so code that loads the rates of many species, such as the Catchable now goal, requests one species at a time; running several species in parallel would break that limit.
- PKHeX.Core gives no place to the gifts, one-time encounters, and in-game trades of Red, Blue, and Yellow. FullDex records where the games give them as PKHeX.Core location numbers in `GenerationOneLocations`, checked against Serebii's Red, Blue, and Yellow pages. `GenerationTwoLocations` does the same for the Gold, Silver, and Crystal in-game trades, whose PKHeX.Core location names no place, checked against Serebii's Gold, Silver, and Crystal pages. These are facts about the games written as numbers; no text, images, or tables are copied from those pages.
- [Velopack](https://github.com/velopack/velopack) installs and updates FullDex, under the MIT License. FullDex reads its own releases from the GitHub API when it starts, unless the player turns that off, and when the player checks for updates. It downloads a new version only when the player chooses to update. Requests carry no information about the player or their saves.

The desktop application requires network access to load a PokéSprite asset the first time. If an asset isn't cached and cannot be loaded or a species name has no matching asset, the species number, name, and progress state remain available without the image. If PokéAPI can't be reached and the regional Pokédex isn't cached, the app keeps the national view and says so in the status line. If a species entry isn't cached, the info card shows placeholders and says the entry couldn't be loaded. If ability names aren't cached, the ability rows say they couldn't be loaded. If move data isn't cached, the Moves tab shows `?` for power and category and the status line says why. If encounter rates aren't cached, the Area tab lists the areas without rates and the status line says why, the Catchable now goal leaves those species out, the Missing by place lines show no rate, and both goals count those species in their note.

The Pokédex reward requirements in `PokedexRewards` are facts about the games, written in FullDex's own words and checked against the Bulbapedia diploma and Shiny Charm pages in November 2026. No text or table is copied from those pages. The species without a shiny Pokémon in `UnobtainableShinies` are facts of the same kind, written as numbers and checked against Bulbapedia's list of unobtainable Shiny Pokémon in January 2027.

## Reference-data requirements

Every JSON or SQLite dataset must document:

- Schema version
- Source URL or publication
- Retrieval or release date
- License or permission basis
- Transformation steps
- Whether the data is required to run the application

Keep reference data decoupled from save parsing so it can be replaced without changing format readers.

## Issue and pull request guidance

Do not attach save files or copyrighted assets to issues. Describe the format, offsets, flags, and reproduction steps using synthetic values or redacted screenshots that do not contain protected game content.

The MIT license applies to this repository's original code and documentation. It does not replace the licenses or terms of third-party packages and data sources. Builds that include PKHeX.Core are distributed under the GNU GPL version 3 or later.
