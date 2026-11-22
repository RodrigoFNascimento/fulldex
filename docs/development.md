# Development guide

This guide is for contributors setting up FullDex or continuing implementation in a new chat.

## Prerequisites

- .NET 10 SDK
- A desktop environment supported by Avalonia
- User-supplied save files for manual validation; never commit them

See the [GBA save support specification](gba-save-support.md) for the supported Generation III save families and detection rules.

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

## Continuous integration

The [CI workflow](../.github/workflows/ci.yml) restores, builds, and tests the solution in the Release configuration on Windows, Linux, and macOS, because the desktop project publishes for all three. It runs on every pull request and on every push to `main`, and you can start it by hand from the Actions tab. A failure on one operating system doesn't cancel the others, so each run shows which platforms are affected.

The `tools/FullDex.RegionMapTools` console project lists a game's places with encounters and draws previews of the region maps. See the region-maps skill in [.claude/skills/region-maps](../.claude/skills/region-maps/SKILL.md) for its commands and the map workflow.

Treat compiler warnings as issues: address every warning introduced by the latest changes before finishing, and verify the result with a build.

## XML documentation

Document every public and internal type and member with concise XML comments that describe its purpose and observable behavior. Add parameter and return descriptions where they clarify the API. Do not duplicate documentation on interface implementations when the contract documentation is inherited automatically, and do not document members used only by framework conventions or generated code.

## Commit messages

Use the [conventional commit skill](../.claude/skills/conventional-commit/SKILL.md) when creating commit messages. Use an allowed type, an optional scope, and a short imperative description, for example:

```text
docs: update development guide
```

## Testing standards

- Use xUnit v3 for every test project. Do not add previous xUnit package versions.
- Add `// Arrange`, `// Act`, and `// Assert` comments to every test, even when one section is short.
- Use NSubstitute when a test requires a mock or substitute. Do not hand-roll mocks for ordinary interface collaboration.
- Keep architecture tests in `FullDex.Architecture.Tests` and update them when a dependency-boundary change is deliberate.
- Prefer synthetic byte arrays for parser tests and keep real save files outside the repository.

## Adding a feature

1. State the user-visible behavior and supported save revisions.
2. Identify the owning layer using [the architecture guide](architecture.md).
3. Add or update domain/application contracts before infrastructure code.
4. Add tests for valid, invalid, truncated, and unsupported input.
5. Keep UI code focused on presentation and interaction.
6. Update documentation when the supported scope changes.
7. Mark the completed planned feature in [the roadmap](roadmap.md) and keep its checkbox state accurate.

## Parser fixture policy

Use synthetic byte arrays for unit tests when they cover a block or bitfield rule. If a real save fixture is essential, keep it outside the repository, document how a contributor can provide it locally, and remove identifying or unrelated data where legally and technically appropriate.

## Pull request checklist

- The solution builds with .NET 10.
- Compiler warnings introduced by the latest changes are addressed.
- Relevant tests pass.
- No ROMs, save files, sprites, extracted game text, or proprietary binaries are included.
- New external data has source, version, license, and update notes.
- New dependencies are justified and scoped to the outermost layer that needs them.
- Documentation reflects the supported behavior.
- Completed planned features are marked in [the roadmap](roadmap.md).
- Tests use xUnit v3, explicit AAA comments, and NSubstitute where mocking is required.
