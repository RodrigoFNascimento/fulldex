# Other platforms

This page records what it would take to run FullDex outside the Windows, Linux, and macOS desktop builds: in a web browser, on Android and iOS, on handheld devices, and on game consoles. Read it before you plan a port, so you don't have to repeat the assessment. [ADR 0002](adr/0002-desktop-only-until-a-port-is-planned.md) records the decision that follows from it: no port is planned, and only preparation work that improves the desktop app is on the [roadmap](roadmap.md#code-health).

The assessment was made in November 2026 against Avalonia 11.3, .NET 10, and PKHeX.Core 25.11, by reading the code. The section on Linux-based retro handhelds was extended in January 2027 against Avalonia 12.2, from published device specifications and FullDex's screens rendered at those sizes. No prototype was built. Statements marked **Unverified** need a prototype before you rely on them.

## Summary

The following table lists each platform, whether a port is practical, and the main obstacle:

| Platform | Practical | Main obstacle |
|---|---|---|
| Web browser | Yes | Download size and canvas rendering |
| Android, including Android retro handhelds | Yes | Phone layout |
| iOS and iPadOS | Code yes, distribution hard | Signing and sideloading rules |
| Apple Silicon Macs and ARM64 Linux | Yes | None beyond a build target |
| Linux-based retro handhelds | Possible, niche | Small screens, no desktop, varied firmware |
| PlayStation Vita, Nintendo 3DS, other consoles | No | No .NET runtime |

## What every port shares

Avalonia supports the browser, Android, and iOS, so a port adds a startup project instead of rewriting the interface. Every port needs the same first step:

- Move the views, view models, themes, `RegionMapView`, and `UiText` resources from `FullDex.Desktop` into a shared Avalonia library, for example `FullDex.UI`.
- Move the content of `MainWindow` into a user control, because the browser and mobile hosts show a single view instead of a window. Each screen is already a user control, so this leaves the top bar, the banners, and the shared keyboard shortcuts and drag-and-drop handlers in `MainWindow.axaml.cs`.
- Split `CompositionRoot` into a shared part and a per-platform part for storage and file access.
- Update the `FullDex.Desktop.Tests.*` projects, `FullDex.Tests.Architecture`, `FullDex.RegionMapTools`, and `FullDex.UiCheck`, which reference `FullDex.Desktop` directly. `FullDex.Desktop.Tests.Unit` also reads its `.axaml` files.

The Domain, Application, and Infrastructure layers carry over. PKHeX.Core is managed code, and `PkhexSaveFileParser` reads from a stream, so it doesn't depend on where the file comes from.

## Web browser

The recommended form is an Avalonia WebAssembly build that runs entirely in the browser. Save files never leave the user's device, and the site is static files, so free static hosting works.

The port needs the following changes:

- Browser storage adapters for the preferences and the PokéAPI cache. `File` calls in the browser write to an in-memory file system that's cleared on reload. Browser storage is asynchronous, so the adapters need an async port.
- A bundled font, because the browser has no system fonts.
- An update to the PokéAPI section of the [legal and data policy](legal-and-data.md): browsers don't let the page set the `FullDex` user agent.

PokéAPI and the PokéSprite raw GitHub URLs allow cross-origin requests, so the existing `HttpClient` calls can stay.

Risks:

- **Unverified:** the first download is likely tens of megabytes, because PKHeX.Core is large and its reflection limits trimming.
- **Unverified:** how well Avalonia supports dropping files onto the page. The file picker works as a fallback.
- Avalonia draws the interface on a canvas. Screen-reader support is weaker than on the desktop, text can't be selected, and search engines don't index the content.

Alternatives considered:

- A server that receives uploaded saves. Rejected: users would upload their save files, and hosting would cost money.
- A Blazor rewrite of the interface. Gives native HTML and better accessibility, but rewrites every view. Worth it only if accessibility or search indexing becomes a requirement.

## Android

Android is the easiest native port, and it also covers Android retro handhelds such as Retroid and AYN devices, which are a core audience for GBA and DS emulation.

- `File` calls and `LocalApplicationData` map to the app's private storage, so the preferences store and the PokéAPI cache work unchanged.
- The system file picker reaches the folders where emulators keep their saves.
- The `MinWidth="760"` window minimum doesn't fit a phone, so the species list and detail panel need a stacked layout. Tablets fit the current layout.
- Building needs only the .NET `android` workload, which runs on Windows.
- Distribution by sideloading: sign the APK with a project key, attach it to GitHub Releases, and users allow installs from unknown sources once. Tools such as Obtainium can keep it updated. F-Droid builds from source, and its .NET support is limited.

## iOS and iPadOS

The code can run on iOS, but distribution outside the App Store is hard enough that the web app is the better way to reach iPhone and iPad users.

- Building and signing need macOS and Xcode, or a macOS CI runner.
- iOS doesn't allow just-in-time compilation, so .NET compiles ahead of time. **Unverified:** whether PKHeX.Core's reflection works under ahead-of-time compilation.
- The file picker only reaches saves that the emulator exposes in the Files app.

The distribution options all have limits:

