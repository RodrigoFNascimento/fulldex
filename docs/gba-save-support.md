# Game Boy Advance save support

This document defines the Game Boy Advance save formats that FullDex accepts. It is a support contract for detection, validation, and Pokédex progress mapping.

## Supported revisions

FullDex supports the mainline Pokémon Generation III Game Boy Advance save families listed below:

| Save family | Games | Format identity |
| --- | --- | --- |
| Ruby/Sapphire | Pokémon Ruby and Pokémon Sapphire | `RSE` Ruby/Sapphire save format |
| Emerald | Pokémon Emerald | `E` save format |
| FireRed/LeafGreen | Pokémon FireRed and Pokémon LeafGreen | `FRLG` save format |

“Revision” means the save-format family, not a particular ROM dump, language, region, or release image. Language and regional variants are accepted only when the format adapter identifies them as one of the supported families and all validation rules pass.

This scope does not include Pokémon spin-offs, Nintendo DS saves, Game Boy Color saves, GameCube saves, ROM images, or arbitrary SRAM dumps.

## Common detection rules

Detection is an infrastructure concern. The application and domain layers receive only the resulting application record and must not reference PKHeX.Core save classes.

The infrastructure adapter must apply these rules in order:

1. Read the input as a read-only save stream. Do not use the filename or `.sav` extension as evidence of format.
2. Require exactly `0x20000` bytes (131,072 bytes), the standard Pokémon Generation III cartridge save container size, or `0x20010` bytes when an emulator added [a clock footer](#emulator-footer). Reject truncated, oversized, empty, and otherwise incorrectly sized input before format detection.
3. Pass the complete byte sequence to the PKHeX.Core save-format detector used by the adapter. Do not infer the game family from a single offset, a title string, or file size alone.
4. Accept the result only when PKHeX.Core identifies it as one of the three supported families in the table above.
5. Run the family-specific structural and integrity validation supplied by the adapter and PKHeX.Core. Validation must cover the save-section layout, section identifiers, active backup selection, and checksums required by that family.
6. Produce a format-specific result only after detection and validation succeed. Do not expose partial progress from a file that fails validation.

The adapter must not modify, repair, normalize, or rewrite the caller's bytes during detection. It may inspect both backup copies when the format provides them, but it must reject the input when no valid copy can be selected.

## Family-specific rules

### Ruby/Sapphire

Accept a file when the detector identifies the Ruby/Sapphire save format and the Generation III section layout and checksums validate. Do not classify Ruby/Sapphire as Emerald based only on shared layout characteristics.

### Emerald

Accept a file when the detector identifies the Emerald save format and the Emerald-specific section layout and checksums validate. Emerald is a separate supported revision even though it shares the Generation III save container with Ruby/Sapphire.

### FireRed/LeafGreen

Accept a file when the detector identifies the FireRed/LeafGreen save format and the FireRed/LeafGreen-specific section layout and checksums validate. Do not classify FireRed/LeafGreen as Ruby/Sapphire or Emerald based only on the common container size.

## Rejection rules

Return an unsupported-format outcome when:

- the input is not exactly `0x20000` bytes, or `0x20010` bytes with a clock footer;
- the detector cannot identify a supported Generation III family;
- the detector identifies a Nintendo DS, Game Boy, Game Boy Color, GameCube, spin-off, or other unsupported format; or
- the file has a plausible family shape but no valid section or checksum set.

Return a malformed-data outcome when a future parser has identified a supported family but encounters invalid data while reading that family's validated structure. Detection must not guess between families or silently fall back to another revision.

File extensions, filenames, language, region, and release labels are not detection rules. A file with a valid-looking extension but an unsupported or invalid payload remains unsupported or malformed according to the rules above.

## Save files

FullDex opens a save file that you back up from your own game. It doesn't read cartridges directly. A Generation III save is exactly `0x20000` bytes (128 KiB), without counting an emulator's footer.

FullDex opens the file read-only and never writes to it. Copy the file after the game has finished saving, so that the save is complete.

## Emulator footer

mGBA writes `0x10` bytes of real-time clock state after the save data of games that have a clock, so its Ruby, Sapphire, and Emerald saves are `0x20010` bytes. FireRed and LeafGreen have no clock, and mGBA adds nothing to their saves. The footer holds:

| Offset | Size | Content |
| --- | --- | --- |
| `0x00` | 7 bytes | Date and time from the clock |
| `0x07` | 1 byte | Clock control register |
| `0x08` | 8 bytes | Time of the last clock read, as a little-endian number |

The layout is `GBASavedataRTCBuffer` in mGBA's [`savedata.h`](https://github.com/mgba-emu/mgba/blob/master/include/mgba/internal/gba/savedata.h), `GBASavedataRTCWrite` in [`savedata.c`](https://github.com/mgba-emu/mgba/blob/master/src/gba/savedata.c) writes it, and [`overrides.c`](https://github.com/mgba-emu/mgba/blob/master/src/gba/overrides.c) lists the games with a clock.

The footer has no signature, so FullDex recognizes it by the file size alone. PKHeX.Core's `SaveHandlerFooterRTC` removes it before it identifies the save, and the checksums are validated as usual. PKHeX.Core tolerates other footer sizes, but FullDex rejects them until a source confirms them.

## Implementation status

The infrastructure adapter implements detection and progress extraction for the three supported families. It returns the Gen 3 species range exposed by PKHeX.Core and reads each species' seen and caught state through the validated save adapter. Real save files are not committed; any legally distributable fixture requires provenance and redistribution-rights documentation under the [legal and data policy](legal-and-data.md).

Synthetic shape tests cover the GBA container boundary and unidentified payload rejection. Synthetic Emerald saves cover the clock footer. Add parser-valid synthetic sections or legally distributable fixtures before expanding family-specific regression coverage.
