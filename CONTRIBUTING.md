# Contributing to FullDex

Thank you for contributing to FullDex. This guide explains how to set up the repository, make changes, and prepare a pull request.

## Before you begin

Read these documents before making changes:

- [Development guide](docs/development.md) for setup, build, test, and feature-development procedures.
- [Architecture guide](docs/architecture.md) for project boundaries and dependency direction.
- [Legal and data policy](docs/legal-and-data.md) before adding fixtures, reference data, or other external content.
- [Roadmap](docs/roadmap.md) for planned work and supported scope.

## Set up the repository

Install the .NET 10 SDK and use a desktop environment supported by Avalonia. From the repository root, restore and build the solution:

```powershell
dotnet restore FullDex.slnx
dotnet build FullDex.slnx
```

Run the test suite with:

```powershell
dotnet test FullDex.slnx
```

To run the desktop application locally:

```powershell
dotnet run --project src/FullDex.Desktop/FullDex.Desktop.csproj
```

## Make changes

- Keep dependencies pointing inward: domain code must not depend on Avalonia or PKHeX.Core.
- Keep save-format parsing in infrastructure, not in views or view models.
- Add or update domain and application contracts before infrastructure implementations.
- Add tests for valid, invalid, truncated, and unsupported input where applicable.
- Use xUnit v3 and explicit `// Arrange`, `// Act`, and `// Assert` sections in tests.
- Name each test as a sentence that states the behavior and, when it matters, the condition. See [test names](docs/development.md#test-names).
- Use NSubstitute when a test requires a mock or substitute.
- Prefer synthetic byte arrays for parser tests. Do not commit real save files.
- Add XML documentation for public and internal members unless the repository guidance excludes the member.
- Update the roadmap when a planned feature is completed.

## Data and licensing

Do not commit ROMs, save files, sprites, extracted game text, audio, proprietary binaries, or reference data without documented provenance and redistribution rights. Do not attach save files or copyrighted assets to issues or pull requests. See the [legal and data policy](docs/legal-and-data.md) for the complete requirements.

## Pull requests

Before opening a pull request:

- Run the relevant focused tests, then the full test suite.
- Confirm that the solution builds with .NET 10.
- Run the [format check](docs/development.md#checking-the-format).
- Confirm that documentation reflects the supported behavior.
- Confirm that new dependencies are justified and scoped to the outermost layer that needs them.
- Confirm that no prohibited data or assets are included.
- Use a conventional commit message when creating commits. See the [conventional commit guidance](.claude/skills/conventional-commit/SKILL.md).

Describe the behavior changed, the tests you ran, and any limitations or follow-up work in the pull request.

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE). FullDex builds are distributed under the GNU GPL version 3 or later because they include PKHeX.Core. See [License](README.md#license).

When you add, remove, or update a package, update [third-party notices](THIRD-PARTY-NOTICES.md) with its version, license, and source, and check that its license is compatible with the GPL version 3.
