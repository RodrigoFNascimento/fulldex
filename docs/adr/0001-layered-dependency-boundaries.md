# ADR 0001: Keep save parsing behind inward-facing application ports

- Status: Accepted
- Date: 2026-10-31

## Context

FullDex combines domain rules, save-file parsing, external reference data, and an Avalonia desktop UI. Save formats and UI frameworks are volatile details, while Pokédex progress is application policy that should remain testable without either dependency.

The repository also uses PKHeX.Core to interpret supported user-supplied save files. Directly exposing PKHeX.Core types in domain or application code would make the core depend on an external parser and would make future parser replacement expensive.

## Decision

Use four dependency layers:

1. `FullDex.Domain` contains framework-independent models and rules.
2. `FullDex.Application` owns use cases and ports, including save parsing interfaces.
3. `FullDex.Infrastructure` implements ports and contains PKHeX.Core, file access, and external data adapters.
4. `FullDex.Desktop` composes the application and contains Avalonia views and MVVM presentation code.

Dependencies point inward. The domain cannot reference other FullDex layers, Avalonia, or PKHeX.Core. The application cannot reference infrastructure, desktop, Avalonia, or PKHeX.Core. Infrastructure cannot reference the desktop layer.

Use xUnit v3 for tests, NSubstitute when a test needs a mock, and executable architecture tests to detect dependency-rule violations during CI.

## Consequences

### Positive

- Domain and application tests do not require Avalonia or save-format libraries.
- PKHeX.Core can be replaced or upgraded within infrastructure.
- UI code cannot become the location for save parsing or business rules.
- Assembly-reference checks make accidental boundary violations visible early.

### Negative

- New functionality may require a port, adapter, and mapping type instead of a direct call.
- Composition and dependency registration remain explicit work in the desktop project.
- Architecture tests must be updated when a deliberate boundary changes.

## Alternatives considered

### Reference PKHeX.Core from the application

Rejected because it leaks a format-specific implementation into the use-case layer and couples application policy to an external library.

### Put parsing in view models

Rejected because it makes UI behavior responsible for file-format rules and prevents isolated parser tests.

### Rely only on code review for dependency direction

Rejected because assembly-reference tests provide a repeatable, automated check that complements review.
