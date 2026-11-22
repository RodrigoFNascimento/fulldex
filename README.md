# FullDex

FullDex is a cross-platform .NET desktop application for examining Pokédex progress in user-supplied Game Boy Advance and Nintendo DS Pokémon save files. It reports seen and caught state without distributing ROMs, game assets, proprietary binaries, or embedded copyrighted game text.

## Project status

The repository contains the initial architecture and desktop shell. Save-format parsing is not implemented yet. Do not treat the current parser boundary as support for any specific game or save revision.

## Technology

- C# and .NET 10
- Avalonia UI with MVVM
- PKHeX.Core behind an infrastructure adapter for save-file parsing
- JSON or SQLite for separately sourced reference data
- xUnit for tests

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
  FullDex.Architecture.Tests/  Dependency-rule checks
tools/
  FullDex.RegionMapTools/  Developer commands for drawing and checking region maps
docs/                      Architecture and contributor documentation
.github/workflows/         Continuous integration on Windows, Linux, and macOS
```

See [CONTRIBUTING.md](CONTRIBUTING.md) to contribute, [docs/architecture.md](docs/architecture.md) for dependency direction, and [docs/development.md](docs/development.md) for detailed local setup and supported save-format work.

## Build and test

Install the .NET 10 SDK, then run:

```powershell
dotnet restore FullDex.slnx
dotnet build FullDex.slnx
dotnet test FullDex.slnx
dotnet run --project src/FullDex.Desktop/FullDex.Desktop.csproj
```

## Legal and data boundaries

FullDex processes files selected by the user. The repository must not contain ROMs, save files, extracted game text, sprites, audio, proprietary binaries, or other copyrighted game assets. Reference data belongs in a documented JSON or SQLite schema and must have a lawful source and provenance.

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
- [Development guide](docs/development.md)
- [GBA save support](docs/gba-save-support.md)
- [Legal and data policy](docs/legal-and-data.md)
- [Other platforms](docs/platform-ports.md)
- [Roadmap](docs/roadmap.md)
- [UI design](docs/ui-design.md)
