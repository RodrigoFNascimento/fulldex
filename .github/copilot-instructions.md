# Copilot guidance

This file is the repository-wide instruction source. Apply these instructions automatically to every task in this repository.

## Project context

FullDex is a .NET 10 Avalonia desktop application that reads user-supplied Game Boy Advance and Nintendo DS save files and displays Pokédex progress. The current repository establishes the architecture; format support is added only when its assumptions and fixtures are tested.

## Project map

- `src/FullDex.Domain`: framework-independent domain models.
- `src/FullDex.Application`: use cases and ports.
- `src/FullDex.Infrastructure`: PKHeX.Core integration, file access, and external data adapters.
- `src/FullDex.Desktop`: Avalonia views, MVVM view models, and composition.
- `tests/`: tests aligned with the source boundaries.
- `docs/`: architecture, development, legal/data policy, and roadmap.

Keep dependencies pointing inward. Do not reference Avalonia or PKHeX.Core from the domain. Do not put save-format parsing in view models.

Before adding data or fixtures, read [the legal and data policy](../docs/legal-and-data.md). Never commit ROMs, save files, sprites, extracted game text, proprietary binaries, or reference data without documented provenance and redistribution rights.

## Testing standards

- Use xUnit v3 for every test project; do not introduce xUnit v2 packages.
- Every test must contain explicit `// Arrange`, `// Act`, and `// Assert` sections.
- Use NSubstitute when mocking is required; do not add another mocking framework without a documented decision.
- Preserve the dependency rules with tests in `tests/FullDex.Architecture.Tests`.

## Repository rules

- Follow the user's requirements exactly and keep changes focused on the requested task.
- Inspect the relevant existing files before editing them.
- Follow the repository's existing language, framework, naming, formatting, and architectural conventions.
- Prefer minimal, maintainable changes over workarounds or unrelated cleanup.
- Update `docs/roadmap.md` when a planned feature is completed, and keep its checkbox state accurate.
- Validate changes with the narrowest relevant tests or build checks before finishing.
- Address every compiler warning introduced by the latest changes before finishing.
- Treat the detailed guidance in [skills](skills/README.md) and [instructions](instructions/README.md) as repository reference material. Use the matching skill when a task falls within its scope.
- Remove all unused `using` statements from C# files.
- Add XML documentation comments to all public and internal members. Do not duplicate comments on interface implementations when documentation is inherited automatically, and do not document members used only by framework conventions.

## Skill routing

Use the detailed `SKILL.md` linked from [the skills index](skills/README.md) when the task matches one of these areas:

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
- **release-it**: timeouts, retries, circuit breakers, bulkheads, health checks, and deployment resilience.
- **software-design-philosophy**: deep modules, information hiding, complexity management, and abstraction design.
- **system-design**: scalable distributed systems, load balancing, caching, queues, database scaling, and capacity planning.
- **technical-documentation**: README files, guides, API references, structure, procedures, voice, and accessibility.
- **top-design**: immersive web experiences, typography, purposeful motion, parallax, and performance-aware animation.
- **ux-heuristics**: usability audits, Nielsen heuristics, cognitive walkthroughs, form usability, and accessibility.
- **web-typography**: font selection, pairing, responsive type scales, line height, and font loading.

Detailed guidance:

- [Skills index](skills/README.md)
- [Instructions index](instructions/README.md)
