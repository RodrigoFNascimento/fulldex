# FullDex

FullDex is a Pokédex and living dex tracker that reads your Pokémon save files, from the Game Boy games to the Nintendo 3DS games. It's a desktop app for Windows, Linux, and macOS, and it never changes your saves.

Open a save, and FullDex fills in your progress for you:

- **Track your Pokédex**: see which species you've seen, caught, and still need, in the national and regional Pokédexes.
- **Plan your next catch**: find what you can catch, evolve, or breed next, and where.
- **Build a living dex**: see which species and forms you still hold, and which box each one is in.
- **Combine your games**: see your progress across several saves at once.

![The Planner screen: a region map colored by how many species are missing in each place, the list of places, and the species missing in Pallet Town with how to catch each one.](docs/images/planner.png)

*The Planner, with made-up progress. The screenshots on this page show a gray tile in place of each Pokémon sprite; the app loads the real sprites when it runs.*

To get started, [download FullDex](#download), or see the [supported games](#supported-games) and [all features](#features).

## What FullDex doesn't do

FullDex only reads saves. It opens each file read-only and never writes to it, and it doesn't edit, create, or move Pokémon, items, or any other save data. Many Pokémon tools, such as save editors, already focus on changing saves; FullDex focuses on showing your progress in the games as you play them.

FullDex helps you complete a collection, not build a stronger Pokémon. It shows which species, forms, and shiny Pokémon you have, which you're missing, and how to get them. It doesn't cover:

- The IVs, EVs, natures, or stats of your Pokémon, or planning a battle team.
- Breeding for IVs, natures, or egg moves. It does show which missing species you can breed.
- Shiny hunting counters and odds, because saves don't generally record resets or encounters.

Reference data about a species, such as its EV yield and egg groups, is still shown.

## Supported platforms

FullDex runs on Windows, Linux, and macOS. The desktop project builds for 64-bit x86 on each of them (`win-x64`, `linux-x64`, and `osx-x64`), and continuous integration builds and tests it on all three. There are no web, mobile, handheld, or console versions; see [other platforms](docs/platform-ports.md) for what a port would take.

## Supported games

FullDex reads saves from the mainline Generation I to VII games:

| Platform | Games |
| --- | --- |
| Game Boy | Red and Blue, Yellow |
| Game Boy Color | Gold and Silver, Crystal |
| Game Boy Advance | Ruby and Sapphire, Emerald, FireRed and LeafGreen |
| Nintendo DS | Diamond and Pearl, Platinum, HeartGold and SoulSilver, Black and White, Black 2 and White 2 |
| Nintendo 3DS | X and Y, Omega Ruby and Alpha Sapphire, Sun and Moon, Ultra Sun and Ultra Moon |

Saves that you back up from your own games are supported, in any language that PKHeX.Core identifies, including Japanese and Korean Game Boy saves and Nintendo 3DS Virtual Console saves of the Game Boy games. Spin-offs, Pokémon Stadium, the GameCube games, Let's Go Pikachu and Let's Go Eevee, and later Nintendo Switch games aren't supported.

See [Game Boy save support](docs/gb-save-support.md), [GBA save support](docs/gba-save-support.md), [Nintendo DS save support](docs/nds-save-support.md), and [Nintendo 3DS save support](docs/3ds-save-support.md) for the save formats and the detection and validation rules.

## Download

Download the package for your operating system from the [Releases page](https://github.com/RodrigoFNascimento/fulldex/releases). Each one includes the .NET runtime, so you don't need to install anything else.

| System | Package | How to run it |
| --- | --- | --- |
| Windows | `win-x64-setup.exe` | Run it to install FullDex. |
| Windows, without installing | `win-x64-portable.zip` | Extract it and run `FullDex.exe`. |
| Linux | `linux-x64.AppImage` | Make it executable and run it. |
| macOS | `osx-x64.tar.gz` | Extract it and run `FullDex`. Apple silicon Macs run it through Rosetta 2. |

FullDex checks for a newer version when it starts and offers to install it. On macOS, it opens the download page instead. To check yourself or turn off the startup check, open the settings menu.

The packages aren't signed, so Windows and macOS warn the first time you open FullDex. To check a download, compare its SHA-256 hash with the release's `SHA256SUMS.txt` file.

## Uninstall

If you installed FullDex on Windows with the setup package, open **Settings** > **Apps** > **Installed apps** and uninstall FullDex there. For the other packages, delete the file or folder that you run FullDex from.

Either way, your settings, progress history, cached sprites and PokéAPI data, and error log stay on your computer, so they're still there if you install FullDex again. To remove them too, close FullDex and delete its data folder:

| System | Data folder |
| --- | --- |
| Windows | `%LOCALAPPDATA%\FullDex` |
| Linux | `~/.local/share/FullDex`, or `$XDG_DATA_HOME/FullDex` if you set that variable |
| macOS | `~/Library/Application Support/FullDex` |

You can't recover the progress history after you delete it. Your save files aren't in this folder, unless you put them there yourself.

## Features

### Opening saves

- Open a save with the file picker or by dragging it onto the window. A file that can't be opened gets a message that says what it is, such as a game or a save state, and what to do.
- On first launch, open a save found in common save folders, shown as cards on the welcome screen, or read there how to find your save file.
- Reopen the last save, or all your games together, on launch, and switch between your five most recent saves from the save button's menu.
- Keep playing while FullDex is open: when the save file changes, the list updates on its own and marks newly caught species as "NEW".
- See what changed since you last opened a save, for example "+6 caught".
- For saves that don't record which game of a pair created them, such as FireRed or LeafGreen, choose the game so that version exclusives and locations match it.

### Pokédex screen

![The Pokédex screen: Pikachu's card and base stats on the left, and the species list with seen and caught markers and type badges on the right.](docs/images/pokedex.png)

- See seen and caught totals and the completion of the current Pokédex, in a theme inspired by the Black 2 and White 2 Pokédex, with light and dark themes.
- Switch between the national and regional Pokédexes, including the three Kalos Pokédexes and the Alola island Pokédexes.
- Browse the species as a list or as a grid, search by name or number, and filter by seen or caught state.
- Filter the list by type, generation, move, or ability, and sort it by number, type, or generation.
- Export the missing species of the current Pokédex as CSV or plain text.
- Read the Pokédex entry of caught species: category, types, height, weight, and description.
- Look up per-game reference data in the detail tabs:
  - **Info**: abilities, gender ratio, catch rate, EV yield, experience, leveling rate, friendship, egg groups, and hatch steps.
  - **Stats**: base stats and type effectiveness, using the save's generation.
  - **Moves**: level-up, TM and HM, egg, and tutor moves, with type, category, and power from the save's game.
  - **Evolution**: the evolution chain and methods that exist in the save's game, with the seen and caught marker on each stage.
  - **Area**: where the species is found, with encounter methods, rates, and conditions, the rate that applies at the current time, and a schematic region map.
  - **Forms**: the forms the save records, such as Unown letters and Vivillon patterns, and which ones you've seen.

Unseen species stay hidden as `?????`, and reference data for species you haven't caught stays hidden too, unless you turn on the spoiler options in the settings menu.

### Planner screen

The Planner lists the species each completion goal still needs:

- **Catchable now**: missing species you can catch at the computer's current time of day or season, with the best place and rate, and a region map colored by how many are catchable in each place.
- **Missing by place**: the missing species of each location, with a region map colored by how many are missing in each place.
- **Ready to evolve**: missing species that a Pokémon you have can evolve into, with the method, and whether you have the item an item evolution needs.
- **Ready to breed**: missing species that a Pokémon you have can hatch, and whether you need a Ditto.
- **Obtainable in this save** and **From other games or events**: how to get each missing species, such as wild, evolution, breeding, gift, in-game trade, version exclusive, transfer from another game, or event only.
- **Rewards**: progress toward each diploma and the Shiny Charm, with the species each one still needs.

### Collection screen

![The Collection screen: the species list with how many of each the save holds and where, and the places of the selected Bulbasaur on the left.](docs/images/collection.png)

- See how many of each species your save holds now and where: the party, each box, the Day Care, the Battle Box, Poké Pelago, and Pokémon fused with Kyurem or Necrozma.
- Find a Pokémon by its box name and slot, as the game shows them, for example "Box 7 · row 2, column 6".
- Show only the species you own or don't own yet, to build a living Pokédex, and see which forms you own for a form living Pokédex.
- Turn on **Shiny** to count only shiny Pokémon, for a shiny living Pokédex. It shows the shiny sprites, which missing species a spare shiny Pokémon can evolve into, and which species can't be shiny. The evolutions, and the species that are shiny only from another game or event, show for a single save, not for All my games.
- Spot the species you have a shiny of by the gold star beside their count, while **Shiny** is off.

### All my games

- Drop or pick several saves at once to add them to **my games**, or add the open one from its menu, and see one combined National Pokédex, Collection, and Planner across them.
- See which of your games can catch, evolve, breed, or get each species you're missing, for example "Catch in Platinum · Evolve in HeartGold".

### Everywhere

- Read the help inside the app: how to find a save, what the symbols, the Collection, and the Planner's goals mean, and how the spoiler options work. Select **?** or press F1.
- Use the app entirely from the keyboard, in English or Spanish.
- Update from inside the app on Windows and Linux.
- Read everything without hovering: no information appears only in a tooltip.
- Resize the window down to 760 × 520 pixels; the layout adapts to small windows.

Sprites come from [PokéSprite](https://github.com/msikma/pokesprite), and Pokédex entries, regional numbering, ability names, move power, and encounter rates come from [PokéAPI](https://pokeapi.co/). Both are loaded at runtime, so these need network access the first time; sprites and PokéAPI responses are cached on your machine. Without network access, the app still shows progress, the Collection screen, and the data that PKHeX.Core bundles.

FullDex keeps its settings, recent saves, and the progress history of each save in the `FullDex` folder of your local application data folder. They stay on your computer, as does the error log described in [Reporting a problem](#reporting-a-problem). To look for updates, FullDex asks GitHub for its latest releases and sends nothing about you or your saves.

## Reporting a problem

Open the settings menu and select **Report a problem**, or fill in the [bug report form](https://github.com/RodrigoFNascimento/fulldex/issues/new?template=bug_report.yml) on GitHub. The menu item fills in your FullDex version and operating system, and nothing is sent until you submit the form.

After an unexpected error, FullDex shows a message and adds the details to `error-log.txt` in its local application data folder. The log stays on your computer. Read it before you paste it in a report, because it can contain file names. Don't attach save files to issues.

## Technology

- C# and .NET 10
- Avalonia UI with MVVM (CommunityToolkit.Mvvm)
- PKHeX.Core behind an infrastructure adapter for save parsing and per-game data
- PokéAPI and PokéSprite for runtime reference data and sprites
- Velopack for installers and updates from GitHub Releases
- xUnit v3 and NSubstitute for tests

## Repository layout

```text
src/
  FullDex.Domain/          Framework-independent domain models
  FullDex.Application/     Use cases and parser ports
  FullDex.Infrastructure/  PKHeX.Core and file-system integrations
  FullDex.Desktop/         Avalonia application and view models
tests/
  FullDex.<Project>.Tests.Unit/         In-memory tests, and the desktop markup checks
  FullDex.<Project>.Tests.Integration/  Tests with files on disk or the real PKHeX.Core
  FullDex.Tests.Architecture/           Dependency rules between the projects
tools/
  FullDex.RegionMapTools/  Developer commands for drawing and checking region maps
  FullDex.UiCheck/         Developer command that checks the desktop window without a screen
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

## AI use

AI coding assistants wrote most of FullDex's code, tests, and documentation, directed and reviewed by the maintainer. The app itself uses no AI and sends your saves nowhere, and none of its images come from an image-generation model. See [AI use](docs/ai-use.md) for what the assistants did and how to find the commits they helped write.

## Legal and data boundaries

FullDex is an unofficial fan project. It isn't affiliated with, endorsed by, or sponsored by Nintendo, Creatures Inc., GAME FREAK inc., or The Pokémon Company. Pokémon, Pokédex, and the names of the Pokémon games and Nintendo consoles are trademarks of their respective owners, and FullDex uses them only to describe the games and saves it works with.

FullDex doesn't distribute ROMs, sprites, audio, or proprietary binaries. Apart from the few names and numbers visible in this page's screenshots, the repository holds no game text or data, but FullDex builds include PKHeX.Core, which bundles game data such as base stats, learnsets, and the names of species, moves, and items in several languages. Sprites and Pokédex entries are loaded at runtime from PokéSprite and PokéAPI and aren't distributed.

FullDex processes files selected by the user. The repository must not contain ROMs, save files, extracted game text, sprites, audio, proprietary binaries, or other copyrighted game assets. Reference data must have a documented, lawful source and provenance. Data loaded at runtime from PokéAPI and PokéSprite is not committed or redistributed.

PKHeX.Core is an implementation dependency, not a license to redistribute game content. Keep it behind `FullDex.Infrastructure` so the rest of the application remains independent of save-format libraries.

Read [docs/legal-and-data.md](docs/legal-and-data.md) before adding fixtures or reference data.

## Supporting FullDex

If FullDex helped you, you can support its development on [GitHub Sponsors](https://github.com/sponsors/RodrigoFNascimento) or [Ko-fi](https://ko-fi.com/rodrigofnascimento).

## License

FullDex's own source code is licensed under the [MIT License](LICENSE), and contributions are accepted under the same license. You can reuse that code under MIT terms in any project.

FullDex builds include [PKHeX.Core](https://github.com/kwsch/PKHeX), which is licensed under the GNU General Public License version 3 or later. A FullDex build as a whole is therefore distributed under the [GNU GPL version 3 or later](licenses/GPL-3.0.txt). The MIT License is compatible with the GPL, so both apply without conflict. See [third-party notices](THIRD-PARTY-NOTICES.md) for every package and its license.

## Documentation

- [AI use](docs/ai-use.md)
- [Architecture](docs/architecture.md)
- [ADR 0001: Keep save parsing behind inward-facing application ports](docs/adr/0001-layered-dependency-boundaries.md)
- [ADR 0002: Keep FullDex a desktop app until a port is planned](docs/adr/0002-desktop-only-until-a-port-is-planned.md)
- [Contributing](CONTRIBUTING.md)
- [Desktop quality checks](docs/desktop-quality-checks.md)
- [Development guide](docs/development.md)
- [Game Boy save support](docs/gb-save-support.md)
- [GBA save support](docs/gba-save-support.md)
- [Legal and data policy](docs/legal-and-data.md)
- [Nintendo 3DS save support](docs/3ds-save-support.md)
- [Nintendo DS save support](docs/nds-save-support.md)
- [Other platforms](docs/platform-ports.md)
- [Roadmap](docs/roadmap.md)
- [UI design](docs/ui-design.md)
