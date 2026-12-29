# Development guide

This guide is for contributors setting up FullDex or continuing implementation in a new chat.

## Prerequisites

- .NET 10 SDK, the version CI installs. The .NET 11 SDK also builds the solution, and runs the app and tests if the .NET 10 runtime is installed, but its compiler warnings can differ from those in CI, and a warning fails the build.
- A desktop environment supported by Avalonia
- User-supplied save files for manual validation; never commit them

See the [Game Boy](gb-save-support.md), [GBA](gba-save-support.md), [Nintendo DS](nds-save-support.md), and [Nintendo 3DS](3ds-save-support.md) save support specifications for the supported save families and detection rules.

See the [desktop quality checks](desktop-quality-checks.md) for accessibility, localization, and platform publishing validation.

## Build and test

From the repository root:

```powershell
dotnet restore FullDex.slnx
dotnet build FullDex.slnx
dotnet test FullDex.slnx
dotnet run --project src/FullDex.Desktop/FullDex.Desktop.csproj
```

Run the narrowest test project first while developing a component, then run the full solution test suite before opening a pull request.

Most of the full suite's time goes to `FullDex.Desktop.Tests.Integration`, which takes over a minute because its window tests share one thread. To finish sooner, build the solution once, then run the test projects at the same time, each with `dotnet test <project> --no-build`. Without `--no-build`, the runs build the same files and can lock each other out.

[Directory.Build.props](../Directory.Build.props) sets the target framework and the compiler options of every project. It treats warnings as errors, except NuGet vulnerability alerts, which appear without a code change. Evaluate those when they appear. The desktop project suppresses AVLN3001, which Avalonia reports because `MainWindow` has no parameterless constructor.

### Checking the format

Check the format, the unused `using` directives, and the namespace style, which a normal build doesn't report:

```powershell
dotnet format FullDex.slnx --no-restore --verify-no-changes
```

Run the command without `--verify-no-changes` to fix what it finds. CI runs the same check. The rules are in [.editorconfig](../.editorconfig).

### Checking a change in the app

