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

2. Compare the problems with the same run before the change, because a text shortened with an ellipsis can be intended. The problems are text cut off or shortened, controls cut off, and controls without an accessible name.
3. Leave out `--problems` for one state and size when you need the details: to look into a problem, check where controls are, or follow the focus. Each step then prints where the focus went and whether it shows the focus ring, and each report lists the visible controls with their names, areas, and states, about as many tokens as an image:

   ```powershell
   dotnet run --project tools/FullDex.UiCheck -- --state Pokedex --size 760x520 --do "key:Ctrl+F; type:saur; key:Enter; click:Stats"
   ```

4. Open an image only to judge how the screen looks, which the problems don't tell. Add `--online` when the sprites matter.

To run several checks at the same time, build once, then start `tools/FullDex.UiCheck/bin/Debug/net10.0/FullDex.UiCheck` directly, each with its own `--out` folder.

What to know about the tool:

- Both spoiler options are off, as on a first launch. Check a new count, filter, or list that way as well as with `--all`: the Planner's goals showed 0 for species they only hid, which no check with `--all` could show.
- `--save` with a file that isn't a save shows the message about a file that can't be opened. A text file renamed to `game.gba` or `notes.sav` is enough.
- The window starts without focus. Press a key such as Tab before a test reads `FocusedControl`.
- `click` matches every control with the name, so it fails when a list item and the panel it opens share one, as the help topics do. Move through the list with the arrow keys, or add `#1`.
- It never reads or writes the user's FullDex data. The saves are made up, and preferences and history stay in memory. `--save <path>` opens a real save, which it only reads.
- Without `--online` every download fails at once, so two runs give identical images. The Info tab then says that its data couldn't be loaded.
- The window doesn't get smaller than its minimum size. The report's first line gives the size it has.
- File pickers and links that open in a browser do nothing.
- It never opens a window, so don't give its command to the user as a way to see or try a change. Show them the image, or give them the command that runs the app, as in [the development guide](../../../docs/development.md#checking-a-change-in-the-app).
- Exit code 1 means a step couldn't be done, such as a click on a name that several controls share. Problems in the report don't change the exit code.

`MainWindowTests` in `FullDex.Desktop.Tests.Integration` runs the same session in CI. When a change adds a keyboard path or a screen, add a test there.

When the tool can't reach a state you need, add a state or a step to it rather than writing a separate program. In code that runs there, don't `await` on the main thread, and don't block on an async call with `.GetAwaiter().GetResult()` outside `Task.Run`: both wait forever for the UI thread. Don't start the real `App` either, because `CompositionRoot` reads and writes the user's own data folder.

## Compare before and after a refactor

To show that a refactor changed nothing on screen, run the same steps on the old and the new code:

1. Choose steps that go through every screen, with a `shot` after each, and Tab presses to record the Tab order. Run them at the three sizes and in both themes. Leave out `--problems`, because the comparison needs the whole text.
2. Before editing, run them twice, with a different `--out` folder each time and the text saved to a file. Continue only when the images' hashes and the texts, apart from the image paths, are the same.
3. Run them on the new code and compare with the first run.

Don't skip the text: when a refactor broke Ctrl+F, the log showed it clearly, while only 1 of 31 screenshots changed.

## Check an HTML mockup

An HTML mockup in `design-references/mockups` opened from disk in the browser pane is a static copy with no network access, so its PokéSprite sprites don't load, and the pane is too small to judge layout from a screenshot. Check the layout by measuring elements with `javascript_tool`, for example comparing a header's column positions with a row's, and tell the user to open the file in their own browser to see the sprites.
