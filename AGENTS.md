# AGENTS.md

This is the single source of instructions for AI coding agents working in this repository. It applies to every task, whichever agent you are (GitHub Copilot, Claude Code, or another tool that reads `AGENTS.md`).

Tool entry points load this file:

- GitHub Copilot reads `AGENTS.md` directly; [.github/copilot-instructions.md](.github/copilot-instructions.md) points here as a fallback.
- Claude Code reads [CLAUDE.md](CLAUDE.md), which imports this file.

Put shared guidance here, not in a tool-specific file. Use the tool-specific files only for behavior that applies to that tool alone.

## Project context

FullDex is a .NET 10 Avalonia desktop application that reads user-supplied Game Boy, Game Boy Color, Game Boy Advance, Nintendo DS, and Nintendo 3DS save files and displays Pokédex progress. It only reads saves: it never writes to a save file or changes the Pokémon in it. Format support is added only when its assumptions and fixtures are tested.

## Project map

- `src/FullDex.Domain`: framework-independent domain models.
- `src/FullDex.Application`: use cases and ports.
- `src/FullDex.Infrastructure`: PKHeX.Core integration, file access, and external data adapters.
- `src/FullDex.Desktop`: Avalonia views, MVVM view models, and composition, in a folder per feature that shares the `FullDex.Desktop` namespace.
- `tests/`: tests aligned with the source boundaries.
- `docs/`: architecture, development, legal/data policy, roadmap, and UI design.

Before changing the desktop interface, read [the UI design notes](docs/ui-design.md) and check the open items in [the roadmap](docs/roadmap.md).

Before proposing or planning a port to another platform (web, mobile, handhelds, or consoles), or preparation work for one, read [ADR 0002](docs/adr/0002-desktop-only-until-a-port-is-planned.md) and [the platform assessment](docs/platform-ports.md). Preparation that only a port needs waits until a port is planned.

Keep dependencies pointing inward. Do not reference Avalonia or PKHeX.Core from the domain. Do not put save-format parsing in view models.

Before adding data or fixtures, read [the legal and data policy](docs/legal-and-data.md). Never commit ROMs, save files, sprites, extracted game text, proprietary binaries, or reference data without documented provenance and redistribution rights.

## Build and test

Run from the repository root:

```powershell
dotnet restore FullDex.slnx
dotnet build FullDex.slnx
dotnet test FullDex.slnx
dotnet run --project src/FullDex.Desktop/FullDex.Desktop.csproj
```

Run the narrowest relevant test project first, for example:

```powershell
dotnet test tests/FullDex.Desktop.Tests.Unit/FullDex.Desktop.Tests.Unit.csproj
```

If `dotnet build`, `dotnet test`, or `dotnet run` fails because files in `bin/Debug` are locked by FullDex or Microsoft Visual Studio (MSB3027 or MSB3021), the app is probably still running from Visual Studio. Ask the user in one line to stop it, naming the locking process from the error, and rerun the same command after they confirm. Don't switch to `-c Release` or another output folder to get around the lock.

See [the development guide](docs/development.md) and [the desktop quality checks](docs/desktop-quality-checks.md) for details.

## Testing standards

- Use xUnit v3 for every test project; do not introduce xUnit v2 packages.
- Every test must contain explicit `// Arrange`, `// Act`, and `// Assert` sections.
- Name each test as a short sentence that states the behavior, with underscores between the words, such as `Falls_back_to_english_when_the_preferred_language_has_no_name`. State the condition whenever the result depends on it. Don't use `Method_When_Should` names. See [test names](docs/development.md#test-names).
- Use NSubstitute when mocking is required; do not add another mocking framework without a documented decision.
- Name every test project `FullDex.<project under test>.Tests.<kind>`, without the project when it tests the whole solution, as in `FullDex.Tests.Architecture`. Put each test in the project of its kind:
  - `Unit`: runs in memory. It can read the markup and project files copied to the test output, but writes no files and uses no real PKHeX.Core.
  - `Integration`: uses files on disk or the real PKHeX.Core.
  - `Architecture`: checks which projects and frameworks each project references. Preserve the dependency rules with the tests in `tests/FullDex.Tests.Architecture`.
- Prefer synthetic byte arrays for parser tests. Never commit real save files.

## Repository rules

- Follow the user's requirements exactly and keep changes focused on the requested task.
- Inspect the relevant existing files before editing them.
- Follow the repository's existing language, framework, naming, formatting, and architectural conventions.
- Prefer minimal, maintainable changes over workarounds or unrelated cleanup.
- If you can't determine a requirement or pattern from the code, tests, or documentation, ask instead of inventing it.
- Keep the repository impersonal, because any developer can work on it or fork it. Don't record who a developer is, or which devices, games, or saves they have, play, or tested with. State what was checked and how instead.
- Offer an ADR in `docs/adr` only for a decision that is hard to reverse, is surprising without its context, and had real alternatives. To change an accepted decision, add an ADR that replaces it and update the status of the old one instead of rewriting it.
- Name an argument whose meaning isn't clear at the call, especially a boolean or a number, as in `Refresh(keepSelection: true)`.
- Update `docs/roadmap.md` when a planned feature is completed, and keep its checkbox state accurate.
- Validate changes with the narrowest relevant tests or build checks before finishing. Report which checks you ran and their results, and never claim one that you didn't run.
- Fix compiler warnings, which fail the build, instead of suppressing them.
- After changing C# files, run `dotnet format FullDex.slnx --no-restore --verify-no-changes` and fix what it reports, such as unused `using` directives.
- Add XML documentation comments to all public and internal members. Put `<summary>` and `</summary>` on their own lines, even for a short summary. Do not duplicate comments on interface implementations when documentation is inherited automatically, and do not document members used only by framework conventions.
- Write commit messages in the Conventional Commits format (see the `conventional-commit` skill).

## Lessons learned

Keep what you learn in the repository, not in a tool's private memory, so every agent and contributor benefits.

When you finish a roadmap item:

1. List what you learned while doing it: facts about the save formats or game data, pitfalls, workflow steps that worked or failed, and corrections the user gave.
2. For each lesson, name the file it belongs in: the existing doc, skill, or instruction file that covers that topic. Add a new file only when no existing one fits.
3. Keep the lessons you think are worth it, without asking the user first. Check that the file doesn't already say it, add each lesson to its file, then commit them in a separate `docs:` commit that holds nothing else.
4. Tell the user which lessons you committed and where.

Leave out lessons the code, tests, or git history already record, and lessons that only mattered for that one task.

## Skills

Detailed guidance lives in [.claude/skills](.claude/skills/README.md), one folder per skill with a `SKILL.md` entry file and optional `references/`. Both Claude Code and GitHub Copilot discover skills in this folder automatically. If your tool does not, open the matching `SKILL.md` yourself when a task falls within its scope.

When adding a skill, create `.claude/skills/<name>/SKILL.md` with `name` and `description` frontmatter, then add it to the [skills index](.claude/skills/README.md). Add a skill only for a workflow specific to FullDex; general advice that the code, tests, and docs already enforce costs tokens in every session.
