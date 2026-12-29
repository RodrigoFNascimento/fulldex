# Desktop quality checks

This page describes the automated checks for the Avalonia desktop application. The markup checks run in `FullDex.Desktop.Tests.Unit`, and the window checks in `FullDex.Desktop.Tests.Integration`. Neither needs a graphical test session.

## Accessibility

`MainWindow.axaml` and the screens' views must provide an `AutomationProperties.Name` value for every interactive control. The check also prevents literal `Text`, `Content`, and `Title` values in them. It reads every `.axaml` file in `src/FullDex.Desktop` and its folders, except the theme, so it covers a new view without a change to the tests. Use a binding or a value from `FullDex.Desktop.Resources.UiText` instead.

Two more checks keep the [keyboard navigation](ui-design.md#keyboard-navigation) contract: the species list comes after the search box and before the detail tabs in the markup, so Tab follows that order, and every detail tab's `ScrollViewer` has the `tabContent` class, which makes it focusable and scrollable with the keyboard. A last check rejects tooltips, because no information may appear only on hover.

`ThemeContrastTests` verifies that the theme's text colors have a contrast of at least 4.5:1 with the surfaces they appear on, in both themes, and white text with every type badge. When a view puts a text color on another surface, add the pair to the test. It also verifies that only the sprites of species not seen, and of species and forms the player doesn't own, are faded with `Opacity`. It doesn't notice other text made fainter with `Opacity`.

The checks cover the markup contract, and the [window checks](#window) cover the main keyboard paths. Verify keyboard navigation and a screen reader manually on each supported desktop platform before a release. The tests don't show whether a screen reader reads a status message, so listen for one too, for example after opening a species that the search hides from the Collection, and for the error banner after opening a file that isn't a save.

When Narrator stays silent, find out what Windows receives: run FullDex in a real window, next to a separate program that handles the UI Automation notification, live region, and focus events. Two things can mislead you:

- Don't let that program walk the window's elements first. Avalonia raises live region events only for elements that a client has visited, so the walk hides the problem.
- Try the program on a source that is known to work, such as `RaiseAutomationNotification` in Windows Forms, before you trust that it received nothing.

## Window

`MainWindowTests` shows the real `MainWindow` without a screen, through the session of `tools/FullDex.UiCheck`, and uses it with key presses and clicks. The tests verify:

- Ctrl+F, the screen shortcuts, Tab and Shift+Tab, Enter, and Escape move the focus as the [keyboard navigation](ui-design.md#keyboard-navigation) contract says.
- Enter on a species in the Planner or the Collection opens it in the Pokédex screen.
- No control or text is cut off on any screen at 1280 × 800, 1000 × 700, and 760 × 520, in Spanish, whose texts are usually longer than the English ones, nor at the 125% and 150% [interface sizes](ui-design.md#interface-size) in the smallest windows that show them. A text shortened with an ellipsis is allowed.
- Everyday tasks, such as removing a game while All my games is shown, take no more clicks than their limit. A change that adds a step to a task fails `Everyday_task_stays_within_its_clicks`. Raise a limit only when the extra click is worth it, and add a row when a feature adds an everyday task.
- An open menu grows with the interface size and keeps its focus.
- Screen readers get a name for every row, choice, and menu item, the Planner's notes, and the whole text of the help, the detail tabs, and the Collection panel. A list row's name comes from its object's `ToString()`, not from the `AutomationProperties.Name` inside its template, so a new row type must override it.

The tests compare focus and areas rather than images, and use the Inter font on every operating system, because the system fonts give texts different sizes. Avalonia allows only one thread to use its windows, so `WindowThread` runs these tests one at a time. To see what a failing test saw, run the tool with the same state, size, and `--lang es`.

## Localization

User-facing desktop text belongs in `src/FullDex.Desktop/Resources/UiText.resx`. Add a culture-specific resource file with the same keys when adding a translation. The automated check loads the neutral and Spanish resources and confirms they produce different localized headings.

Set `CurrentUICulture` before starting the application to preview a translation. The application currently includes English (neutral) and Spanish (`es`) resources.

## Platform packaging

The desktop project declares these single-file publish targets:

- `win-x64`
- `linux-x64`
- `osx-x64`

The project's assembly name is `FullDex`, so the executable is `FullDex.exe` on Windows and `FullDex` on Linux and macOS. Its namespaces and resource names keep `FullDex.Desktop`, and `avares://` resource URIs use `avares://FullDex/`.

Release packages are self-contained: they include the .NET runtime, so users don't install it. The project itself sets `SelfContained` to `false`, because the test and tool projects reference it, and a self-contained executable can't be referenced by one that isn't (NETSDK1151). Publish a self-contained package with `--self-contained true`, as the release workflow does:

```powershell
dotnet publish src/FullDex.Desktop/FullDex.Desktop.csproj -c Release -r win-x64 --self-contained true
```

Replace `win-x64` with another supported runtime identifier when checking a different platform. Do not commit the generated `bin` or `obj` output. The automated check verifies that all supported identifiers and publish settings remain declared in the project file.

Each published package contains `LICENSE`, `THIRD-PARTY-NOTICES.md`, and `licenses/GPL-3.0.txt` next to the executable. The builds include PKHeX.Core, so they're distributed under the GNU GPL version 3 or later. Publish a release only from a tagged commit of the public repository, so that its source code is available. An automated check verifies that the project file still publishes the license files.

## Releases

The [release workflow](../.github/workflows/release.yml) builds the packages that users download. To make a release:

1. Do the manual keyboard and screen reader checks above on each platform you can.
2. Tag a commit on `main` with the version and push the tag:

   ```powershell
   git tag v0.1.0
   git push origin v0.1.0
   ```

   Use a tag such as `v0.2.0-beta.1` for a prerelease.

3. Wait for the workflow. It runs the [CI workflow](../.github/workflows/ci.yml) on Windows, Linux, and macOS, publishes a self-contained build for each runtime identifier with the tag's version, packages it, and creates a draft GitHub release with the packages, a `SHA256SUMS.txt` file, and release notes.
4. Open the draft on the repository's Releases page, check the notes and the packages, and publish it. Copies of FullDex offer the new version from then on, except a prerelease, which they leave out.

Velopack makes the Windows installer and portable `.zip` file, and the Linux AppImage. The macOS package is a plain `.tar.gz` file, which keeps the executable permission but can't update itself.

Installed copies read `releases.win.json` or `releases.linux.json` from the release and download the `.nupkg` file it names, so don't rename or delete those files. Keep the package ID, `FullDexApp`: installed copies look for updates with that ID, and Velopack owns the folder with that name in the user's local application data. The ID must never be `FullDex`, because that folder holds the user's settings and save history. The `vpk` tool in the workflow must have the same version as the `Velopack` package, which an automated check verifies.

The release notes list the `feat`, `fix`, and `perf` commits since the previous version tag, and breaking changes marked with `!`, so write those commit descriptions for users. The notes of a stable release start from the previous stable version, so they include the changes of the prereleases between them.

The packages aren't signed, so Windows SmartScreen and macOS Gatekeeper warn when users open them for the first time.

## Verification

Run the focused checks from the repository root:

```powershell
dotnet test tests/FullDex.Desktop.Tests.Unit/FullDex.Desktop.Tests.Unit.csproj
dotnet test tests/FullDex.Desktop.Tests.Integration/FullDex.Desktop.Tests.Integration.csproj
```

Run the full solution validation before a pull request:

```powershell
dotnet build FullDex.slnx
dotnet test FullDex.slnx
```
