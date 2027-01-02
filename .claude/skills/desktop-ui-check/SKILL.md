---
name: desktop-ui-check
description: Check a FullDex desktop UI change yourself before asking the user: run MainWindow headlessly with tools/FullDex.UiCheck, which reports controls, focus, and cut-off text and saves a PNG, compare the window before and after a refactor, or measure an HTML mockup in the browser pane. Use after changing XAML, styles, layout, or view models that affect what the window shows.
---

# Checking desktop UI changes

`tools/FullDex.UiCheck` shows the real `MainWindow` without a screen, uses it with real key presses and clicks, and describes the result as text. Use it first, then ask the user to check the change in the running app. Computer use can't control a FullDex build started with `dotnet run`: `request_access` doesn't find the app by "FullDex" or "FullDex.Desktop", even while its window is open.

## Check a change

1. Check the screen that changed at every size and in both themes with `--problems`, which prints only the final focus and the problems found. One run covers all six combinations:

   ```powershell
   dotnet run --project tools/FullDex.UiCheck -- --state Pokedex --problems --do "report; size:1000x700; report; size:760x520; report; theme:Dark; report; size:1000x700; report; size:1280x800"
   ```

   The end of a run prints a report too, so the last combination needs no `report` step. Run it again with `--lang es`, whose texts are longer, and with `--interface ExtraLarge --size 1140x780`, the 150% interface size with the least room. `--help` lists the states, options, and steps.

2. Compare the problems with the same run before the change, because a text shortened with an ellipsis can be intended. If you've already started editing, export the last commit to a folder in the scratchpad with `git archive HEAD`, then build and run the tool there. The problems are text cut off or shortened, controls cut off, and controls without an accessible name.
3. Leave out `--problems` for one state and size when you need the details: to look into a problem, check where controls are, or follow the focus. Each step then prints where the focus went and whether it shows the focus ring, and each report lists the visible controls with their names, areas, and states, about as many tokens as an image:

   ```powershell
   dotnet run --project tools/FullDex.UiCheck -- --state Pokedex --size 760x520 --do "key:Ctrl+F; type:saur; key:Enter; click:Stats"
   ```

4. Open an image only to judge how the screen looks, which the problems don't tell. Add `--online` when the sprites matter. For each button, ask what it applies to and whether its place shows that, and look for text that repeats from row to row, such as a folder path. A run without problems doesn't rule these out.

To run several checks at the same time, build once, then start `tools/FullDex.UiCheck/bin/Debug/net10.0/FullDex.UiCheck` directly, each with its own `--out` folder.

What to know about the tool:

- Both spoiler options are off, as on a first launch. Check a new count, filter, or list that way as well as with `--all`: the Planner's goals showed 0 for species they only hid, which no check with `--all` could show.
- `--save` with a file that isn't a save shows the message about a file that can't be opened. A text file renamed to `game.gba` or `notes.sav` is enough.
- `[focus-ring]` says that a control should show its focus ring, not that the ring is drawn. The Collection's rows had it while their ring was clipped away. After changing a row's shape or its ring, look at an image too.
- A run without problems says nothing about a part it didn't show. The Planner starts on Ready to evolve, for example, so add a `click` on the goal that changed, by its translated name with `--lang`.
- `click` presses the center of a control. When it says that a control in plain sight is covered or outside the window, the control probably has no background there, so a user's click does nothing either. Give it a transparent background, as the switches in the settings menu have.
- `click` then moves the pointer away, so hover colors aren't in the images. Use `hover:<name>` before a `shot` to see them.
- Timers don't run while a step waits for the window to settle, so anything delayed, such as an announcement to a screen reader, needs a `wait:<ms>` step.
- The window starts without focus. Press a key such as Tab before a test reads `FocusedControl`.
- `click` matches every control with the name, so it fails when a list item and the panel it opens share one, as the help topics do. Move through the list with the arrow keys, or add `#1`.
- It never reads or writes the user's FullDex data. The saves are made up, and preferences and history stay in memory. `--save <path>` opens a real save, which it only reads.
- Without `--online` every download fails at once, so two runs give identical images. The Info tab then says that its data couldn't be loaded.
- With `--online`, a Planner image can be taken before the encounter rates load, without a warning. When Catchable now shows "…" or "?" instead of a number, run the same command again with the same `--out` folder, which keeps the downloads.
- The window doesn't get smaller than its minimum size. The report's first line gives the size it has.
- File pickers and links that open in a browser do nothing.
- It never opens a window, so don't give its command to the user as a way to see or try a change. Show them the image, or give them the command that runs the app, as in [the development guide](../../../docs/development.md#checking-a-change-in-the-app).
- Exit code 1 means a step couldn't be done, such as a click on a name that several controls share. Problems in the report don't change the exit code.

`MainWindowTests` in `FullDex.Desktop.Tests.Integration` runs the same session in CI. When a change adds a keyboard path or a screen, add a test there. Its `Walk` helper finds the control to stop at by `x:Name`, not by style class, so give a new control a name first.

When the tool can't reach a state you need, add a state or a step to it rather than writing a separate program. In code that runs there, don't `await` on the main thread, and don't block on an async call with `.GetAwaiter().GetResult()` outside `Task.Run`: both wait forever for the UI thread. Don't start the real `App` either, because `CompositionRoot` reads and writes the user's own data folder.

## Recreate the README screenshots

The images in `docs/images/` show a gray tile in place of each sprite, as [the legal and data policy](../../../docs/legal-and-data.md) requires. The tool has no option for that, so change a copy of the repository in the scratchpad, made with `git archive HEAD`, and never the repository itself. That leaves out uncommitted changes, so commit the change the image shows first, or copy the files that `git ls-files -co --exclude-standard` lists:

1. In `PokespriteImageLoader`, return a 68 × 56 image instead of downloading the sprite. It's transparent, with a gray 26 × 26 tile at 21, 16, which fits the rows' clipped sprites. Take the tile's colors from a current image, so that the images match.
2. In `SyntheticSaveParser`, choose the seen, caught, and stored species less regularly, because the built-in pattern repeats every five species.
3. In `MemorySaveHistoryStore`, return the made-up save's own progress when there's no history. Otherwise every species is tagged "NEW".
4. Take the images at 1280x800 in the light theme:
   - `planner.png`: `--state Planner --online --all`, on Missing by place. Without `--all`, the spoiler options hide its species.
   - `pokedex.png`: `--state Pokedex --online --all`, on the Stats tab. Don't show the Info tab, because its description is game text.
   - `collection.png`: `--state Collection`.
5. Look at each image before copying it to `docs/images/`.

## Compare before and after a refactor

To show that a refactor changed nothing on screen, run the same steps on the old and the new code:

1. Choose steps that go through every screen, with a `shot` after each, and Tab presses to record the Tab order. Run them at the three sizes and in both themes. Leave out `--problems`, because the comparison needs the whole text.
2. Before editing, run them twice, with a different `--out` folder each time and the text saved to a file. Continue only when the images' hashes and the texts, apart from the image paths, are the same.
3. Run them on the new code and compare with the first run.

Don't skip the text: when a refactor broke Ctrl+F, the log showed it clearly, while only 1 of 31 screenshots changed.

## Check an HTML mockup

An HTML mockup in `design-references/mockups` opened from disk in the browser pane is a static copy with no network access, so its PokéSprite sprites don't load, and the pane is too small to judge layout from a screenshot. Check the layout by measuring elements with `javascript_tool`, for example comparing a header's column positions with a row's, and tell the user to open the file in their own browser to see the sprites.
