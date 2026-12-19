# AI use

FullDex is built with the help of AI coding assistants. This page explains what they did and what they didn't do, so that you can decide whether to use the app or contribute to it. If you avoid software made with AI, this page is for you.

## Summary

- AI coding assistants wrote most of the source code, tests, and documentation, directed by the maintainer.
- The app itself uses no AI. It has no AI features, calls no AI service, and sends your saves nowhere.
- No image in FullDex was made by an image-generation model.

## Tools used

- **GitHub Copilot** built the first prototype, and later wrote code, tests, and documentation.
- **Claude Code**, with Anthropic's Claude models, did the same work.

Both were used the same way: the maintainer directed them and reviewed what they wrote.

The instructions that these assistants follow are public in the repository: [AGENTS.md](../AGENTS.md), [CLAUDE.md](../CLAUDE.md), and the skills in [.claude/skills](../.claude/skills/README.md).

## What the AI assistants did

- Wrote most of the C# code, the XAML views, and the tests.
- Wrote most of the documentation, including this page, and the commit messages.
- Drew the region maps of the Area tab and the Planner as code, by placing towns and routes to match screenshots of the in-game town maps.
- Drew the app icon with a small program that builds it from shapes. The icon isn't the output of an image-generation model.

## What the maintainer did

- Decided what FullDex does, which games it supports, and how it looks.
- Gave each task to the assistants, reviewed the result, tried it in the running app, and asked for corrections.
- Decided what was committed and released.

## What AI didn't do

- **The app doesn't use AI when it runs.** FullDex makes network requests only to [PokéAPI](https://pokeapi.co/), [PokéSprite](https://github.com/msikma/pokesprite), and its own [GitHub releases](https://github.com/RodrigoFNascimento/fulldex/releases) for updates, and it never uploads your saves or settings. See [the README](../README.md#features) for what it loads and stores.
- **No AI-generated artwork.** Sprites come from PokéSprite, and the icon and region maps are drawn by code, as described earlier.
- **No AI-generated game data.** Save parsing and per-game data come from [PKHeX.Core](https://github.com/kwsch/PKHeX), and Pokédex entries and encounter data come from PokéAPI. Data from other sources must have documented provenance, as the [legal and data policy](legal-and-data.md) requires.

## Checks that apply to every change

AI-written changes pass the same checks as any other change:

- The test suite, including the architecture tests, which continuous integration runs on Windows, Linux, and macOS.
- [Desktop quality checks](desktop-quality-checks.md) for the interface.
- The read-only rule: FullDex opens each save read-only and never writes to it.

## Find AI-assisted commits

Treat every commit as possibly AI-assisted. Commits that GitHub Copilot helped write, including the first prototype, carry no marker, so a commit without one isn't necessarily written by hand.

Commits that Claude Code helped write end with a `Co-Authored-By: Claude` trailer. To list them, run this command from the repository root:

```powershell
git log --grep="Co-Authored-By: Claude" --oneline
```