The [window checks](desktop-quality-checks.md#window) find cut-off controls, but not whether a layout looks right. The `tools/FullDex.UiCheck` console project shows the window without a screen, does key presses and clicks, and reports the visible controls, the focus, and cut-off text, with an image. It uses made-up saves and leaves your own FullDex data alone. Run it with `--help` for its options:

```powershell
dotnet run --project tools/FullDex.UiCheck -- --state Planner --size 760x520
```

Look at a desktop change in the running app as well:

- Use a save from the ignored `design-references/game/` folder, if the project owner has put one there, and copy it to a scratch folder first, so a test that edits or deletes the file leaves the original alone. Never commit a save.
- The app reads and writes the real `preferences.json` (see [UI design](ui-design.md#preferences)). Back it up before a test changes it, for example to list recent saves, and restore it afterward. Write Windows paths with `/` or escaped `\\`: an unescaped `\` makes the file invalid, and the app then quietly loads the defaults. Every save the app reads is also recorded in `save-history.json` in the same folder (see [UI design](ui-design.md#changes-since-the-last-session)), so restore or delete that file too, or the next real session compares with the test saves.
- Agents whose desktop-control tools only reach installed apps can't drive the debug build. Start `src/FullDex.Desktop/bin/Debug/net10.0/FullDex.exe`, capture its window with a PowerShell script that calls the Win32 `PrintWindow` function, and maximize it with `ShowWindow` to see the whole top bar. On a display scaled above 100%, the script must call `SetProcessDPIAware` before `GetWindowRect`, or it captures only the top-left part of the window. Check what needs a click, such as a menu, with tests instead.
- To capture the light or dark theme without opening the settings menu, back up `preferences.json`, set its `"theme"` to `"Light"` or `"Dark"`, capture the window, and restore the backup. Without that setting, the app follows the operating system's theme.
- To see how the app reacts to progress, such as newly caught species, make a copy of a save with fewer catches. A .NET file-based program in the scratch folder, starting with `#:package PKHeX.Core@<the version in FullDex.Infrastructure.csproj>` and run with `dotnet run edit.cs -- <in> <out>`, can load the copy with `SaveUtil.GetSaveFile`, clear flags with `SetCaught(species, false)`, and write it with `save.Write()`. Read the result back to check: this works for a FireRed save, but the cleared flags don't stick in a Platinum save.
- To act like an emulator saving, write a truncated copy over the save, then rename the full copy over it a moment later. The app should reload quietly, without an error banner.
- To check the window with an agent's screen-control tool, ask for access to `FullDex.exe`, the name of the debug build started by `dotnet run`.
- Bulbapedia refuses automated page fetches with HTTP 403, but its pages load in a real browser, such as an agent's built-in browser pane. Use it to check game facts, such as reward requirements, and write them in FullDex's own words.
- Stop the app before the next build, or the build fails with MSB3027 because the files in `bin/Debug` are locked.
- To test a real update without publishing a release, pack two versions of a small throwaway app that compiles `GitHubAppUpdater.cs` and `IAppUpdater.cs`, and serve the newer one from a local server that answers `/api/v3/repos/<owner>/<name>/releases` like GitHub. Pass `http://localhost/<owner>/<name>` as the repository and listen on port 80, because Velopack's `GithubSource` drops the port from the address.
- To see what a development build hides, such as **What's new** in the settings menu, run the app as a published version: `dotnet run --project src/FullDex.Desktop/FullDex.Desktop.csproj --property:Version=<version>`. Use the latest release for the menu without an update, or an older one for the update note. A copy started this way can't update itself, so it offers **Open the download page**. To see the note with **Update and restart**, use `--update <version>` in `tools/FullDex.UiCheck`.

## Updating packages

[Dependabot](../.github/dependabot.yml) opens pull requests every month for newer packages and GitHub Actions.

To check by hand, list the packages that have a newer version, and those with a known vulnerability:

```powershell
dotnet list FullDex.slnx package --outdated
dotnet list FullDex.slnx package --vulnerable --include-transitive
```

When you update a package that ships with the app, also update its version in [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md). The automated check verifies only that the file is published, not that its versions match the project files. When you update Velopack, also update the version of the `vpk` tool in the [release workflow](../.github/workflows/release.yml).

A Dependabot pull request makes neither change, so add them to its branch before merging it.

The projects stay on .NET 10. As of December 2026, .NET 10 and .NET 11 both reach end of support on November 14, 2028, and no dependency needs .NET 11, so moving to it wouldn't extend support.

The tests stay on xUnit v3 package version 3, and Dependabot skips version 4. With version 4, `dotnet test` stops working on the .NET 10 SDK until the repository switches it to Microsoft.Testing.Platform, which also changes the test commands and the `--filter` option.

## Continuous integration

The [CI workflow](../.github/workflows/ci.yml) restores, builds, and tests the solution in the Release configuration on Windows, Linux, and macOS, because the desktop project publishes for all three. It runs on every pull request and on every push to `main`, and you can start it by hand from the Actions tab. A failure on one operating system doesn't cancel the others, so each run shows which platforms are affected. A separate job [checks the format](#checking-the-format) on Linux. The release workflow runs both too before it publishes; see [releases](desktop-quality-checks.md#releases).

The `tools/FullDex.RegionMapTools` console project lists a game's places with encounters and draws previews of the region maps. See the region-maps skill in [.claude/skills/region-maps](../.claude/skills/region-maps/SKILL.md) for its commands and the map workflow.

## XML documentation

Document every public and internal type and member with concise XML comments that describe its purpose and observable behavior. Put the `<summary>` tags on their own lines, even for a short summary:

```csharp
/// <summary>
/// Description here.
/// </summary>
```

Add parameter and return descriptions where they clarify the API. Do not duplicate documentation on interface implementations when the contract documentation is inherited automatically, and do not document members used only by framework conventions or generated code.

## Commit messages

Use the [conventional commit skill](../.claude/skills/conventional-commit/SKILL.md) when creating commit messages. Use an allowed type, an optional scope, and a short imperative description, for example:

```text
docs: update development guide
```

## Testing standards

- Use xUnit v3 for every test project. Do not add previous xUnit package versions.
- Add `// Arrange`, `// Act`, and `// Assert` comments to every test, even when one section is short.
- Use NSubstitute when a test requires a mock or substitute. Do not hand-roll mocks for ordinary interface collaboration.
- Test projects are named `FullDex.<project under test>.Tests.<kind>`. `Unit` tests run in memory, and `Integration` tests use files on disk or the real PKHeX.Core. `FullDex.Tests.Architecture` covers the whole solution, and checks what each project references. When a class has tests of two kinds, split them between the projects under the same class name.
- Update `FullDex.Tests.Architecture` when a dependency-boundary change is deliberate.
- Prefer synthetic byte arrays for parser tests and keep real save files outside the repository.
- Configure every return value of a substituted `ISpeciesGameDataProvider` before calling `MainWindowViewModel.ShowProgress`. Showing a save starts a background task that reads the provider for every species, so a value configured afterward races with that task.
- Don't assert on view model state before the species index is built. The background build can finish before the next line of the test runs, so await `MainWindowViewModel.GameIndexApplied` before asserting on anything that depends on the index.
- The `CreateResult` helpers of the Planner view tests build a save of 151 species, so a species numbered above 151, such as Pichu, isn't in the view and no goal lists it. Pass a larger `total`, such as 386, when a test needs one.
- xUnit v3 doesn't show `Console.WriteLine` output from a test. To time a change, write the results to a file in a temporary test, run it with `-c Release`, and delete the test afterward.

### Running the tests faster

`FullDex.Desktop.Tests.Integration` takes most of the time, because its window tests run one at a time. After one build, run its parts and the other projects at the same time, each in its own terminal, with `--no-build`:

```powershell
dotnet test tests/FullDex.Desktop.Tests.Integration --no-build --filter "FullyQualifiedName~MainWindowTests&DisplayName!~cut_off"
dotnet test tests/FullDex.Desktop.Tests.Integration --no-build --filter "DisplayName~cut_off"
dotnet test tests/FullDex.Desktop.Tests.Integration --no-build --filter "FullyQualifiedName!~MainWindowTests"
```

### Finding gaps with mutation testing

Stryker changes the code in small ways, called mutants, and checks whether a test fails for each one. Use it when you want to know how well the tests cover a rule you changed. It isn't part of CI, and there's no score to reach.

Install the version pinned in [.config/dotnet-tools.json](../.config/dotnet-tools.json):

```powershell
dotnet tool restore
```

Then run it from the folder of the test project, naming the project to change and the files you're interested in:

```powershell
cd tests/FullDex.Domain.Tests.Unit
dotnet stryker --project FullDex.Domain.csproj --test-runner mtp --mutate "**/MythicalPokemon.cs"
```

The HTML report is in the ignored `StrykerOutput` folder. Before you act on it:

- Always pass `--test-runner mtp`. With the default runner, no mutant reaches the xUnit v3 tests, and the score is 0%. Stryker labels this runner a preview.
- Ignore the survivors that only remove a null check or change the text of an exception.
- Confirm any other survivor before writing a test for it. Make the change in the code by hand, run the unit and integration tests of every layer, and undo the change. If the change doesn't compile because of a warning, add `-p:TreatWarningsAsErrors=false` to the test command: a failed build doesn't mean that a test caught the mutant. Stryker runs only one test project, so a test of another layer may already catch the mutant. It also reports false survivors, for example in the code that fills the static tables of `TypeChart`.
- Run it once at a time. Runs at the same time share files in the temporary folder, and their results aren't reliable.

### Test names

Name each test as a short sentence that states the behavior it verifies. Start with a capital letter and put an underscore between the words:

- State the behavior rather than the method that has it. Many tests check a view model, the markup, or a rule of the whole solution, where there's no single method to name, and the name stays true when code moves or is renamed. When a test class covers several methods of one type, a method can be the subject of the sentence, as in `ChooseGame_rejects_a_game_outside_the_choices`.
- State the condition whenever the result depends on it, so a failing test says what broke and when. Put the condition in the subject, as in `Invalid_file_loads_default_preferences`, or at the end with "when", "without", or "until".
- Leave the condition out when the behavior always holds, as in `Every_type_has_a_localized_name`.
- Leave out "should", and don't use the `Method_When_Should` pattern.

| Instead of | Write |
|---|---|
| `Falls_back_to_english` | `Falls_back_to_english_when_the_preferred_language_has_no_name` |
| `System_theme_is_the_default` | `System_theme_is_chosen_when_no_theme_is_saved` |
| `Constructor_WhenDataIsEmpty_ShouldThrow` | `Rejects_empty_save_data` |

## Adding a feature

1. State the user-visible behavior and supported save revisions.
2. Identify the owning layer using [the architecture guide](architecture.md).
3. Add or update domain/application contracts before infrastructure code.
4. Add tests for valid, invalid, truncated, and unsupported input.
5. Keep UI code focused on presentation and interaction.
6. Update documentation when the supported scope changes.
7. Mark the completed planned feature in [the roadmap](roadmap.md) and keep its checkbox state accurate.

To measure the cost of reading reference data before choosing a design, such as reading one value for every species of each game, write a throwaway console project outside the repository that references `src/FullDex.Infrastructure/FullDex.Infrastructure.csproj`, and run it with `dotnet run -c Release`. Time a first and a second pass over the data: the first pass includes loading the PKHeX.Core tables and can take about twice as long. Record the numbers in the roadmap item or the architecture guide, not the project.

A load that `PlannerViewModel.Refresh` starts, such as the Catchable now goal's encounter rates, can finish at once when the provider already has the data in memory. Its continuation then calls `Refresh` again while the first call is still running. Start such a load with `await Task.Yield()`, so it finishes after the list update that started it.

A `ListBox` or `ComboBox` of `SpeciesListOption<T>` needs no item template, because the option's `ToString` returns its label. Leave the template out rather than writing a generic `x:DataType`, and color the label in a style that sets `Foreground` on the item's `/template/ ContentPresenter#PART_ContentPresenter`, because a `TextBlock` selector may not reach the text the default template creates.

Set the text color and weight of a `Button` with text `Content` on the button itself, as `Button.noteAction` does. The default template shows that text in an `AccessText`, which a `TextBlock` selector doesn't match, so the text keeps the theme's default color and can be unreadable in only one of the themes.

`PlannerViewModel.UpdatePlanNotes` sets the line below the name of every species row, not only the rows the list shows. A goal that formats lines for one place, such as Catchable now with a place chosen, is also asked about species that have no encounter there, so its formatter must accept an empty list of encounters and return an empty line.

Check counts from the PKHeX.Core encounter tables against the game before treating them as a bug:

- PKHeX.Core lists every Pokémon that White Forest can have, so about 118 species are White exclusives in the Black and White tables. That count is right.
- PKHeX.Core marks the Pokémon of the Generation III to V places that only an event item opens, such as Navel Rock, Birth Island, and Flower Paradise, as fateful encounters. Later games also mark Pokémon met in the story, such as Deoxys at Sky Pillar in Omega Ruby and Alpha Sapphire, so the flag means an event item only up to Generation V.

When desktop code starts a task that nothing awaits, pass it to `BackgroundTask.Observe`. Otherwise its error is lost, and the player sees neither the result nor a message. See [unexpected errors](ui-design.md#unexpected-errors-and-bug-reports).

## Parser fixture policy

Use synthetic byte arrays for unit tests when they cover a block or bitfield rule. If a real save fixture is essential, keep it outside the repository, document how a contributor can provide it locally, and remove identifying or unrelated data where legally and technically appropriate.

## Pull request checklist

- The solution builds with .NET 10.
- Compiler warnings introduced by the latest changes are addressed.
- The [format check](#checking-the-format) passes.
- Relevant tests pass.
- No ROMs, save files, sprites, extracted game text, or proprietary binaries are included.
- New external data has source, version, license, and update notes.
- New dependencies are justified and scoped to the outermost layer that needs them.
- Documentation reflects the supported behavior.
- Completed planned features are marked in [the roadmap](roadmap.md).
- Tests use xUnit v3, explicit AAA comments, and NSubstitute where mocking is required.