- A free Apple ID, through AltStore or SideStore: the app expires after 7 days and a device holds at most 3 such apps.
- A paid Apple Developer Program membership with ad-hoc builds: each device must be registered, up to 100 per year.
- TestFlight: up to 10,000 testers, but builds expire after 90 days and go through a light review.
- Alternative app marketplaces in the EU: need a paid membership and Apple's notarization, and reach only EU users.
- The App Store: unlikely. Review may reject a Pokémon save tool over Nintendo's intellectual property, and the GNU GPL that covers PKHeX.Core conflicts with the App Store terms.

## Other desktop targets and handhelds

- **Apple Silicon Macs:** the project publishes `osx-x64` but not `osx-arm64`, so M-series Macs run FullDex through Rosetta. Adding the runtime identifier is the whole change.
- **ARM64 Linux**, such as Raspberry Pi and ARM laptops: add the `linux-arm64` runtime identifier.
- **Handheld PCs**, such as the Steam Deck: not a port. They run the Linux or Windows build like any other PC. What differs is a small screen and a controller, which the [interface size](ui-design.md#interface-size) and [keyboard navigation](ui-design.md#keyboard-navigation) cover on any PC, with a tool such as Steam Input mapping the controller to keys.
- **Linux-based retro handhelds**, such as Anbernic devices running KNULLI, ROCKNIX, or muOS: see [Linux-based retro handhelds](#linux-based-retro-handhelds).
- **Chromebooks:** covered by the web app or the Android build.

### Linux-based retro handhelds

The screens are the main obstacle, not the memory. The following table shows the layout with its 760 × 520 minimum removed. The last column is the room left when 12-pixel text is enlarged to 1.9 mm, about the size of small text on a phone:

| Device | Screen | Result | Height of 12-pixel text | Room at a readable size |
|---|---|---|---|---|
| Anbernic RG DS Plus | Two 4.3-inch, 1024 × 768 | Fits | 1.0 mm | 550 × 410 on each |
| Anbernic RG34XX | 3.4-inch, 720 × 480 | Three list rows, shortened text | 1.2 mm | 450 × 300 |
| Anbernic RG35XX SP | 3.5-inch, 640 × 480 | Two list rows, names and controls cut off | 1.3 mm | 450 × 335 |

A port therefore needs its own layout of about 450 × 300, which shows one panel at a time, and can't shrink the desktop one. The rest of what it takes:

- **Memory:** these devices have 1 GB. The headless window peaked below 190 MB on Windows without sprites. A self-contained `linux-arm64` build compiles without code changes and takes about 120 MB on disk.
- **Display:** `Avalonia.LinuxFramebuffer` draws without a desktop, through DRM. **Unverified:** whether it works with each firmware's graphics driver, and whether it can use both screens of a dual-screen device.
- **Input and files:** PortMaster's `gptokeyb` maps the buttons to keys. Search needs an on-screen keyboard, and opening a save needs a file browser inside the app.

These devices matter mostly as a source of saves, which don't need a port: a save's layout depends on the game and on the emulator or flash cartridge that wrote the file, not on the device it ran on. Players can copy the file to a computer, or keep a folder in sync with a tool such as Syncthing, because FullDex reloads a save when a file replaces it. **Unverified** with Syncthing itself.

## Game consoles

The PlayStation Vita, Nintendo 3DS, Nintendo Switch, and other consoles aren't practical targets:

- Vita and 3DS homebrew is written in C or C++ with community toolchains such as VitaSDK and devkitARM. No .NET runtime exists for them, and .NET's ahead-of-time compiler doesn't target them.
- Their browsers don't support WebAssembly, so the web app doesn't run on them either.
- A port would mean a second codebase in C++, and a re-implementation of the save parsing that PKHeX.Core provides.
- On the 3DS, reading saves directly from the cartridge is the one real benefit, and PKSM already does it.
- Official console development needs approved developer accounts and proprietary toolchains, which a Pokémon save tool won't get.

Reading Nintendo 3DS save files on the desktop is a different matter. The [roadmap](roadmap.md#nintendo-3ds-games) plans it.

## Licensing for any port

Every port that ships PKHeX.Core is distributed under the GNU GPL version 3 or later, like the desktop builds. Hosting the web build counts as distribution. Each port must link to the source code of the commit it was built from and include the license files described in the [desktop quality checks](desktop-quality-checks.md).

## Work deferred until a port is planned

The following preparation only pays off for a port, so it waits until a port is planned. Each item names the port that needs it:

| Work | Needed by |
|---|---|
| Shared `FullDex.UI` library and a `MainView` user control | Every port |
| Async storage port with browser storage adapters | Web |
| Storage locations passed in instead of built in `CompositionRoot` | Web |
| JSON source generation for the preferences document | Web, iOS (trimming and ahead-of-time compilation) |
| Trimming and ahead-of-time analyzers, and a trimmed publish job in CI | Web, iOS |
| Sprite `HttpClient` created by the composition root | Web, if requests need different settings |
| Named input actions and an SDL-based gamepad adapter | Android handhelds, Linux handhelds |
| Stacked layout for narrow screens | Android, iOS, web on phones, Linux handhelds |
| Pan and zoom on region maps | Android, iOS, web on phones |
| Bundled font | Web, or any build where system fonts look wrong |

Recommended order once a port is planned: the shared UI library, then the web build, then an Android APK, then the `osx-arm64` and `linux-arm64` builds and a Steam Deck Flatpak. A native iOS build comes last, and only if the web app doesn't meet the need.
