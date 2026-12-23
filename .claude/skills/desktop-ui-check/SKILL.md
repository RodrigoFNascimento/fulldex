---
name: desktop-ui-check
description: Check a FullDex desktop UI change yourself before asking the user: run MainWindow headlessly with tools/FullDex.UiCheck, which reports controls, focus, and cut-off text and saves a PNG, compare the window before and after a refactor, or measure an HTML mockup in the browser pane. Use after changing XAML, styles, layout, or view models that affect what the window shows.
---

# Checking desktop UI changes

`tools/FullDex.UiCheck` shows the real `MainWindow` without a screen, uses it with real key presses and clicks, and describes the result as text. Use it first, then ask the user to check the change in the running app. Computer use can't control a FullDex build started with `dotnet run`: `request_access` doesn't find the app by "FullDex" or "FullDex.Desktop", even while its window is open.

## Check a change

1. Run the tool on the screen that changed:

   ```powershell
   dotnet run --project tools/FullDex.UiCheck -- --state Pokedex --size 760x520 --do "key:Ctrl+F; type:saur; key:Enter; click:Stats"
   ```

   `--help` lists the states, options, and steps. A run takes a few seconds.

2. Read the text first. Each step prints where the focus went and whether it shows the focus ring. The end of the run lists the visible controls with their names, areas, and states, then the problems found: text cut off or shortened, controls cut off, and controls without an accessible name. A shortened text can be intended, so compare with the same run before the change.
3. Open the image only to judge how the screen looks. Add `--online` when the sprites matter.
4. Repeat for what the change can affect: the sizes 1280x800, 1000x700, and 760x520, both themes, and `--lang es`, whose texts are longer. Build once, then start `tools/FullDex.UiCheck/bin/Debug/net10.0/FullDex.UiCheck` directly to run several checks at the same time, each with its own `--out` folder.

What to know about the tool:

- It never reads or writes the user's FullDex data. The saves are made up, and preferences and history stay in memory. `--save <path>` opens a real save, which it only reads.
- Without `--online` every download fails at once, so two runs give identical images. The Info tab then says that its data couldn't be loaded.
- The window doesn't get smaller than its minimum size. The report's first line gives the size it has.
- File pickers and links that open in a browser do nothing.
- Exit code 1 means a step couldn't be done, such as a click on a name that several controls share. Problems in the report don't change the exit code.

When the tool can't reach a state you need, add a state or a step to it rather than writing a separate program. In code that runs there, don't `await` on the main thread, and don't block on an async call with `.GetAwaiter().GetResult()` outside `Task.Run`: both wait forever for the UI thread. Don't start the real `App` either, because `CompositionRoot` reads and writes the user's own data folder.

## Compare before and after a refactor

To show that a refactor changed nothing on screen, run the same steps on the old and the new code:

1. Choose steps that go through every screen, with a `shot` after each, and Tab presses to record the Tab order. Run them at the three sizes and in both themes.
2. Before editing, run them twice, with a different `--out` folder each time and the text saved to a file. Continue only when the images' hashes and the texts, apart from the image paths, are the same.
3. Run them on the new code and compare with the first run.

Don't skip the text: when a refactor broke Ctrl+F, the log showed it clearly, while only 1 of 31 screenshots changed.

## Check an HTML mockup

An HTML mockup in `design-references/mockups` opened from disk in the browser pane is a static copy with no network access, so its PokéSprite sprites don't load, and the pane is too small to judge layout from a screenshot. Check the layout by measuring elements with `javascript_tool`, for example comparing a header's column positions with a row's, and tell the user to open the file in their own browser to see the sprites.
