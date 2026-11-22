# Desktop quality checks

This page describes the automated checks for the Avalonia desktop application. The checks run in `FullDex.Architecture.Tests` so they validate the desktop boundary without requiring a graphical test session.

## Accessibility

`MainWindow.axaml` must provide an `AutomationProperties.Name` value for every interactive control. The check also prevents literal `Text`, `Content`, and `Title` values in the view. Use a binding or a value from `FullDex.Desktop.Resources.UiText` instead.

Two more checks keep the [keyboard navigation](ui-design.md#keyboard-navigation) contract: the species list comes after the search box and before the detail tabs in the markup, so Tab follows that order, and every detail tab's `ScrollViewer` has the `tabContent` class, which makes it focusable and scrollable with the keyboard. A last check rejects tooltips, because no information may appear only on hover.

The checks cover the markup contract. Verify keyboard navigation and a screen reader manually on each supported desktop platform before a release.

## Localization

User-facing desktop text belongs in `src/FullDex.Desktop/Resources/UiText.resx`. Add a culture-specific resource file with the same keys when adding a translation. The automated check loads the neutral and Spanish resources and confirms they produce different localized headings.

Set `CurrentUICulture` before starting the application to preview a translation. The application currently includes English (neutral) and Spanish (`es`) resources.

## Platform packaging

The desktop project declares these framework-dependent, single-file publish targets:

- `win-x64`
- `linux-x64`
- `osx-x64`

Publish a local package with:

```powershell
dotnet publish src/FullDex.Desktop/FullDex.Desktop.csproj -c Release -r win-x64 --self-contained false
```

Replace `win-x64` with another supported runtime identifier when checking a different platform. Do not commit the generated `bin` or `obj` output. The automated check verifies that all supported identifiers and publish settings remain declared in the project file.

Each published package contains `LICENSE`, `THIRD-PARTY-NOTICES.md`, and `licenses/GPL-3.0.txt` next to the executable. The builds include PKHeX.Core, so they're distributed under the GNU GPL version 3 or later. Publish a release only from a tagged commit of the public repository, so that its source code is available. An automated check verifies that the project file still publishes the license files.

## Verification

Run the focused checks from the repository root:

```powershell
dotnet test tests/FullDex.Architecture.Tests/FullDex.Architecture.Tests.csproj
```

Run the full solution validation before a pull request:

```powershell
dotnet build FullDex.slnx
dotnet test FullDex.slnx
```
