---
name: desktop-ui-check
description: Check a FullDex desktop UI change yourself before asking the user: render MainWindow headlessly to a PNG and measure control bounds, compare the window before and after a refactor, or measure an HTML mockup in the browser pane. Use after changing XAML, styles, layout, or view models that affect what the window shows.
---

# Checking desktop UI changes

Computer use can't control a FullDex build started with `dotnet run`: `request_access` doesn't find the app by "FullDex" or "FullDex.Desktop", even while its window is open. Check layout and rendering headlessly first, then ask the user to check the change in the running app.

## Render the window headlessly

1. Create a console project in the scratchpad that references FullDex.Desktop, Avalonia.Headless, and Avalonia.Skia. Set `<AssemblyName>FullDex.RegionMapTools</AssemblyName>` in its `.csproj`: FullDex.Desktop already grants that assembly internal access, so the program can use internal types such as `MainWindowViewModel` and `CompositionRoot` directly instead of through reflection.
2. Give it copies of `preferences.json` and `save-history.json` from `%LOCALAPPDATA%/FullDex`, so the user's files don't change.
3. Call `AppBuilder.Configure<T>().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting()` with a small `Application` subclass whose `Initialize` adds `FluentTheme` and a `StyleInclude` of `avares://FullDex/Themes/PokedexTheme.axaml`, rather than `App`.
4. Build `MainWindow` with its public constructor from the Infrastructure types. Give the PokéAPI providers a cache folder in the scratchpad.
5. After `Show()` or a change, call `Dispatcher.UIThread.RunJobs()` and `AvaloniaHeadlessPlatform.ForceRenderTimerTick()` a few times. To wait for sprites or other downloads, repeat those calls in a loop with a short `Thread.Sleep` between them.
6. Save `CaptureRenderedFrame()` as a PNG and read it. Print controls' `Bounds` to check positions and sizes.

Don't start the real `App` in a headless check. It builds the window with `CompositionRoot`, which reads and writes the user's own FullDex data folder, and on Windows an environment variable can't redirect that folder. To check something `App` sets up, such as its unexpected error handler, repeat those lines in the program with scratch paths.

### Threading pitfalls

- Don't `await` in the console project, `await using` included: the code after an `await` runs on a thread-pool thread, where `RunJobs` doesn't run the UI thread's work, and the program hangs.
- Blocking on an async call on the main thread with `.GetAwaiter().GetResult()` deadlocks too, because its continuation waits for the UI thread. Run it inside `Task.Run`, as in `Task.Run(async () => await parser.ParseAsync(stream, default)).GetAwaiter().GetResult()`.

### Putting the window in the state you need

- A `preferences.json` without recent saves keeps the window on the welcome screen, and an `ISaveFileLocator` that returns nothing keeps the user's own saves off it.
- To show a save without a real save file, call `MainWindowViewModel.ShowProgress` with a `SaveFileReadResult` built in the program. A `PokedexProgress` with the `StoredPokemon` and `Forms` you need puts any mix of owned Pokémon and forms on screen. Then you can set `ShowsCollection` or `Collection.SelectedRow`.
- To check one data template, such as the `SpeciesProgressMarker` markers, take it from the `Resources` of the view that uses it, such as `PokedexView`, which also finds the shared ones in `SpeciesTemplates.axaml`, and show it in a small `Window` of its own, with a `record` in the program that implements the template's internal data type as its content. Put a copy in a `Viewbox` to enlarge it and check the pixels. No save state is needed.
- To debug focus or other window behavior, call the private handlers of `MainWindow`, such as `OpenInPokedex`, or of a screen's view through reflection, and list `AdornerLayer.GetAdornerLayer(control).Children` with their `Bounds` to see the focus rings Avalonia has drawn.

## Compare before and after a refactor

To show that a refactor changed nothing on screen, run the same scripted session on the old and the new code and compare the results:

1. Before editing, write a program that goes through every screen, at the normal, compact, and 760 × 520 sizes and in both themes, using real key presses and clicks (`window.KeyPress`, `window.MouseDown`) instead of calling view model methods.
2. After each step, save a screenshot and add a line to a log with the screen, the selection, the search text, the focused control, and whether it shows the focus ring. Walk the Tab order of each screen into the log too.
3. Run it twice on the old code. Continue only when the images' hashes and the logs of both runs are the same.
4. Run it on the new code and compare the hashes and the logs with the first run.

Don't skip the log: when a refactor broke Ctrl+F, the log showed it clearly, while only 1 of 31 screenshots changed.

Block network access while the program runs, so downloaded sprites and entries don't change the images: set `HTTP_PROXY` and `HTTPS_PROXY` to an address that refuses connections, such as `http://127.0.0.1:1`. Clear both before building, or the package restore fails.

## Check an HTML mockup

An HTML mockup in `design-references/mockups` opened from disk in the browser pane is a static copy with no network access, so its PokéSprite sprites don't load, and the pane is too small to judge layout from a screenshot. Check the layout by measuring elements with `javascript_tool`, for example comparing a header's column positions with a row's, and tell the user to open the file in their own browser to see the sprites.
