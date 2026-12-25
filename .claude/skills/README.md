# Skills

This folder contains reusable guidance for specialized software development tasks. Each skill is documented in its `SKILL.md` file.

| Skill | Purpose |
| --- | --- |
| [conventional-commit](conventional-commit/SKILL.md) | Create standardized commit messages that follow the Conventional Commits specification. |
| [desktop-ui-check](desktop-ui-check/SKILL.md) | Render the desktop window headlessly or measure an HTML mockup to check a UI change. |
| [region-maps](region-maps/SKILL.md) | Draw and check FullDex's schematic region maps from in-game town map screenshots, with the map tools and tests. |
| [technical-documentation](technical-documentation/SKILL.md) | Write and improve developer documentation with clear structure, precise language, and task-focused guidance. |
| [ux-heuristics](ux-heuristics/SKILL.md) | Evaluate and improve usability using heuristic analysis, cognitive walkthroughs, and accessibility considerations. |

If a third-party skill contradicts [AGENTS.md](../../AGENTS.md) or the documentation, those win. For example, `ux-heuristics` suggests tooltips, but [no information in FullDex may appear only on hover](../../docs/desktop-quality-checks.md#accessibility).

## Third-party skills

These skills come from other repositories, under the MIT license. The other skills in this folder were written for FullDex.

| Skill | Source | License |
| --- | --- | --- |
| `conventional-commit` | [github/awesome-copilot](https://github.com/github/awesome-copilot) | [MIT](licenses/github-awesome-copilot.txt) |
| `technical-documentation`, `ux-heuristics` | [wondelai/skills](https://github.com/wondelai/skills) | [MIT](licenses/wondelai-skills.txt) |

Before adding a third-party skill, check that it doesn't repeat or contradict the instructions and documentation of this repository. Then add its source here and its license text to `licenses`.
