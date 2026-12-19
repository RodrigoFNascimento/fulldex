# Architecture

This page explains where code belongs in FullDex. It is for contributors who need to add a parser, use case, or screen without weakening the dependency boundaries.

## Layers

```text
FullDex.Desktop
	-> FullDex.Application
	-> FullDex.Infrastructure -> PKHeX.Core
FullDex.Application -> FullDex.Domain
FullDex.Infrastructure -> FullDex.Domain
```

- **Domain** contains framework-independent concepts such as save kinds and Pokédex progress. It must not reference Avalonia, PKHeX.Core, file-system APIs, or UI concerns.
- **Application** defines user-facing use cases and ports, such as reading a save stream. It coordinates work but does not know how a file format is decoded.
- **Infrastructure** implements ports using PKHeX.Core, file access, and external data stores. Keep format-specific code here.
- **Desktop** is the composition root. It owns Avalonia views, MVVM view models, dependency wiring, and user interaction.

Dependencies point inward. If a lower layer needs an abstraction, define the abstraction in the innermost layer that owns the policy and implement it in an outer layer.

## Save parsing flow

1. The desktop layer asks the user to select a save file, or opens a recent save or one found in a common save folder.
2. An application use case passes a read-only stream to `ISaveFileParser`.
3. Infrastructure detects a supported save format and uses PKHeX.Core to read blocks and bitfields.
4. Infrastructure maps the result to domain types such as `PokedexProgress`.
5. The view model exposes the mapped data to Avalonia bindings.

FullDex only reads saves. No layer writes to a save file or changes the Pokémon in it.

The parser must validate file length, format, checksums, and version-specific assumptions before reporting progress. A malformed or unsupported file should produce a user-facing error, not partial or guessed data.

## Reference data

Static data does not belong in parser classes or view models. The first schema uses versioned JSON in a separate data component because the initial reference data is static and benefits from readable, reviewable files without a database dependency. Include provenance metadata and map the data to application-facing records. Move to SQLite only if dataset size or query volume requires indexed storage. The schema must support external wiki-style sources without making the domain depend on a particular provider.

External wiki-style data crosses the boundary through `IExternalReferenceDataMapper` in the Application layer. `ExternalReferenceDataMapper` in Infrastructure validates provider-neutral source keys and stable species identifiers, then returns `ReferenceDataEntry` values. Provider-specific retrieval, transport models, URLs, and SDKs remain in Infrastructure; no concrete provider is required by the application.

Per-game species data comes from `ISpeciesGameDataProvider`, one species at a time. `SpeciesGameIndex` in the Application layer reads it for every species of the save's game, so the catch planner can ask which species are found in a location. Building the index runs the PKHeX.Core encounter generator for each species and takes up to a few hundred milliseconds, so `MainWindowViewModel` builds it on a background task after a save is shown, cancels the build when another save is opened, and keeps the index when the same save is read again. The index lives in memory only; a file cache isn't needed at this cost. It reads the locations of every game of the family, so that it can tell version exclusives apart, and works out how each species can be obtained (`SpeciesAcquisition`). A second build in a Release console project takes between 12 ms (Yellow) and about 320 ms (X and Y, and Black and White), and the first build up to about 370 ms.

## Updates

`IAppUpdater` in the Application layer finds and installs newer versions, and `GitHubAppUpdater` in Infrastructure implements it with Velopack and the repository's GitHub releases. `Program` starts Velopack before any UI, because Velopack runs the executable with its own arguments while it installs or updates it. A copy that Velopack didn't package, such as the macOS one, reads the latest release from the GitHub API and only links to it. `UpdatesViewModel` holds the update options and what the menu and the note show.

## Extension points

- Add a format-specific parser behind `ISaveFileParser` or a format registry.
- Add a reference-data provider behind an application interface.
- Add a new view model without moving parsing or business rules into the view.
- Link external presentation assets through the desktop layer without committing copyrighted asset files.
- Add test fixtures only when their distribution and provenance are documented.
