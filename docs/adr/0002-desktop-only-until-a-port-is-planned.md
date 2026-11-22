# ADR 0002: Keep FullDex a desktop app until a port is planned

- Status: Accepted
- Date: 2026-11-22

## Context

FullDex ships framework-dependent desktop builds for `win-x64`, `linux-x64`, and `osx-x64`. Ports to a web browser, Android, iOS, handheld devices, and game consoles were assessed. [Other platforms](../platform-ports.md) records the assessment for each platform.

The assessment found that the web, Android, and additional desktop targets are practical, that native iOS is limited by distribution rather than code, and that the PlayStation Vita, Nintendo 3DS, and other consoles aren't practical because no .NET runtime exists for them.

Each port needs preparation, such as a shared UI library, an async storage port, and a gamepad input layer. Most of it adds abstraction that the desktop app doesn't need. Done in advance, it costs effort and adds indirection for a port that might never happen.

## Decision

Don't plan any port. Keep the platforms that `FullDex.Desktop` already publishes.

Apply YAGNI and KISS to preparation work:

1. Do preparation work now only when it improves the desktop app on its own. The [roadmap](../roadmap.md#code-health) lists that work:
   - Continuous integration that builds and tests on Windows, Linux, and macOS, because the project already publishes for all three.
   - One PokéAPI file cache instead of three copies of the same logic.
   - Full keyboard navigation, which also gives basic controller use on a Steam Deck through Steam Input.
   - Information that doesn't depend on hovering.
   - A review of the responsibilities in `MainWindowViewModel`.
2. Take the simplest version of each item: keep the file-based cache without a storage port, and extend the existing key handling without an input-action layer.
3. Leave work that only a port needs until a port is planned. [Other platforms](../platform-ports.md#work-deferred-until-a-port-is-planned) lists it, with the port that needs each item.
4. Add a bundled font or a narrow-window layout only if the desktop builds show a real problem.

## Consequences

### Positive

- Every preparation item improves the shipped app, so none of it is wasted if no port happens.
- The code gains no abstraction without a second implementation.
- CI on three operating systems tests the platforms the project already claims to support.
- The assessment and its reasons are recorded, so a future port starts from them instead of repeating the work.

### Negative

- A port starts with the shared UI library refactor, roughly a week of work, before any platform code.
- Problems with trimming or ahead-of-time compilation, which affect the web and iOS, stay hidden until a port turns on the analyzers.
- The assessment ages. Recheck Avalonia, .NET, PKHeX.Core, and platform distribution rules before acting on it.

## Alternatives considered

### Prepare for every port now

Rejected. The shared UI library, async storage port, and input-action layer each add indirection with only one implementation, which YAGNI warns against. The shared UI refactor is mechanical and doesn't get harder later if the UI layer stays tidy.

### Build the web app now

Rejected for now. It's the most useful port, because it also reaches iPhone and iPad users without sideloading, but no user need requires it yet. It's the recommended first port if that changes.

### Port to the Nintendo 3DS or PlayStation Vita

Rejected. It needs a second codebase in C++ and a re-implementation of PKHeX.Core's save parsing. On the 3DS, PKSM already reads saves from the cartridge.
