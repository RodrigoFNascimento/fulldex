# Nintendo 3DS save support

This document defines the Nintendo 3DS save formats that FullDex accepts, and how users get a save file to open. It's a support contract for detection and validation; it doesn't define Pokédex offsets, bitfields, or progress mapping.

FullDex implements these rules for all four save families.

## Supported revisions

FullDex supports the mainline Pokémon Nintendo 3DS save families listed below:

| Save family | Games | Format identity | Size |
| --- | --- | --- | --- |
| Generation VI base | Pokémon X and Pokémon Y | `SAV6XY` X/Y save format | `0x65600` (415,232 bytes) |
| Generation VI remake | Pokémon Omega Ruby and Pokémon Alpha Sapphire | `SAV6AO` Omega Ruby/Alpha Sapphire save format | `0x76000` (483,328 bytes) |
| Generation VII base | Pokémon Sun and Pokémon Moon | `SAV7SM` Sun/Moon save format | `0x6BE00` (441,856 bytes) |
| Generation VII sequel | Pokémon Ultra Sun and Pokémon Ultra Moon | `SAV7USUM` Ultra Sun/Ultra Moon save format | `0x6CC00` (445,440 bytes) |

The sizes are the `SaveUtil` constants of the PKHeX.Core version FullDex references.

"Revision" means the save-format family, not a particular cartridge, download, language, region, or game update. Language and regional variants are accepted only when the format adapter identifies them as one of the supported families and all validation rules pass.

This scope doesn't include the Omega Ruby and Alpha Sapphire Special Demo, Pokémon Bank or Poké Transporter data, Let's Go Pikachu and Let's Go Eevee (Nintendo Switch) saves, Virtual Console saves of the Game Boy games, spin-offs, encrypted save archives, ROM images, or arbitrary cartridge dumps.

## Common detection rules

Detection is an infrastructure concern. The application and domain layers receive only the resulting application record and must not reference PKHeX.Core save classes.

The infrastructure adapter must apply these rules in order:

1. Read the input as a read-only save stream. Don't use the filename as evidence of format. The console and emulators name the file `main`, without an extension.
2. Require exactly one of the four sizes in the table above. Reject truncated, oversized, empty, and otherwise incorrectly sized input before format detection. Unlike Nintendo DS saves, each family has a size of its own, but the size alone still doesn't identify the family.
3. Pass the complete byte sequence to the PKHeX.Core save-format detector used by the adapter. Don't infer the game family from a single offset, a title string, or file size alone.
4. Accept the result only when PKHeX.Core identifies one of the four supported families in the table above, and its size matches that family.
5. Run the family-specific structural and integrity validation supplied by the adapter and PKHeX.Core. Validation must cover the block table at the end of the file, the block identifiers, and the checksum of each block.
6. Produce a format-specific result only after detection and validation succeed. Don't expose partial progress from a file that fails validation.

The adapter must not modify, repair, normalize, or rewrite the caller's bytes during detection. Nintendo 3DS saves have no backup copy inside the file, so a file whose blocks fail validation is rejected.

## Family-specific rules

### X/Y

Accept a file when the detector identifies the X/Y save format and the X/Y block table and checksums validate. Record which game created the save from the game version in its trainer data, X or Y.

### Omega Ruby/Alpha Sapphire

Accept a file when the detector identifies the Omega Ruby/Alpha Sapphire save format and its block table and checksums validate. Don't classify it as X/Y based on the shared Generation VI structure. Record which game created the save from its trainer data, Omega Ruby or Alpha Sapphire. Reject the Special Demo, which PKHeX.Core identifies as a separate format.

### Sun/Moon

Accept a file when the detector identifies the Sun/Moon save format and its block table and checksums validate. Don't classify it as Ultra Sun/Ultra Moon based on the shared Generation VII structure. Record which game created the save from its trainer data, Sun or Moon.

### Ultra Sun/Ultra Moon

Accept a file when the detector identifies the Ultra Sun/Ultra Moon save format and its block table and checksums validate. Ultra Sun/Ultra Moon is a separate supported revision even though it shares the Generation VII structure with Sun/Moon. Record which game created the save from its trainer data, Ultra Sun or Ultra Moon.

## Rejection rules

Return an unsupported-format outcome when:

- the input size isn't one of the four sizes in the table above;
- the detector can't identify a supported Nintendo 3DS family, or identifies a family whose size doesn't match;
- the detector identifies a Game Boy Advance, Nintendo DS, demo, Pokémon Bank, Nintendo Switch, spin-off, or other unsupported format; or
- the file is still encrypted, as in a raw cartridge or SD card dump, so no family can be identified.

Return a malformed-data outcome when a parser has identified a supported family but encounters invalid data while reading that family's validated structure. Detection must not guess between families or silently fall back to another revision.

File names, language, region, and release labels aren't detection rules. A file with a valid-looking name but an unsupported or invalid payload remains unsupported or malformed according to the rules above.

## Getting a save file

FullDex reads a save file that you export yourself. It doesn't read cartridges, the console's SD card directly, or save data that is still encrypted. The file to open is `main`, the game's decrypted save data.

### From a Nintendo 3DS console

Reading saves from a console requires a console that runs homebrew applications.

1. Install a homebrew save manager, such as [Checkpoint](https://github.com/BernardoGiordano/Checkpoint) or JKSM.
2. Start the save manager, select the game, and make a backup of its save data. For a cartridge, keep the cartridge inserted.
3. Turn off the console, and copy the backup folder from the SD card to your computer. Checkpoint stores backups in `/3ds/Checkpoint/saves/` on the SD card.
4. In FullDex, select the `main` file from the backup folder, or drag it onto the window.

### From an emulator

1. In the emulator's game list, right-click the game and select **Open Save Data Location**. Azahar and other emulators based on Citra provide this option.
2. In FullDex, select the `main` file from that folder, or drag it onto the window.

FullDex opens the file read-only and never writes to it. Close the emulator or the game before copying the file, so that the save is complete.

## Forms

X, Y, Omega Ruby, and Alpha Sapphire saves keep a seen flag for each form, as the Generation V saves do: `Zukan6.GetFormIndex` returns the first flag of a species and its number of forms, and each form has one flag for regular and one for shiny Pokémon. These saves also record Mega Evolutions as forms, which FullDex leaves out.

Sun, Moon, Ultra Sun, and Ultra Moon saves keep each form's four seen flags (male, female, shiny male, and shiny female) as an entry after the last species. `Zukan7.GetEntryIndex` gives the entry of a form, and the regular form's entry is the species' own. PKHeX.Core's own Pokédex code sets the species' entry when the player sees any of its forms, so a species seen only in another form may also show its regular form as seen. This hasn't been checked against a save from the console. Ultra Sun and Ultra Moon also record forms for species that look the same in every form, such as Mothim, Scatterbug, and Spewpa, which FullDex leaves out.

## Implementation boundary

The adapter accepts Nintendo 3DS saves through PKHeX.Core, while repository tests use synthetic shape fixtures and boundary cases. A synthetic save that PKHeX.Core creates from scratch has no `BEEF` magic number or block lengths and identifiers in its block table, so the test fixtures add them before detection. Real save files aren't committed; any legally distributable fixture requires provenance and redistribution-rights documentation under the [legal and data policy](legal-and-data.md).

This definition completes the groundwork item for the Nintendo 3DS save families, sizes, and detection rules. The `SaveFileKind.Nintendo3ds` platform is defined, and the top bar names it "Nintendo 3DS". The save support items in the roadmap implement detection, validation, and progress mapping for each family. All four families are implemented: the adapter maps their seen and caught Pokédex flags and records the game that created the save.
