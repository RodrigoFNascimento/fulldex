# Legal and data policy

FullDex is a tool for reading save files supplied by the user. The repository distributes software and schemas, not game copies or game assets.

## Do not commit

- ROMs, firmware, emulator files, or proprietary binaries
- User save files or personal save metadata
- Sprites, music, extracted game text, maps, or other copyrighted assets
- Decompiled or redistributed proprietary game code
- Reference datasets without documented provenance and redistribution rights

## Allowed implementation inputs

- Publicly documented technical facts needed to interpret save structures
- PKHeX.Core as a package dependency, subject to its own license and terms
- Synthetic test bytes created specifically to test parser behavior
- User-provided files used locally and excluded by `.gitignore`
- External reference data whose source, version, license, and update process are documented

## Third-party credits

- [PKHeX.Core](https://github.com/kwsch/PKHeX) reads supported save-file formats. It remains an infrastructure dependency and is subject to its own license and terms.
- [PokéSprite](https://github.com/msikma/pokesprite) supplies the regular Pokémon sprites displayed in the desktop species list. FullDex references the `pokemon-gen8/regular` assets from the repository's raw GitHub URL and does not redistribute sprite files. PokéSprite is published under the [MIT License](https://github.com/msikma/pokesprite/blob/master/license.md).

The desktop application requires network access to load PokéSprite assets. If an asset cannot be loaded or a species name has no matching asset, the species number, name, and progress state remain available without the image.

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

The MIT license applies to this repository's original code and documentation. It does not replace the licenses or terms of third-party packages and data sources.
