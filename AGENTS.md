# AGENTS.md

This is the single source of instructions for AI coding agents working in this repository. It applies to every task, whichever agent you are (GitHub Copilot, Claude Code, or another tool that reads `AGENTS.md`).

Tool entry points load this file:

- GitHub Copilot reads `AGENTS.md` directly; [.github/copilot-instructions.md](.github/copilot-instructions.md) points here as a fallback.
- Claude Code reads [CLAUDE.md](CLAUDE.md), which imports this file.

Put shared guidance here, not in a tool-specific file. Use the tool-specific files only for behavior that applies to that tool alone.

## Project context

FullDex is a .NET 10 Avalonia desktop application that reads user-supplied Game Boy Advance and Nintendo DS save files and displays Pokédex progress. The current repository establishes the architecture; format support is added only when its assumptions and fixtures are tested.

## Project map

- `src/FullDex.Domain`: framework-independent domain models.
- `src/FullDex.Application`: use cases and ports.
- `src/FullDex.Infrastructure`: PKHeX.Core integration, file access, and external data adapters.
- `src/FullDex.Desktop`: Avalonia views, MVVM view models, and composition.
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
dotnet test tests/FullDex.Architecture.Tests/FullDex.Architecture.Tests.csproj
```

If `dotnet build`, `dotnet test`, or `dotnet run` fails because files in `bin/Debug` are locked by FullDex.Desktop or Microsoft Visual Studio (MSB3027 or MSB3021), the app is probably still running from Visual Studio. Ask the user in one line to stop it, naming the locking process from the error, and rerun the same command after they confirm. Don't switch to `-c Release` or another output folder to get around the lock.

See [the development guide](docs/development.md) and [the desktop quality checks](docs/desktop-quality-checks.md) for details.

## Testing standards

- Use xUnit v3 for every test project; do not introduce xUnit v2 packages.
- Every test must contain explicit `// Arrange`, `// Act`, and `// Assert` sections.
- Use NSubstitute when mocking is required; do not add another mocking framework without a documented decision.
- Preserve the dependency rules with tests in `tests/FullDex.Architecture.Tests`.
- Prefer synthetic byte arrays for parser tests. Never commit real save files.

## Repository rules

- Follow the user's requirements exactly and keep changes focused on the requested task.
- Inspect the relevant existing files before editing them.
- Follow the repository's existing language, framework, naming, formatting, and architectural conventions.
- Prefer minimal, maintainable changes over workarounds or unrelated cleanup.
- Update `docs/roadmap.md` when a planned feature is completed, and keep its checkbox state accurate.
- Validate changes with the narrowest relevant tests or build checks before finishing.
- Address every compiler warning introduced by the latest changes before finishing.
- Remove all unused `using` statements from C# files.
- Add XML documentation comments to all public and internal members. Do not duplicate comments on interface implementations when documentation is inherited automatically, and do not document members used only by framework conventions.
- Write commit messages in the Conventional Commits format (see the `conventional-commit` skill).

## Lessons learned

Keep what you learn in the repository, not in a tool's private memory, so every agent and contributor benefits.

When you finish a roadmap item:

1. List what you learned while doing it: facts about the save formats or game data, pitfalls, workflow steps that worked or failed, and corrections the user gave.
2. For each lesson, name the file it belongs in: the existing doc, skill, or instruction file that covers that topic. Add a new file only when no existing one fits.
3. Show the list and the target files to the user and ask whether to commit them. Don't write or commit the lessons until the user confirms.
4. After confirmation, add each lesson to its file, then commit them in a separate `docs:` commit.

Leave out lessons the code, tests, or git history already record, and lessons that only mattered for that one task.

## Skills

Detailed guidance lives in [.claude/skills](.claude/skills/README.md), one folder per skill with a `SKILL.md` entry file and optional `references/`. Both Claude Code and GitHub Copilot discover skills in this folder automatically. If your tool does not, open the matching `SKILL.md` yourself when a task falls within its scope:

- **clean-architecture**: dependency direction, application layers, ports and adapters, and isolating business rules from frameworks.
- **clean-code**: readable code, naming, small functions, error handling, and unit-test quality.
- **conventional-commit**: standardized commit messages, commit types, scopes, descriptions, and validation.
- **design-everyday-things**: affordances, signifiers, constraints, feedback, discoverability, and mental models.
- **domain-driven-design**: bounded contexts, aggregates, domain events, ubiquitous language, and domain boundaries.
- **lean-ux**: hypotheses, assumption mapping, collaborative design, experiments, and outcome-focused iteration.
- **microinteractions**: triggers, rules, feedback, loading states, toggles, validation, and state transitions.
- **pragmatic-programmer**: DRY, orthogonality, tracer bullets, design by contract, and reversible decisions.
- **refactoring-patterns**: behavior-preserving refactoring, extracting methods, simplifying conditionals, and reducing technical debt.
- **refactoring-ui**: visual hierarchy, spacing, color, depth, design tokens, and web component styling.
- **region-maps**: FullDex's schematic region maps: drawing rules, the screenshot workflow, the region map tools, location numbers, and the shared map tests.
- **release-it**: timeouts, retries, circuit breakers, bulkheads, health checks, and deployment resilience.
- **software-design-philosophy**: deep modules, information hiding, complexity management, and abstraction design.
- **system-design**: scalable distributed systems, load balancing, caching, queues, database scaling, and capacity planning.
- **technical-documentation**: README files, guides, API references, structure, procedures, voice, and accessibility.
- **top-design**: immersive web experiences, typography, purposeful motion, parallax, and performance-aware animation.
- **ux-heuristics**: usability audits, Nielsen heuristics, cognitive walkthroughs, form usability, and accessibility.
- **web-typography**: font selection, pairing, responsive type scales, line height, and font loading.

When adding a skill, create `.claude/skills/<name>/SKILL.md` with `name` and `description` frontmatter, then add it to the [skills index](.claude/skills/README.md) and the list above.

## Scoped instructions

Area-specific instructions (for example, rules for one project or file type) go in [.github/instructions](.github/instructions/README.md) as `<topic>.instructions.md` files with an `applyTo` glob in the frontmatter. Copilot applies them automatically to matching files. Other agents should read any instruction file whose `applyTo` glob matches the files they are editing.
