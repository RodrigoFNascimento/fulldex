# Instructions

This folder contains area-specific instructions for AI coding agents. Repository-wide instructions live in [AGENTS.md](../../AGENTS.md).

Add each instruction set as a separate `<topic>.instructions.md` file in this folder, with an `applyTo` glob in the frontmatter that names the files it covers:

```markdown
---
applyTo: "src/FullDex.Desktop/**/*.axaml"
---

# Avalonia views

- ...
```

GitHub Copilot applies matching files automatically. Claude Code and other agents are told by `AGENTS.md` to read any file here whose `applyTo` glob matches the files they edit. Keep each file focused on one area, workflow, or technology, and list it below.

## Instruction files

None yet.
