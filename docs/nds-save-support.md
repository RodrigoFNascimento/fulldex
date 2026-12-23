# Nintendo DS save support

This document defines the Nintendo DS save formats that FullDex accepts. It is a support contract for detection and validation; it does not define Pokédex offsets, bitfields, or progress mapping.

## Supported revisions

FullDex supports the mainline Pokémon Nintendo DS save families listed below:

| Save family | Games | Format identity |
| --- | --- | --- |
| Generation IV base | Pokémon Diamond and Pokémon Pearl | `SAV4` Diamond/Pearl save format |
| Platinum | Pokémon Platinum | `SAV4` Platinum save format |
| HeartGold/SoulSilver | Pokémon HeartGold and Pokémon SoulSilver | `SAV4` HeartGold/SoulSilver save format |
| Generation V base | Pokémon Black and Pokémon White | `SAV5` Black/White save format |
| Generation V sequel | Pokémon Black 2 and Pokémon White 2 | `SAV5` Black 2/White 2 save format |

“Revision” means the save-format family, not a particular ROM dump, language, region, or release image. Language and regional variants are accepted only when the format adapter identifies them as one of the supported families and all validation rules pass.

This scope does not include Nintendo 3DS saves, Game Boy Advance saves, Game Boy or Game Boy Color saves, GameCube saves, spin-offs, ROM images, or arbitrary flash-memory dumps.

## Common detection rules

Detection is an infrastructure concern. The application and domain layers receive only the resulting application record and must not reference PKHeX.Core save classes.

The infrastructure adapter must apply these rules in order:

