# Game Boy save support

This document defines the Game Boy save formats that FullDex accepts, and how users get a save file to open. It's a support contract for detection and validation; it doesn't define Pokédex offsets, bitfields, or progress mapping.

FullDex implements these rules for the Generation I families. Gold, Silver, and Crystal are planned in the [roadmap](roadmap.md#game-boy-and-game-boy-color-games).

## Supported revisions

FullDex supports the mainline Pokémon Game Boy save families listed below:

| Save family | Games | Format identity | Size |
| --- | --- | --- | --- |
| Generation I base | Pokémon Red and Pokémon Blue | `SAV1` save format, Red/Blue version | `0x8000` (32,768 bytes) |
| Generation I special | Pokémon Yellow | `SAV1` save format, Yellow version | `0x8000` (32,768 bytes) |

The size is the `SaveUtil.SIZE_G1RAW` constant of the PKHeX.Core version FullDex references. Emulators can add a footer of `0x10`, `0x2C`, or `0x30` bytes after the save data. PKHeX.Core reads past those footers, so FullDex also accepts `0x8010`, `0x802C`, and `0x8030` bytes.

"Revision" means the save-format family, not a particular cartridge, language, or release. Japanese saves are accepted when PKHeX.Core identifies them, and saves from the Nintendo 3DS Virtual Console have the same format as cartridge saves. The species data of a Japanese save comes from the international games, so the Area tab doesn't list the encounters that only Japanese Blue has.

This scope doesn't include Gold, Silver, and Crystal saves yet, or Pokémon Stadium saves, spin-offs, ROM images, or arbitrary cartridge dumps.

## Common detection rules

Detection is an infrastructure concern. The application and domain layers receive only the resulting application record and must not reference PKHeX.Core save classes.

The infrastructure adapter must apply these rules in order:

1. Read the input as a read-only save stream. Don't use the filename or `.sav` extension as evidence of format.
2. Require one of the sizes above. Reject truncated, oversized, empty, and otherwise incorrectly sized input before format detection.
3. Pass the complete byte sequence to the PKHeX.Core save-format detector used by the adapter. Don't infer the game family from a single offset, a title string, or file size alone. The detector checks that the party and current box lists are well formed.
4. Accept the result only when PKHeX.Core identifies a Generation I save.
5. Validate the checksum of the main save data. Generation I saves have no backup copy inside the file, so a file whose checksum fails is rejected.
6. Produce a format-specific result only after detection and validation succeed. Don't expose partial progress from a file that fails validation.

The adapter must not modify, repair, normalize, or rewrite the caller's bytes during detection.

## Family-specific rules

### Red/Blue and Yellow

Red, Blue, and Yellow share one save format. PKHeX.Core tells Yellow apart by the player's starter, which is Pikachu only in Yellow, or, before the player has a starter, by the Pikachu friendship value that only Yellow sets. A Yellow save made before Professor Oak gives the player Pikachu is therefore read as Red or Blue. Red and Blue saves don't record which of the two created them.

## Rejection rules

Return an unsupported-format outcome when:

- the input size isn't one of the sizes above;
- the detector can't identify a Generation I save; or
- the detector identifies a Pokémon Stadium save, a Generation II save, or another unsupported format.

Return a malformed-data outcome when a parser has identified a Generation I save but its checksum doesn't validate. Detection must not guess between families or silently fall back to another revision.

File names, language, region, and release labels aren't detection rules. A file with a valid-looking name but an unsupported or invalid payload remains unsupported or malformed according to the rules above.

## Getting a save file

FullDex reads a save file that you export yourself. It doesn't read cartridges directly.

### From a cartridge

Reading a Game Boy cartridge requires a cartridge reader that connects to a computer, such as the Epilogue GB Operator or the BennVenn Joey Jr. Use the reader's software to back up the cartridge's save, and open the backup in FullDex.

### From an emulator

Game Boy emulators such as mGBA, SameBoy, and BGB keep the save in a `.sav` file, usually next to the ROM or in the emulator's save folder. Open that file in FullDex.

### From the Nintendo 3DS Virtual Console

Reading saves from a console requires a console that runs homebrew applications.

1. Install a homebrew save manager, such as [Checkpoint](https://github.com/BernardoGiordano/Checkpoint).
2. Start the save manager, select the Virtual Console game, and make a backup of its save data.
3. Turn off the console, and copy the backup folder from the SD card to your computer. Checkpoint stores backups in `/3ds/Checkpoint/saves/` on the SD card.
4. In FullDex, select the `sav.dat` file from the backup folder, or drag it onto the window.

FullDex opens the file read-only and never writes to it. Close the emulator or the game before copying the file, so that the save is complete.

## Implementation boundary

The adapter accepts Game Boy saves through PKHeX.Core, while repository tests use synthetic shape fixtures and boundary cases. A synthetic save that PKHeX.Core creates from scratch has empty party and box lists without their end markers, so the detector doesn't identify it; the test fixtures add the markers before PKHeX.Core writes the checksum. Real save files aren't committed; any legally distributable fixture requires provenance and redistribution-rights documentation under the [legal and data policy](legal-and-data.md).

The `SaveFileKind.GameBoy` platform is defined, and the top bar names it "Game Boy". The adapter maps the seen and caught Pokédex flags of Red, Blue, and Yellow saves, and records whether Yellow created the save by reading it as the Yellow family.
