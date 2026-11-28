# FullDex

FullDex is a cross-platform .NET desktop application for examining Pokédex progress in user-supplied Game Boy Advance and Nintendo DS Pokémon save files. It reports seen and caught state without distributing ROMs, game assets, proprietary binaries, or embedded copyrighted game text.

## Project status

FullDex reads saves from the mainline Generation I to VII games and shows their Pokédex progress:

| Platform | Games |
| --- | --- |
| Game Boy | Red and Blue, Yellow |
| Game Boy Color | Gold and Silver, Crystal |
| Game Boy Advance | Ruby and Sapphire, Emerald, FireRed and LeafGreen |
| Nintendo DS | Diamond and Pearl, Platinum, HeartGold and SoulSilver, Black and White, Black 2 and White 2 |
| Nintendo 3DS | X and Y, Omega Ruby and Alpha Sapphire, Sun and Moon, Ultra Sun and Ultra Moon |

See [Game Boy save support](docs/gb-save-support.md), [GBA save support](docs/gba-save-support.md), [Nintendo DS save support](docs/nds-save-support.md), and [Nintendo 3DS save support](docs/3ds-save-support.md) for the detection and validation rules, and for how to get a save from a Game Boy cartridge, an emulator, or a Nintendo 3DS.

## Features

- Open a save with the file picker or by dragging it onto the window. Unsupported and malformed files get a clear diagnostic.
- See seen and caught totals, and browse the species list in a theme inspired by the Black 2 and White 2 Pokédex.
- Switch between the national and regional Pokédex, search by name or number, filter by seen or caught state, and show or hide unseen species.
- Filter the list by type and generation, sort it by number, type, or generation, and list the evolutions you can do now.
- Track diploma and Shiny Charm progress and list the species each one still needs.
- On first launch, open a save found in the save folders of RetroArch, Citra, Lime3DS, Azahar, OpenEmu, or EmuDeck.
- Read the Pokédex entry of caught species: category, types, height, weight, and description.
- Look up per-game reference data in the detail tabs:
  - **Info**: abilities, gender ratio, catch rate, EV yield, experience, leveling rate, friendship, egg groups, and hatch steps.
  - **Stats**: base stats and type effectiveness, using the save's generation.
  - **Moves**: level-up, TM and HM, egg, and tutor moves, with type, category, and power from the save's game.
  - **Evolution**: the evolution chain and methods that exist in the save's game.
  - **Area**: where the species is found, with encounter methods, rates, and conditions, and a schematic region map.
- Use the app entirely from the keyboard, in English or Spanish.

Sprites come from [PokéSprite](https://github.com/msikma/pokesprite), and Pokédex entries, regional numbering, ability names, move power, and encounter rates come from [PokéAPI](https://pokeapi.co/). Both are loaded at runtime, so these need network access the first time; PokéAPI responses are cached on your machine. Without network access, the app still shows progress and the data that PKHeX.Core bundles.

## Technology

- C# and .NET 10
- Avalonia UI with MVVM (CommunityToolkit.Mvvm)
- PKHeX.Core behind an infrastructure adapter for save parsing and per-game data
- PokéAPI and PokéSprite for runtime reference data and sprites
- Versioned JSON for separately sourced reference data
- xUnit v3 and NSubstitute for tests

## Repository layout

```text
src/
  FullDex.Domain/          Framework-independent domain models
  FullDex.Application/     Use cases and parser ports
  FullDex.Infrastructure/  PKHeX.Core and file-system integrations
  FullDex.Desktop/         Avalonia application and view models
tests/
  FullDex.Domain.Tests/
  FullDex.Application.Tests/
  FullDex.Infrastructure.Tests/
  FullDex.Architecture.Tests/  Dependency rules, desktop quality checks, and view tests
tools/
  FullDex.RegionMapTools/  Developer commands for drawing and checking region maps
docs/                      Architecture, design, and contributor documentation
.github/workflows/         Continuous integration on Windows, Linux, and macOS
```

See [CONTRIBUTING.md](CONTRIBUTING.md) to contribute, [docs/architecture.md](docs/architecture.md) for dependency direction, and [docs/development.md](docs/development.md) for detailed local setup.

## Build and test

Install the .NET 10 SDK, then run:

```powershell
dotnet restore FullDex.slnx
dotnet build FullDex.slnx
dotnet test FullDex.slnx
dotnet run --project src/FullDex.Desktop/FullDex.Desktop.csproj
```

## Legal and data boundaries

FullDex processes files selected by the user. The repository must not contain ROMs, save files, extracted game text, sprites, audio, proprietary binaries, or other copyrighted game assets. Reference data belongs in a documented JSON schema and must have a lawful source and provenance. Data loaded at runtime from PokéAPI and PokéSprite is not committed or redistributed.

PKHeX.Core is an implementation dependency, not a license to redistribute game content. Keep it behind `FullDex.Infrastructure` so the rest of the application remains independent of save-format libraries.

Read [docs/legal-and-data.md](docs/legal-and-data.md) before adding fixtures or reference data.

## License

FullDex's own source code is licensed under the [MIT License](LICENSE), and contributions are accepted under the same license. You can reuse that code under MIT terms in any project.

FullDex builds include [PKHeX.Core](https://github.com/kwsch/PKHeX), which is licensed under the GNU General Public License version 3 or later. A FullDex build as a whole is therefore distributed under the [GNU GPL version 3 or later](licenses/GPL-3.0.txt). The MIT License is compatible with the GPL, so both apply without conflict. See [third-party notices](THIRD-PARTY-NOTICES.md) for every package and its license.

## Documentation

- [Architecture](docs/architecture.md)
- [ADR 0001: Keep save parsing behind inward-facing application ports](docs/adr/0001-layered-dependency-boundaries.md)
- [ADR 0002: Keep FullDex a desktop app until a port is planned](docs/adr/0002-desktop-only-until-a-port-is-planned.md)
- [Contributing](CONTRIBUTING.md)
- [Desktop quality checks](docs/desktop-quality-checks.md)
- [Development guide](docs/development.md)
- [GBA save support](docs/gba-save-support.md)
- [Legal and data policy](docs/legal-and-data.md)
- [Nintendo 3DS save support](docs/3ds-save-support.md)
- [Nintendo DS save support](docs/nds-save-support.md)
- [Other platforms](docs/platform-ports.md)
- [Reference data](docs/reference-data.md)
- [Roadmap](docs/roadmap.md)
- [UI design](docs/ui-design.md)