1. Read the input as a read-only save stream. Do not use the filename or `.sav` extension as evidence of format.
2. Require exactly `0x80000` bytes (524,288 bytes), the standard Pokémon Nintendo DS save container size used by the supported families, or `0x8007A` bytes when the file ends with [DeSmuME's footer](#desmume-footer). Reject truncated, oversized, empty, and otherwise incorrectly sized input before format detection.
3. Pass the complete byte sequence to the PKHeX.Core save-format detector used by the adapter. Do not infer the game family from a single offset, a title string, or file size alone.
4. Accept the result only when PKHeX.Core identifies one of the five supported families in the table above.
5. Run the family-specific structural and integrity validation supplied by the adapter and PKHeX.Core. Validation must cover the expected block layout, block identifiers, active backup selection, and checksums or integrity values required by that family.
6. Produce a format-specific result only after detection and validation succeed. Do not expose partial progress from a file that fails validation.

The adapter must not modify, repair, normalize, or rewrite the caller's bytes during detection. It may inspect both backup copies when the format provides them, but it must reject the input when no valid copy can be selected.

## Family-specific rules

### Diamond/Pearl

Accept a file when the detector identifies the Generation IV Diamond/Pearl save format and the expected block layout and integrity values validate. Do not classify Diamond/Pearl as Platinum or HeartGold/SoulSilver based only on the shared container size.

### Platinum

Accept a file when the detector identifies the Platinum save format and the Platinum-specific block layout and integrity values validate. Platinum is a separate supported revision even though it shares the Generation IV container and broad structure with Diamond/Pearl.

### HeartGold/SoulSilver

Accept a file when the detector identifies the HeartGold/SoulSilver save format and the HeartGold/SoulSilver-specific block layout and integrity values validate. Do not classify HeartGold/SoulSilver as a Generation IV base save based only on common block characteristics. Record which game created the save from the game version in its trainer data, HeartGold or SoulSilver. When the value is neither, accept the save without a game, so that the player can choose it. Platinum saves store the same value, but Diamond and Pearl saves don't.

### Black/White

Accept a file when the detector identifies the Generation V Black/White save format and the expected Generation V block layout and integrity values validate. Do not classify Black/White as Black 2/White 2 based only on the shared Generation V container.

### Black 2/White 2

Accept a file when the detector identifies the Black 2/White 2 save format and the sequel-specific block layout and integrity values validate. Black 2/White 2 is a separate supported revision even though it shares the Generation V container and broad structure with Black/White.

## Rejection rules

Return an unsupported-format outcome when:

- the input is not exactly `0x80000` bytes, or `0x8007A` bytes with DeSmuME's footer;
- the detector cannot identify a supported Nintendo DS family;
- the detector identifies a Generation I, II, III, Nintendo 3DS, GameCube, spin-off, or other unsupported format; or
- the file has a plausible Nintendo DS shape but no supported family identity.

Return a malformed-data outcome when a future parser has identified a supported family but encounters invalid data while reading that family's validated structure. Detection must not guess between families or silently fall back to another revision.

File extensions, filenames, language, region, and release labels are not detection rules. A file with a valid-looking extension but an unsupported or invalid payload remains unsupported or malformed according to the rules above.

## Save files

FullDex opens a save file that you back up from your own game. It doesn't read cartridges directly. A Nintendo DS save is exactly `0x80000` bytes (512 KiB), without counting DeSmuME's footer.

FullDex opens the file read-only and never writes to it. Copy the file after the game has finished saving, so that the save is complete.

## DeSmuME footer

DeSmuME keeps saves in `.dsv` files, which hold the raw save data followed by a footer of `0x7A` bytes (122 bytes). A `.dsv` file of a supported game is `0x8007A` bytes. The footer holds:

| Offset | Size | Content |
| --- | --- | --- |
| `0x00` | 82 bytes | A note for people, which starts with `\|<--Snip above here` |
| `0x52` | 20 bytes | Five little-endian 32-bit numbers: the written size, padded size, memory type, address size, and memory size |
| `0x66` | 4 bytes | The footer version, `0` |
| `0x6A` | 16 bytes | The signature `\|-DESMUME SAVE-\|` |

The layout is `BackupDeviceFileSaveFooter` in DeSmuME's [`mc.h`](https://github.com/TASEmulators/desmume/blob/master/desmume/src/mc.h), and `BackupDevice::ensure` in [`mc.cpp`](https://github.com/TASEmulators/desmume/blob/master/desmume/src/mc.cpp) writes it.

PKHeX.Core's `SaveHandlerDeSmuME` removes the footer before it identifies the save, but only when the file ends with the signature. A file of the same size without the signature is rejected. The checksums are validated as usual.

## Forms

Generation IV saves keep the forms seen as a list in the order the player saw them, with `0xFF` in the unused slots. Use the length of the list that PKHeX.Core's `Zukan4.GetForms` returns as the number of forms, not the personal table's form count: the Generation IV personal tables list Unown as a single form, although the save has 28 slots for it. HeartGold and SoulSilver list Pichu as male, female, or Spiky-eared, so its male and female entries are both its regular form.

A save that PKHeX.Core creates from scratch fills these slots with zeros instead of `0xFF`, so every species reads as having seen its first form. FullDex counts a form as seen only when the save also records its species as seen, which keeps such saves correct. Tests set a species' forms with `Zukan4.SetForms`, which fills the slots it doesn't use with `0xFF`.

Generation V saves keep a seen flag for each form, one set for regular and one for shiny Pokémon. `Zukan5.GetFormIndex` returns the first flag of a species and its number of forms, in that order. Arceus and Genesect have no form flags in Black, White, Black 2, or White 2.

## Implementation boundary

The implementation accepts Generation IV and Generation V saves through the PKHeX.Core adapter, while repository tests use synthetic shape fixtures and boundary cases. Real save files are not committed; any legally distributable fixture requires provenance and redistribution-rights documentation under the [legal and data policy](legal-and-data.md).

This definition completes the roadmap item for identifying supported Nintendo DS revisions and detection rules. The infrastructure adapter validates supported Generation IV and Generation V saves and maps their seen and caught Pokédex flags to application progress.
