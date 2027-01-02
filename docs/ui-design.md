# UI design

This page records the design direction for the FullDex desktop interface, so that work can continue across sessions without re-deciding it. Track planned work in the [roadmap](roadmap.md#pokédex-style-interface).

## Direction

The interface takes its overall look from the Pokédex in Pokémon Black 2 and White 2 and adapts it to a modern, resizable desktop app. It doesn't copy the game's screens.

An approved [redesign](#redesign) replaces this look with a pixel-art device: a red shell around calm screens, light and dark themes, navigation between a Pokédex and a Planner screen, and a grid view. The [roadmap](roadmap.md#interface-redesign) builds it in steps. Until a step is done, the rest of this page describes the app as it is, and each step updates the sections it changes.

Keep from the game:

- A red shell around the screens: the window background, the top bar, and the gaps between the panels, which are flat Screen-colored panels with rounded corners. The "FullDex" title sits on a black tab that runs the full height of the top bar and ends in a slant.
- Angled list rows with the sprite at 1×, a pixel seen/caught marker, the zero-padded number, the name, and the type badges of species whose data is shown. Species not seen are dimmed: their number and name use Text 3, and their sprite is faded.
- A black selected row, with its sprite, marker, and number on an accent block that ends in the same slant.
- A large sprite of the selected species at up to 3×, overlapping the top edge of a raised info card.
- The info card: the number, for example "No. 025", the marker, the name, the category, the type badges, and a row of height, weight, and state. The Pokédex description is in a box on the Info tab.

The colors come from the [redesign's tokens](#colors-and-themes), so every part of the window works in the light and dark themes.

Adapt for the desktop:

- Use a side-by-side layout instead of two stacked DS screens, with no fixed aspect ratio.
- Put the progress readout, the save button, and the settings button in the top bar, as described in [Top bar](#top-bar). Put the Pokédex view, the search box, the state buttons, the filters, the sort order, and the more actions menu in a toolbar above the list, as described in [List tools](#list-tools), and the status messages in a status line below it. The title tab stays at the left, and the top bar's other groups keep to the right and wrap onto a second row when the window is too narrow for one, instead of being clipped, as at the 760-pixel minimum.
- Use the platform's default sans-serif font everywhere. Don't use a pixel font.
- Support mouse hover and keyboard navigation in the list.
- Show the number, name, sprite, and seen/caught state for every species, and the Pokédex entry for caught species. Don't show footprints or cries. Forms aren't shown yet; [Forms](#forms) records how they will be. Area maps are FullDex's own schematic drawings, not the games' artwork.

## Decisions

| Decision | Reason |
| --- | --- |
| Unseen species show as `?????` with no sprite by default. | Matches the game. The "Show unseen Pokémon" option reveals names and faded sprites. |
| Sprites come from PokéSprite, scaled with nearest-neighbor filtering. | They are the only sprites with documented redistribution terms. See [legal and data policy](legal-and-data.md). |
| Search and filters come after the list screen. | Keeps the first pass focused on the visual structure. |
| Search matches a typed number exactly (`25` or `#25`) and a typed name as a substring, ignoring case and accents. | An exact number finds one species. Prefix matching would show a long list when you type `2`. |
| Searching by name never matches a hidden `?????` name. | A search must not reveal an unseen species. Turn on "Show unseen Pokémon" to search those names. |
| The state filters are All, Caught, Seen, and Not seen, one per row marker. | Each filter matches one marker, so Seen means seen but not caught. |
| Ctrl+F (Cmd+F on macOS) focuses the search box, and Escape clears it. | Standard desktop shortcuts. |
| Regional numbering comes from PokéAPI at runtime and isn't committed. | Avoids redistributing a dataset. See [Regional Pokédex](#regional-pokédex). |
| Only caught species show their Pokédex entry, unless "Show all species data" is on. Other species show `????? Pokémon` and `?` placeholders for height and weight, with no types or description. | Matches the game, where an entry is registered when you catch the species. |
| Pokédex entries come from PokéAPI at runtime and aren't committed. | Descriptions are game text. See [Species info](#species-info). |
| Height and weight use feet, inches, and pounds where the region doesn't use the metric system, and meters and kilograms elsewhere. | Matches the English games in the United States and reads naturally in other regions. |
| Each type badge has its own color, darkened so white text stays readable, and shows the type name in capitals on a slanted badge. | Type colors are a quick visual cue. They're drawn in XAML, not copied from the game. |
| In Sun, Moon, Ultra Sun, and Ultra Moon, the 18 species with an Alolan form, such as Rattata and Vulpix, show that form's data and sprite: stats, types, abilities, moves, evolutions, locations, and the Pokédex entry. The list still has one entry per species. | Alola's wild Pokémon and evolutions give the Alolan form, so the regular form appears only through trades. |
| Sun, Moon, Ultra Sun, and Ultra Moon wild encounters show as one "Wild encounter" row per area, and the rate line breaks it down into walking, surfing, fishing, and bubbling spots. | The PKHeX.Core tables for these games don't tell those methods apart, and PokéAPI, which does, is only available at runtime. The list still works offline. |
| Animations come last. | The structure and palette matter more than motion. |
| No information appears only on hover or in a tooltip. Hover changes only a background, and everything it highlights is also shown by selection or keyboard focus. | Keyboard, controller, and touch users can't hover. The desktop tests reject tooltips in the window and the screens' views. |
| A button sits next to what it affects, and a row with a button of its own is highlighted as a whole. | Below a list of other games, **Add to my games** didn't say which game it added. A highlight that ended at the row's button looked unfinished. |
| The type filter matches only species whose types the detail panel shows, and sorting by type puts the others last. | Types are part of the Pokédex entry, so a filter must not reveal them for a species the player hasn't caught. Turn on "Show all species data" to filter every named species. |
| A completion goal limits the list to the species it needs, and combines with the search and the other filters. Names follow the list, so a needed species the player hasn't seen stays `?????`. | A goal answers what to catch next without a separate screen, and never reveals more than the list. |
| Catch planner suggestions show a species only as much as its detail panel does: the name as the list shows it, and where or how to get it only when the Area tab would show it. Species the options hide are counted, not placed. | A planner that names or places a species the player hasn't seen would spoil more than the list. See [Catch planner](#catch-planner). |
| Forms appear inside their species: the list keeps one row per species, with a count of the forms seen and a Forms tab. A form is seen or not seen, never caught, and only the forms the save's game records and that last outside battle are shown. Unseen forms show as `?????` until "Show unseen Pokémon" is on. See [Forms](#forms). | One row per species keeps every count, filter, and goal working as it does, and matches the Alolan forms. The saves record forms as seen only, so showing a form as caught would claim more than the save knows. Some forms are surprises, such as Rotom's appliance forms, so their names follow the same spoiler option as unseen species. |
| Display options are remembered between launches, and a missing or unreadable preferences file falls back to the defaults without an error. | A preference is a convenience, so failing to read or save it shouldn't interrupt the user. See [Preferences](#preferences). |

## Keyboard navigation

Every part of the window works without a mouse. `MainWindow` handles the shared keys and passes the rest to each screen's `HandleKey`. The keys don't go through an input-action layer, as [ADR 0002](adr/0002-desktop-only-until-a-port-is-planned.md) decides. On a Steam Deck, Steam Input can map the controls to these keys.

- F1 shows the [help](#help) from any screen, with focus on its topics, and F1 or Escape closes it and returns focus to where it was. Up and Down choose a topic, and Tab moves on to its text, which a screen reader reads whole and the arrow and page keys scroll. On the welcome screen, Tab moves from **Where is my save file?** to its text in the same way.
- Tab moves through the top bar (the navigation, the save button, the help button, and the settings button), the list toolbar (the Pokédex view, the search box, the state buttons, the Filter button and the filter chips, the sort order, the list and grid view switch, and the more actions button), the species list or grid, the detail card, the detail tabs, and the content of the open tab, in that order. The card takes focus only so that a screen reader reads it. Shift+Tab moves back.
- Ctrl+1 (Cmd+1 on macOS) shows the Pokédex screen and Ctrl+2 (Cmd+2) the [Planner](#planner), and Ctrl+3 (Cmd+3) the [Collection](#collection-screen), and focus moves to the selected species or goal. Ctrl+2 does nothing for a save without goals to plan, whose navigation has no Planner button.
- On the Collection screen, Tab moves through the search box, the All, Owned, and Not owned buttons, the list, the panel, and its **Open in Pokédex** button. Ctrl+F focuses its search box, Escape clears it, Enter in it moves to the selected row, and Enter on a row opens the species in the Pokédex screen. The navigation buttons don't show the shortcuts, because nothing is shown only in a tooltip.
- On the Planner screen, Tab moves through the top bar, each group of goals, the button of the hidden-species note, the note about the time of day, the list of places, and the species list. A screen reader announces both notes when they change, except while the encounter rates load, and the button's name includes its note. Up and Down move through a group's goals, the places, and the species, and Enter opens the focused species in the Pokédex screen, with focus on it.
- In the species list, Up and Down move through the species, and Left and Right switch the detail tab, so one hand can browse and compare.
- In the grid, Up and Down move by a row, and Left and Right move to the previous or next tile, continuing on the row before or after, so they don't switch the detail tab. Down from a tile above the gap at the end of a short last row moves to the last tile. Home, End, Page Up, and Page Down work in both views. Page Up and Page Down move the selection by a page, also in the Collection and in the Planner's lists of places and species: `PageWithSelection` in `ListBoxFocus` handles them before the list's scroll viewer does, which would scroll and leave the selection behind.
- Ctrl+Z (Cmd+Z on macOS) puts back the game just removed from my games, while the status line offers **Undo**, or restores the search and filters that opening a species cleared. In a text box, it undoes the typing instead.
- Tab reaches the view switch's two buttons, and Space or Enter chooses the focused view. Switching keeps the selected species and scrolls it into view.
- In the detail tab bar, Left and Right switch tabs. Ctrl+Tab and Ctrl+Shift+Tab switch tabs from anywhere, wrapping around at either end.
- When the content of a tab has focus, Up, Down, Page Up, Page Down, Home, and End scroll it, and a screen reader reads the name of the tab and everything in it. `ReadablePane` collects that text, and the Collection panel and the help use it too. Text for screen readers writes out units and short forms, such as "0.6 meters" and "Special Attack", and puts each sentence on its own line, because Windows voices read on without a pause after a word they take for an abbreviation, such as "Ice." See `SpokenText`. Tab moves on to the evolution stages, which Enter or Space selects.
- Enter moves forward: from the search box to the species list or grid, and from there to the detail tabs. Escape moves back: in the search box it clears the text, and anywhere else, or in an empty search box, it returns to the species list or grid.
- Ctrl+F (Cmd+F on macOS) focuses the search box, and the box shows the shortcut, except at widths up to 1,000 pixels, where the narrower box leaves it out to keep room for its placeholder. Ctrl+O (Cmd+O) opens the file picker, as Open another save does.
- Enter or Space on the save button opens its menu, and focus moves to the chosen game, or to the first item when the save records its game, which is never a **Remove** button. Tab moves through the menu, and Escape closes it and returns focus to the button.
- Enter or Space on the settings button opens its menu, and focus moves to the chosen theme. Left and Right choose the theme, Tab moves to the interface size, which Left and Right choose too, then to the two spoiler switches, the update switch, the update action, and then **Source code on GitHub**, Space turns a switch on or off, Enter or Space activates the update action or the source code item, and Escape closes the menu.
- Choosing a filter in the Filter menu adds its chip and opens the chip's drop-down. A chip's remove button returns focus to the Filter button, or to the search box when every filter is added.
- The control with keyboard focus has a 2-pixel ring in the Focus token, 2 pixels outside the control, defined once in `PokedexTheme.axaml`. Every ring sets `AdornerLayer.IsClipEnabled` to `False`, because the adorner layer otherwise clips it to the control's bounds and nothing of it shows. On a species row, the ring follows the row's slanted end, and on a tile it follows the cut corner. It appears only when focus moves with the keyboard. A menu moves the focus by itself when it opens and closes, without the ring, and focusing the same control again does nothing, so `MainWindow` takes the focus away first. The search box shows focus with its own thicker border instead.

## Preferences

The theme, the [interface size](#interface-size), the "Show unseen Pokémon" and "Show all species data" options, and the choice between the list and the grid are saved as soon as they change and restored on the next launch. On first launch the theme is System, which follows the operating system's light or dark setting, the interface size is 100%, both options are off, and the species show as a list. A theme that isn't System, Light, or Dark, as in a file edited by hand, loads System. `MainWindow` applies the theme by setting the application's `RequestedThemeVariant`, so the window switches while it runs.

`JsonUserPreferencesStore` in `src/FullDex.Infrastructure` stores the options in `preferences.json` under the `FullDex` folder of the local application data folder, next to the PokéAPI cache. Delete the file to reset the options. The desktop depends only on the `IUserPreferencesStore` port. The recent saves are stored in the same file. Add future options to `UserPreferences` and the same file. An option missing from an older file loads its default. `MainWindowViewModel.SavePreferences` builds a new `UserPreferences` from the view model's own fields each time a setting changes, so the view model must load and pass on every option, even one it doesn't show, or the next save erases it, as it keeps `CollectionSaves`.

### Recent saves

FullDex remembers the local paths of the last five saves it read, the latest first, and reopens the latest one on launch, unless [All my games](#adding-a-save) was shown last. The save button's menu lists the recent saves other than the open one, each with its game and trainer, for example "FireRed · Leaf", and below them its file name. The folder follows the file name only when another listed save has the same game, trainer, and file name, as copies of a save can, or when the file is missing or can't be read, to help find it. A full path on every item made the menu long, and most saves share a folder. FullDex reads the listed saves once after a save opens to name them. Until then, and for a file it can't read, the item shows the file name. A save is remembered only when it's read successfully and the platform gives its local path, so a file picked from a location without a local path isn't listed. While no save is open, the save button is hidden, and the [welcome screen](#welcome-screen) shows the recent saves that still exist as cards.

- When the save opened on launch is missing, the status line says so, and the save stays in the list, because it may be on a drive that isn't connected.
- When a missing save is chosen from the list, it's removed, and the status line says why.
- Paths are compared after `Path.GetFullPath`, case-insensitively on Windows and macOS, so a picked file and a remembered path that spell it differently, such as with `/` and `\` on Windows, are listed once.

## Top bar

The top bar shows, from left to right, the title tab, the navigation, the progress readout, the save button, the help button, and the settings button.

- The navigation has a slanted button for each screen, **Pokédex** and **Planner**, which darkens the shell. The button of the screen that's shown is on ink, with the raised shadow. The navigation appears once a save with a goal to plan is open, so a save of an unknown game shows only the Pokédex screen.

- The progress readout shows the caught count after the pixel caught marker, the seen count after a seen marker, each with its gain since the last session (see [Changes since the last session](#changes-since-the-last-session)), a segmented bar of 20 segments with the caught species in gold and the seen species after them, and the completion of the current Pokédex view, for example "41% of 386". A screen reader reads it as one sentence, for example "158 caught, 201 seen, 41% of 386".
- The save button shows the trainer's name, and below it the game and the trainer ID, for example "FireRed or LeafGreen · ID 31415". A save that doesn't record its game shows both games of its family until one is chosen (see [Choosing the game](#choosing-the-game)), and a save without a known game shows its platform instead, for example "Nintendo DS". Generation VII games show the six-digit ID those games show; earlier games show the five-digit visible ID. A save with no trainer name says "Save file".
- The save button's menu shows the trainer, the game and ID, and the save's path, then the game choice when the save has one, [My games](#adding-a-save), the [recent saves](#recent-saves), and **Open another save…** with its shortcut.
- The help button is a pixel "?" that shows and closes the [help](#help).
- The settings button is a pixel icon. Its menu holds the theme, the [interface size](#interface-size), and the two spoiler options (see [Preferences](#preferences)), then the [update options](#updates) and an **About FullDex** section with **Source code on GitHub**, which shows the repository's address below it and opens it in the browser. Below it, **Report a problem** opens the [bug report form](#unexpected-errors-and-bug-reports). When the browser can't be opened, the status line gives the address instead.

At widths up to 1,000 pixels, the readout leaves out the "caught" and "seen" labels and the segmented bar, the save button leaves out its second line, and the gaps between the groups narrow. When the groups still don't fit beside the navigation, as at the 760-pixel minimum, they wrap onto a second row.

`MainWindowViewModel` provides the readout's counts and the save button's lines, and `SegmentedBar` draws the bar with its second value.

## Help

The help answers the questions of players who don't know what a save file is or what the app's words mean. It's part of the app rather than a link, so it works without a connection, in the app's language, and without leaving for a site written for developers.

- The help button, or F1, shows the help in place of the current screen, and the welcome screen has it too. A list of topics is on the left, and the chosen topic on the right. **Close help**, Escape, choosing a screen, or opening a save closes it.
- The topics are finding a save file, files that won't open, the symbols (the Pokédex markers, the "NEW" tag, and the Collection's gold star), what the Collection shows, the Planner's goals, and the spoiler options. The welcome screen's **Where is my save file?** card and the message about a [file that can't be opened](#files-that-cant-be-opened) use the same texts.
- Write for a player, in short entries: a title that names what the player sees, then one to three sentences. Name goals, buttons, and options with the interface's own texts, as `HelpTopic` does, so a renamed one is never wrong in the help. When a feature changes what a goal or option does, change its entry too.
- **Full guide on GitHub** opens the README's features for anyone who wants more. It's in English only.

`HelpTopic` in `src/FullDex.Desktop/Help` has the topics, `HelpViewModel` the chosen one, and `HelpView` the screen. The help hides the screen behind it, so Tab can't reach that screen.

## Updates

The settings menu's **Updates** section has a **Check for updates on startup** switch, on by default, and one action with the running version or the last result below it. The action is **Check for updates** until a check finds a newer version. Then it's **Update and restart**, or **Open the download page** in a copy that can't replace itself, such as the macOS package. The menu stays open during a check or a download, because it shows how they go.

**What's new** below it opens the GitHub release page of the version on offer, or of the running version when there's none. The release notes are in English only. It's left out when **Open the download page** already opens that page, and in development builds, which have no release. FullDex never shows the notes on its own, not even after an update, so that nothing stands between the player and their Pokédex.

A newer version also shows a note below the top bar on every screen, with the same action, **What's new**, and **Skip this version**. Skipping hides the note until an even newer version is released, and the settings menu still offers the skipped one. Nothing downloads until the player chooses **Update and restart**, which shows the percentage, then closes FullDex and opens the new version.

A startup check that fails says nothing, because the player didn't ask for it. Development builds, which have version `0.0.0-dev`, skip the startup check.

## Unexpected errors and bug reports

- FullDex never writes to a save, so it keeps running after an unexpected error on the UI thread: it logs the error and shows an error banner with **Report a problem**, **Open error log**, and **Dismiss**. Five errors within ten seconds close it, because an error raised on every redraw would leave the window unusable.
- An error that closes FullDex is logged too, and the next launch says so in the same banner.
- A task that nothing awaits goes through `BackgroundTask.Observe`, so that its error reaches the banner instead of being lost.
- The log is `error-log.txt` in the application data folder. It starts over at 256 KB, writes the home folder as `~`, and never leaves the computer on its own.
- **Report a problem** is also in the settings menu and on the banner for a save that can't be opened. It opens the form in `.github/ISSUE_TEMPLATE/bug_report.yml` with only the version and operating system filled in, and the player decides what else to share.

## Status line

A status line at the bottom of the list on the Pokédex, Planner, and Collection screens replaces the bottom bar. It shows the latest status message, such as a reload or an export, after a small gold square, and "Watching the save for changes" on the right while FullDex watches the open save's file. Until a save is open, the welcome screen shows the status message below the drop hint instead, because the list screen isn't shown.

A screen reader announces each new status message, here and on the welcome screen, without moving the focus. It doesn't announce "Watching the save for changes", which isn't news. On Windows, `ScreenReader` asks Windows to announce the message, because Avalonia reports a changed live region only after a screen reader has visited its text, so Narrator stayed silent. The announcement waits until the focus has moved, as when a species opens, because a screen reader stops reading when the focus moves. On macOS and Linux, the message is a live region.

The error banners, the update notes, the interface size note, and the Planner's notes are announced the same way, when they appear and when their text changes. Set `local:TextAnnouncer.Announces` on such a text, or use the `liveNote` class, instead of `AutomationProperties.LiveSetting`, which Narrator misses. An error is `Assertive`, so it's read first. A text isn't announced while it's hidden, when the menu that holds it opens, or while it counts a download.

After a game is removed from [my games](#adding-a-save), an **Undo** button takes the place of the note on the right until the next message. The same button restores the search and filters when opening a species from the Planner, the Collection, or the Evolution tab cleared them, with the species selected before, until the next message or until the player searches or filters again. `StatusLineView` in `src/FullDex.Desktop` is the status line of every screen.

The help has no status line, so a player there doesn't see a status message. Adding or removing a game closes the help. Use the status line only for news that can be missed. Show a problem that needs an action in a banner below the top bar, as for [a file that can't be opened](#files-that-cant-be-opened).

## Reloading a changed save

While a save with a local path is open, FullDex watches its file. When an emulator writes the save, the list updates on its own, keeping the Pokédex view, search, state filter, selected species, and detail tab, and the status line says the save was reloaded and how many species were newly caught.

- Species caught since the save was opened show a gold "NEW" tag with a pixel star after their name, and a screen reader announces them as newly caught. The badges stay through later reloads and clear when a save is opened.
- Emulators may write the save in chunks, or write a temporary file and rename it over the save, so FullDex waits until the file has been quiet for half a second before reading it. A read that fails, because the file is locked or reads as malformed while it's being written, is retried quietly up to four times, a second apart. Only when every try fails does the status line say so, and the list keeps the last version that could be read. No error banner appears.
- A save of another game or platform, for example when the file was replaced, loads as a new save, without badges.

`SaveFileWatcher` and `SaveFileReloader` in `src/FullDex.Desktop` do the watching and retrying, `SaveSession` opens the saves and reads them again when they change, and `MainWindowViewModel.ReloadProgress` updates the list. `MainWindow` only lets the player choose a file, so the session can be tested without a window.

## Changes since the last session

When a save opens that FullDex read in an earlier session, the caught and seen counts in the top bar add a small gold badge with the gain, for example "+6", and the status line says what changed, for example "Since you last opened this save: 6 more caught, 10 more seen." Nothing is shown when nothing was gained, or when FullDex reads the save for the first time.

- The parser reports the save's identity: its platform, game family, trainer name, and full trainer ID. The file path isn't part of it, because players move and rename saves, so a copy of the same save is recognized too. A blank save with no trainer name or ID has no identity and shows no changes.
- The comparison uses the progress recorded the last time an earlier session read the save. While the app runs, reloads keep comparing with that earlier session, so the badges grow as the player catches more, and every read records the latest progress for the next session.
- The badges count species of the current Pokédex view, like the counts they follow. Only gains are counted.

`JsonSaveHistoryStore` in `src/FullDex.Infrastructure` keeps the seen and caught species of each save in `save-history.json`, next to `preferences.json`. The file holds trainer names and IDs, and it stays on the computer. Delete it to forget the history. The desktop depends only on the `ISaveHistoryStore` port.

## List tools

Above the species list, a toolbar holds, in this order: the Pokédex view drop-down (see [Regional Pokédex](#regional-pokédex)), the search box, the All, Caught, Seen, and Not seen buttons, a **+ Filter** button, the filter chips, the Sort drop-down, the list and grid view switch (see [Grid view](#grid-view)), and a **⋯** button for more actions. It wraps onto more rows when the list column is narrow. At widths up to 1,000 pixels, the state buttons become a drop-down with the same four choices, and the search box narrows and leaves out its shortcut hint, so at the 760-pixel minimum the toolbar takes two rows until filter chips are added.

The Caught, Seen, and Not seen choices show the marker their species have in the list, both as buttons and in the drop-down. They are the list's legend, so the markers are explained where the player sees them, without a separate box. The [help](#help) explains them in full.

The search box's placeholder is "Name or number", short enough to fit beside the shortcut hint, and a screen reader announces the box as "Search by name or number".

+ Filter opens a menu of the filters the save has and that aren't added yet. Choosing one adds a chip with the filter's drop-down, which opens at once, followed by a button that removes the chip and stops filtering by it. The button hides when every filter the save has is added. A new save removes the chips; a reload and choosing the save's game keep them. The filters are:

- **Type**: All types, then each type of the save's generation, so Generation I saves have no Steel, Dark, or Fairy option. A species matches only when the detail panel shows its types: when it's caught, or when its name is shown while "Show all species data" is on.
- **Generation**: All generations, then each generation up to the save's, by the generation that introduced the species. Saves of one generation, such as Red, Blue, and Yellow, have no generation filter.
- **Move** and **Ability**: All moves or All abilities, then each move a species learns or each ability a species can have in the save's game, by name. They appear once the species index is built in the background, and Red, Blue, Yellow, Gold, Silver, and Crystal saves have no ability filter, because those games have no abilities. A move matches by every learn method the Moves tab shows, and an ability matches as a regular or hidden ability. Typing while the drop-down has focus jumps to the first name that starts with the typed letters, because a game has hundreds of moves. As with the type filter, a species matches only when the detail panel shows its data.
- **Sort**, a drop-down after the chips rather than a chip, because it changes the order, not which species are listed, and is never removed: By number keeps the order of the current Pokédex view. By type groups species by primary type, then secondary type, in type order, with the species whose types aren't shown last. By generation groups them by generation, keeping the view's order inside each one.

The filters combine with the search and the state filter. Selecting an evolution stage that the filters hide clears them, as it clears the search. The [status line](#status-line) says so and offers **Undo**. A new save resets them, and a reload keeps them. Choosing the save's game rebuilds the species index and keeps the chosen move and ability.

The move list comes from the learnsets in PKHeX.Core, so its names match the Moves tab. The ability names come from the PKHeX.Core text in the app's language, not from PokéAPI as in the Info tab, so that the list appears at once without a request for each of a game's 160 to 230 abilities. The PKHeX.Core text uses the games' short names, so a few names can differ from the Info tab's: in Spanish, Static is "Elec. Estática" in the filter. `SpeciesGameIndex` reads the moves and abilities of every species with its locations.

`PokedexFiltersViewModel` in `src/FullDex.Desktop` keeps the search, the state filter, the filters and their chips, and the sort order. `MainWindowViewModel` resets it for a new save, gives it the species index, and lists the species again when it changes.

### Grid view

The view switch shows the species as a list of rows or as a grid of tiles. Both views list the same species in the same order, follow the search, filters, and sort order, and share the selected species. Each tile has a cut top-right corner and shows the marker in the top-left corner, the sprite at 2×, the number, and the name, with the "NEW" tag in the top-right corner. Tiles don't show type badges. A species not seen shows `?????` and leaves the sprite's space empty, as its row does. The selected tile is black with an accent bar at the bottom and the raised shadow.

The columns are at least 148 pixels wide and share the list column's width, so the 760-pixel minimum window shows one or two. `VirtualizingTileGrid` in `src/FullDex.Desktop` lays out the tiles and creates them only for the rows in view and one row on either side, like the list's virtualizing panel, and keeps the focused tile when it scrolls out of view so Tab returns to it.

## Planner

The navigation's **Planner** button shows the Planner screen, which lists the species a completion goal needs. Its left column lists the goals in three groups, each goal with its count:

- **Where to catch**: [Catchable now](#catchable-now) and [Missing by place](#missing-species-by-place), once the species index is built. Catchable now shows `…` until its rates are loaded.
- **How to get them**: [Ready to evolve](#ready-to-evolve), [Ready to breed](#ready-to-breed) in Generation II and later games, then [Obtainable in this save and From other games or events](#how-to-get-a-species) once the species index is built. From other games or events becomes [In my other games](#which-of-my-games-has-it) while other saves are added, and [All my games](#all-my-games) has only In my games.
- **Rewards**: the [diplomas and Shiny Charm](#diploma-and-shiny-charm) of the current Pokédex view, each with its progress, for example "140/150 caught" or "Complete", and a segmented bar of 20 segments.

The goals follow the Pokédex view chosen on the Pokédex screen, and the species keep that view's order.

- A new save starts on Ready to evolve, which needs no download. The chosen goal stays chosen while its progress changes, through reloads and view changes, until another save opens.
- Missing by place and Catchable now show the region map, the list of places with their counts, and the species of the chosen place side by side. The other goals show one list across the screen. Each species has a line below its name, as each goal describes. Beside the map and the places, the rows leave out their type badges to keep room for that line.
- At widths up to 1,000 pixels, the map moves above the places and the species, at most 150 pixels tall.
- Selecting a species, with a click or Enter, opens it in the Pokédex screen, clearing the search and filters when they hide it, as selecting an evolution stage does.
- When the options hide species of the chosen goal, the note above the list counts them and has a button that shows them, as described in [How to get a species](#how-to-get-a-species).
- The Pokédex screen lists every species whatever the goal, and its rows have no second line. A goal applies only while the Planner is shown, so the Pokédex screen loads no encounter rates.

`PlannerViewModel` keeps the goals, the places, and the Planner's species. `MainWindowViewModel` gives it a `PlannerSource` with the shown save and view, and refreshes it when they change. `SpeciesGoalOption` holds each goal's group, name, count, and reward progress.

### Ready to evolve

The Ready to evolve goal lists the species of the current view that aren't caught but whose previous stage the player [owns](#owned-pokémon) now, with a line below the name, for example "You have Kadabra · Trade". A caught Kadabra the save no longer holds doesn't make Alakazam ready, because it may have been traded away. Only the stage right before counts, so an owned Charmander makes Charmeleon ready, not Charizard, and every branch of an owned Eevee is ready. The methods come from the Evolution tab's family for the save's game. A screen reader announces the line after the row.

An evolution that uses or holds an item, such as Pikachu with a Thunder Stone or Onix traded holding a Metal Coat, says whether the player has the item after the method: "You have Pikachu · Use Thunder Stone (you have one)" or "(you don't have one yet)". The item counts in the bag, in the PC's item storage, which the player can take items out of as they take Pokémon out of the boxes, or held by any owned Pokémon. An evolution without its item stays listed, because many items can be bought or found later. Only the open save counts, and Ready to evolve isn't shown in [All my games](#all-my-games), so an item in one save never makes another save's evolution ready. `PokedexProgress.CountItem` counts the item, and `EvolutionCondition.ItemId` numbers it as the save's game does: Gold, Silver, and Crystal read the Generation III evolution table, so their items are converted to the Generation II numbering of their bags.

### Ready to breed

The Ready to breed goal, in Generation II and later games, lists the first-stage species of the current view that aren't caught and that a Pokémon of their family the player owns can hatch, with a line such as "Breed your Raichu". A parent in the Undiscovered egg group, such as Nidoqueen, can't breed. A genderless or male-only parent needs a Ditto: the line says "Breed your Magnemite with a Ditto" when the player owns one, and "Breed your Magnemite · needs a Ditto" when not. A parent that needs no Ditto is preferred, then the earlier stage. The rules match the Bred from line of [How to get a species](#how-to-get-a-species), so incense babies aren't told apart, and the gender of the owned Pokémon isn't checked. The names follow the list, as in Ready to evolve, because an owned species' Evolution tab already shows its first stage. `ReadyBreedings` in `src/FullDex.Desktop` finds them.

### Diploma and Shiny Charm

Each reward goal lists the species it still needs. The rewards of a regional Pokédex appear in that view, and the National Pokédex rewards in the National view. `PokedexRewards` in `src/FullDex.Domain` records each game's rewards, whether they count seen or caught species, and the species they leave out, following the diploma and Shiny Charm tables on Bulbapedia:

| Games | Rewards |
| --- | --- |
| Red, Blue, Yellow | Diploma: 150 caught, without Mew. |
| Gold, Silver, Crystal | Diploma: 249 caught, without Mew and Celebi. |
| Ruby, Sapphire, Emerald | Hoenn diploma without Jirachi and Deoxys. National diploma without Mew, Celebi, Jirachi, and Deoxys, and also without Chikorita in Ruby and Sapphire, because of a bug, or without Lugia and Ho-Oh in Emerald. Saves that don't record Emerald use the Ruby and Sapphire rule. |
| FireRed, LeafGreen | Kanto diploma without Mew. National diploma without Mew, Lugia, Ho-Oh, Celebi, Jirachi, and Deoxys. |
| Diamond, Pearl | Sinnoh diploma: every species seen, without Manaphy. National diploma without Lugia, Ho-Oh, and the Mythical Pokémon up to Arceus. |
| Platinum | Sinnoh diploma: all 210 species seen, Manaphy included. National diploma as in Diamond and Pearl. |
| HeartGold, SoulSilver | Johto diploma without Mew and Celebi. National diploma without the Mythical Pokémon up to Arceus. |
| Black, White | Unova diploma without Victini, Keldeo, Meloetta, and Genesect. National diploma without the Mythical Pokémon up to Genesect. |
| Black 2, White 2 | As Black and White, plus the Shiny Charm for the same National Pokédex. |
| X, Y | Central Kalos diploma without Diancie, Hoopa, and Volcanion, Coastal Kalos without Articuno, Zapdos, and Moltres, and Mountain Kalos without Mewtwo. National diploma and Shiny Charm without the Mythical Pokémon up to Volcanion. |
| Omega Ruby, Alpha Sapphire | Hoenn diploma without Rayquaza, Jirachi, and Deoxys. National diploma and Shiny Charm without the Mythical Pokémon up to Volcanion, except Deoxys, which they need. |
| Sun, Moon, Ultra Sun, Ultra Moon | No diploma. The Shiny Charm for the Alola Pokédex, without its Mythical Pokémon. |

Every diploma counts caught species except the Sinnoh diplomas, which count seen ones; a caught species counts as seen. X and Y also give a diploma for completing all three Kalos Pokédexes, which isn't listed because it follows from the three regional ones. The Shiny Charm of Black 2 and White 2, X and Y, and Omega Ruby and Alpha Sapphire is assumed to use the same species as the National diploma, so Omega Ruby and Alpha Sapphire need Deoxys for it too.

## Catch planner

The [catch planner](roadmap.md#catch-planner) answers what to catch next and where: the missing species of a location, the region map colored by missing species, how to get each missing species, the move and ability filters, and what can be caught now. Every suggestion follows the same two options as the list and the detail panel, so the planner never reveals more than selecting the species would.

- **Names follow the list.** A species the list shows as `?????` stays `?????` in every suggestion, unless "Show unseen Pokémon" is on.
- **Places and methods follow the Area tab.** A suggestion says where a species is found, how to get it, or when it can be caught only when the species' detail panel shows its reference data: when it's caught, or when its name is shown while "Show all species data" is on. `SpeciesSearch.ShowsData` already makes this check for the type filter. Missing species aren't caught, so with "Show all species data" off the planner places none of them.
- **Hidden species are counted, not placed.** Each goal's count includes the species the options hide, so a goal never looks empty when it isn't, and a note above the chosen goal's list says how many are hidden, for example "3 species hidden by your spoiler settings." When the list is empty, a [message in its place](#messages) offers to show them instead. The planner doesn't count them per place, because a count on Union Cave would say that something missing lives there. The region map colors each place by the species it can show.
- **Filters match only species whose data is shown**, as the type filter does. The move, ability, "Obtainable in this save", and catchable-now filters leave the other species out, instead of listing them as `?????`.
- **What a caught species' panel shows stays available.** A caught species' Evolution tab already shows its evolutions and their methods, so Ready to evolve keeps saying "You have Kadabra · Trade" for a missing Alakazam whatever the options, and Ready to breed keeps naming the owned parent, with Alakazam's name following the list.

An export of planner results follows the same rules, as [Exporting missing species](#exporting-missing-species) does.

### How to get a species

The Planner adds two goals once the species index is built in the background: **Obtainable in this save** and **From other games or events**, each with its count. They list the missing species of the current view whose data the detail panel shows, with a line below the name that says how to get the species. The counts include the species the options hide, and a note above the list says how many of the goal's species are hidden. Its button names what it shows: **Show them** when the list shows the names of all of them, **Show seen ones** when it shows some, and **Show unseen ones** when only `?????` species are hidden. The first two turn on "Show all species data", and the last turns on "Show unseen Pokémon" too, so each click lists more species and no unseen name is revealed without the button saying so.

`SpeciesGameIndex` works the ways out from the locations of every game of the save's family and the evolution family of the save's game:

| Line | When |
| --- | --- |
| Wild, Gift or one-time encounter, In-game trade | The game has an encounter of that kind. |
| Evolves from Kadabra (Trade) | The game has no encounter, and the previous stage is obtainable. The method follows the Evolution tab. |
| Bred from Pikachu | The game has none of the above, the species is the first stage of its family, the game is Generation II or later, and a later stage is obtainable and isn't in the Undiscovered egg group. A genderless or male-only parent needs an obtainable Ditto. Incense babies aren't told apart. |
| Only in LeafGreen | Only another game of the family has the species, by any of the ways above. For a save that doesn't record its game, the line follows an obtainable species, for example "Wild · Only in FireRed". |
| Event only | A Mythical Pokémon, a species found only at a place an event item opens, such as Navel Rock or Liberty Garden, or a species a PKHeX.Core event gives. Generation IV and later add "online service ended", because Nintendo Wi-Fi Connection and the Nintendo 3DS online services have closed. |
| From another game | Anything else: a trade from another game of the generation, or a transfer from an earlier one. |

Missable encounters, such as a legendary the player defeated, still count as obtainable, because detecting them needs each game's event flags. The Dream World and the Pokéwalker aren't listed, because the Area tab leaves them out.

### Missing species by place

The Planner adds **Missing by place** once the species index is built, with the number of missing species found in a place, including hidden ones. Choosing it shows the list of places, which lists each place of the save's game with missing species, in the game's order of its locations, with its count. The list shows the missing species of the chosen place, with a line below each name that names the encounter methods there, for example "Walking, Surfing", or "Walking (FireRed)" when only one game of the pair has it. Every missing species of the place stays listed whatever the time, because the goal answers what is missing there at all. The encounter rates of the place's species load from PokéAPI in the background, and once they arrive each method gains the rate that applies at the computer's current time, for example "Walking (Night 85%)", or "Surfing (not now)" when the encounter doesn't happen at this time. Without a connection, the lines stay as they are, and the note above the list says how many species' rates couldn't be loaded. The note also names the time of day or season, as in [Catchable now](#catchable-now). Places whose missing species the options all hide aren't listed, and the note above the list counts the goal's hidden species, as in the other planner goals.

When the save's region has a [region map](#region-map), the map appears beside the list of places. Each place is colored by the number of missing species it can show, in three strengths of red: the MapFew token for one, the accent color for two to four, and the MapMany token for five or more, so the color grows stronger with the count in both themes; places without any stay in the Track color. The chosen place has an outline in the Text color. Clicking a line or a stop chooses its place; when places share one, such as a town and a building inside it, the one with the most missing species is chosen. The map repeats the list of places for the mouse, so keyboard and screen reader users choose the place in the list, which shows the counts. A legend below the map explains the colors.

`SpeciesGameIndex.Places` groups the locations by area name, and `MissingSpeciesMap` in `src/FullDex.Desktop` colors the map, which `RegionMapView` draws.

### Catchable now

The Planner adds **Catchable now** once the species index is built. It lists the missing species of the current view whose data the detail panel shows and that have a wild encounter whose rate applies at the computer's current time, with a line below the name that names the encounter with the best rate now, its method, and that rate, followed by how many other places have the species now, for example "Route 29 · Walking · Night 85% · 1 more place". The goal shows its count once the rates are loaded, and `…` until then. The rates of hidden species aren't loaded, so while the options hide species with a wild encounter, the count is a minimum, for example `12+`, or `?` when no species is listed, and the note says how many hidden species may be catchable now.

The rates and their conditions come from PokéAPI, as in the Area tab, so the goal needs a connection the first time. Choosing the goal loads the rates of the species it can show, one species at a time, and a note above the list counts them, for example "Loading encounter rates: 12 of 80 species." Until the rates are loaded, the space below the note stays empty, because whether the goal has species isn't known yet. If none can be caught now, the message that says so is centered across the full width, without the columns for the map and the places. Rates already loaded for the Area tab or an earlier choice aren't requested again. When some can't be loaded, the note counts them and says to check the connection and choose the goal again, which retries them.

`EncounterClock` in `src/FullDex.Application` applies each game's clock rules:

| Games | Rule |
| --- | --- |
| Gold, Silver, Crystal | Morning from 4:00, day from 10:00, night from 18:00. |
| Diamond, Pearl, Platinum, HeartGold, SoulSilver | Morning from 4:00, day from 10:00, night from 20:00. |
| Sun, Moon, Ultra Sun, Ultra Moon | Day from 6:00, night from 18:00. Moon and Ultra Moon run 12 hours apart from the clock. |
| Black, White, Black 2, White 2 | A new season each month: spring in January, May, and September, summer in February, June, and October, autumn in March, July, and November, and winter in April, August, and December. |
| The other games | Their encounters don't depend on the clock. |

Once the rates are loaded, the list of places offers All places, then each place with species catchable now, with its count. Choosing a place lists the species catchable now there, and the line names that place's encounter. When the save's region has a [region map](#region-map), the map appears beside the list of places, colored by the number of species catchable now in each place, with the same colors, outline, and clicks as the Missing by place map. Its legend says it counts species catchable now. The Missing by place map keeps counting every missing species, so that its colors don't change with the time of day.

The note names the time of day or season, for example "Now: Night, by the computer's clock." Gold, Silver, and Crystal keep the cartridge's own clock, so their note adds that the game's clock may differ. The list follows the clock: it's checked each minute while the goal is chosen.

- Encounters that need a swarm are left out, because the save doesn't record today's swarm species. So are the Gold, Silver, and Crystal phone swarms and the Island Scan, whose species change by weekday.
- The Bug-Catching Contest counts only on Tuesdays, Thursdays, and Saturdays.
- Conditions the player controls, such as the Poké Radar, a GBA cartridge in the DS slot, the radio, or a Generation V spot, don't keep an encounter out. The line names them, as the Area tab does.
- Gifts, one-time encounters, in-game trades, Hidden Grottoes, and DexNav encounters have no rate, so they aren't listed. "Obtainable in this save" lists them.

### Choosing the game

Red and Blue, Gold and Silver, Ruby and Sapphire, FireRed and LeafGreen, and Diamond and Pearl saves don't record which game created them. For these saves, and for a HeartGold or SoulSilver save whose recorded game is neither, the save button's menu offers either game, for example "FireRed or LeafGreen", and each game, as segmented buttons with a one-line explanation. The save button's second line follows the choice, for example "FireRed · ID 31415". Choosing a game limits the Area tab, the evolutions, and the planner to that game, so a version exclusive of the other game moves to From other games or events. The choice is stored for each save in `preferences.json`, by the save's identity, and chosen again when the save opens.

## Finding saves on first launch

When no save opens on launch, the welcome screen lists up to six saves as cards: first the recent saves that still exist and read as supported saves, then the saves found in the save folders of common emulators, the most recently written first. A save that is both recent and found is listed once, as a recent save. Selecting a card opens the save like a recent save. FullDex looks only in the folders those emulators use by default:

| Emulator | Windows | macOS | Linux and Steam Deck |
| --- | --- | --- | --- |
| RetroArch | `%APPDATA%\RetroArch\saves` and `C:\RetroArch-Win64\saves` | `~/Library/Application Support/RetroArch/saves` and `~/Documents/RetroArch/saves` | `~/.config/retroarch/saves` and the Flatpak folder |
| Citra, Lime3DS, Azahar | `%APPDATA%\<name>\sdmc\Nintendo 3DS` | `~/Library/Application Support/<name>/sdmc/Nintendo 3DS` | `~/.local/share/<name>-emu/sdmc/Nintendo 3DS`, and the Citra and Azahar Flatpak folders |
| OpenEmu | | `~/Library/Application Support/OpenEmu` | |
| EmuDeck | | | `~/Emulation/saves` |

- A candidate is a `.sav`, `.srm`, or `.dsv` file, or a Nintendo 3DS `main` save in a game's `data` folder, between 8 KiB and 2 MiB. FullDex reads the 24 newest candidates and lists those that read as supported saves, so other games' saves are left out.
- mGBA, VisualBoyAdvance-M, melonDS, and DeSmuME keep saves next to the game by default, so their saves can't be found without knowing where the games are. Open those with the file picker.
- The search runs in the background after the window opens. A folder that can't be read is skipped, and nothing is shown when nothing is found.

`EmulatorSaveLocator` in `src/FullDex.Infrastructure` finds the candidates, and `FoundSavesViewModel` in `src/FullDex.Desktop` reads them and the recent saves. The desktop depends only on the `ISaveFileLocator` port.

## Exporting missing species

**Export missing species…** in the list toolbar's **⋯** menu saves the species of the current Pokédex view that aren't caught yet, so players can keep a checklist outside the app. The file dialog offers CSV and plain text, and the file's extension decides the format: `.txt` writes plain text, and any other extension writes CSV.

- The export lists every species of the view that isn't caught, in list order, whatever the search and state filter show.
- Each species has the number of the current view, the name, and its state, Seen or Not seen, in the app's language. The CSV has a header row, and plain text has one line per species, for example `002 Ivysaur (Seen)`.
- Names follow the list, so an unseen species stays `?????` unless "Show unseen Pokémon" is on. An export never reveals more than the list.
- The CSV starts with a UTF-8 byte order mark, so spreadsheet apps read accented names, such as Flabébé, correctly.
- When every species of the view is caught, the status line says there's nothing to export, and no file dialog opens.

## Regional Pokédex

When the save's game is known, the list toolbar starts with a drop-down with National followed by each regional Pokédex of the game, for example National and Unova. A game with several regional Pokédexes, such as Kalos with Central, Coastal, and Mountain, gets one option for each. National is selected after each load.

- The parser identifies the save's game family, and each family has its regional Pokédexes: Gold, Silver, and Crystal to original Johto, FireRed and LeafGreen to Kanto, Ruby, Sapphire, and Emerald to Hoenn, Diamond and Pearl to original Sinnoh, Platinum to extended Sinnoh, HeartGold and SoulSilver to updated Johto, Black and White to original Unova, and Black 2 and White 2 to updated Unova. Red, Blue, and Yellow have none in the selector: their Kanto Pokédex numbers species like the national one, so the selector is hidden and the list shows national numbers.
- The regional view lists only that region's species, in regional order, with regional numbers. Unova numbering starts at 000 (Victini), as in the games.
- The seen and caught counts and completion in the top bar follow the selected view.
- Searching by number matches the number shown in the current view.
- While the numbering loads, the status line says so. If it can't be loaded, the selector returns to National and the status line explains why.

`PokeApiRegionalPokedexProvider` in `src/FullDex.Infrastructure` retrieves and caches the numbering. The desktop depends only on the `IRegionalPokedexProvider` port.

## Species info

When a caught species is selected, or any species whose name is shown while "Show all species data" is on, the info card shows its category, types, height, and weight, and the box below the card shows its Pokédex description.

- The entry matches the save's game. Types come from that game's generation, so Clefairy is Normal in Black 2, not Fairy. The description comes from that game, or from the first game of the pair when the save doesn't say which one it is, for example Ruby for Ruby, Sapphire, and Emerald saves.
- The category and description use the app's language, and fall back to English when PokéAPI has no text in that language.
- The entry downloads after the selection stays on a species for a moment, so moving through the list with the keyboard doesn't send a request per row. While it loads, the description box says so. If it can't be loaded, the card shows placeholders and the box explains why.

`PokeApiSpeciesDetailsProvider` in `src/FullDex.Infrastructure` retrieves and caches the entries. The desktop depends only on the `ISpeciesDetailsProvider` port.

## Forms

This section records how [forms](roadmap.md#collection-model) are tracked. It replaces the earlier decision not to show forms.

- The list keeps one row per species, as it does for [Alolan forms](#decisions). A species whose forms the save records has a Forms tab in the detail panel, which lists each form with the seen or not-seen marker under a heading that counts them, for example "14/28 forms seen". Species stay identified by their number, and the seen forms are extra data on the species' progress.
- A form that isn't seen shows as `?????` with no sprite, as an unseen species does in the list, and the count still includes it, so "14/28 forms seen" tells the player how many are missing but not which. Turning on "Show unseen Pokémon" reveals the names and faded sprites of the unseen forms, so players who want a full checklist get one.
- A form is seen or not seen. The saves record which forms were seen, but record caught only for the whole species, so a form is never shown as caught. [Owned Pokémon](#owned-forms) add which forms the player owns.
- Only the forms the save's game records are shown, and a species whose forms the game doesn't record has no count and no Forms tab:
  - Red, Blue, Yellow, Gold, Silver, and Crystal record no forms. Ruby, Sapphire, Emerald, FireRed, and LeafGreen record only the first Unown and Spinda seen, so they show no forms either.
  - Diamond and Pearl record the forms of Unown, Deoxys, Burmy, Wormadam, Shellos, and Gastrodon. Platinum adds Rotom, Giratina, and Shaymin, and HeartGold and SoulSilver also add Pichu.
  - Black, White, Black 2, White 2, and the Nintendo 3DS games record the forms of every species that has them.
- Only forms a Pokémon keeps outside battle count, such as Unown's letters, Burmy's cloaks, Deoxys's and Rotom's forms, Vivillon's patterns, and Oricorio's styles. Mega Evolutions, Primal Reversion, and other forms that last only for a battle are left out, and so are differences between male and female Pokémon, which aren't forms.
- A species hidden as `?????` shows no form count and no Forms tab, so forms never reveal more than the list. Forms are progress, not reference data, so the tab follows the name and doesn't depend on "Show all species data".
- Forms that look the same as another form are left out too: Zygarde with Power Construct, Rockruff with Own Tempo, and the forms Ultra Sun and Ultra Moon record for Mothim, Scatterbug, and Spewpa. Meowstic's female form is a difference between male and female Pokémon, and Minior counts only its core colors, because its Meteor Form lasts only for a battle. Totem Pokémon aren't counted.
- The Forms tab is the last tab. It shows each form as a tile with its sprite, the seen marker, and its name, and wraps the tiles to the panel's width. The rows and the grid view's tiles don't show the count, to keep the list quiet; it was on the rows at first, as [Owned on the Pokédex screen](#owned-on-the-pokédex-screen) explains.
- The saves record forms differently in each generation. `PkhexFormProgress` in `src/FullDex.Infrastructure` reads them: Generation IV saves keep a list of the forms seen, in the order they were seen; Generation V and VI saves keep a flag for each form; and Generation VII saves keep each form's flags as an entry after the last species, where the regular form's entry is the species' own, so a Sun or Moon species seen only in another form may also show its regular form as seen. Form names come from the text bundled with PKHeX.Core, in the save's generation, so Pikachu's forms are its costumes in Omega Ruby and Alpha Sapphire and its caps in Sun and Moon. `PokespriteAssetCatalog.GetFormSpriteUrl` maps each form to its PokéSprite sprite, and `FormsTabViewModel` loads the sprites and keeps them for the session.

## Owned Pokémon

This section records how the [collection model](roadmap.md#collection-model) shows the Pokémon the player owns now, and where they are. The saves record seen and caught for the whole game, but a caught species may have been traded away or released, so FullDex also reads the Pokémon the save holds.

Two questions get two screens. The Pokédex screen answers "What has my game recorded?" and stays quiet: seen, caught, and the species' data. The [Collection screen](#collection-screen) answers "What do I have, how many, and where?", for players who want that detail.

### What counts as owned

There's no official definition. Living-dex players use the term for a save that holds one of every species at the same time, usually sorted in the PC boxes, and some add rules of their own: every form (a form living dex), every species shiny, or each species from the game it debuted in (an origin dex). See [Living Pokédex](https://bulbapedia.bulbagarden.net/wiki/Living_Pok%C3%A9dex) on Bulbapedia. FullDex follows the common part of those rules: a species is **owned** when the player can take a Pokémon of it out of a place in the game itself, with no online service and no other device.

| Place | Games | Counts |
| --- | --- | --- |
| Party and boxes | All | Yes. |
| Day Care | All, two Day Cares in Omega Ruby and Alpha Sapphire, and the Route 5 Day Care too in FireRed and LeafGreen | Yes. The egg the Day Care holds doesn't. |
| Battle Box | Black, White, Black 2, White 2, X, Y, Omega Ruby, Alpha Sapphire | Yes. |
| Poké Pelago | Sun, Moon, Ultra Sun, Ultra Moon | Yes. |
| Fused with Kyurem or Necrozma | Reshiram or Zekrom in Black 2, White 2, and the Nintendo 3DS games; Solgaleo or Lunala in Ultra Sun and Ultra Moon | Yes. The DNA Splicers or N-Solarizer separate them in the game. |
| GTS, Pokémon Global Link, Pokéwalker | Generation IV to VII; Black, White, Black 2, White 2; HeartGold, SoulSilver | No. They depend on an online service or another device, and the online services have closed. |
| Battle Agency rentals | Ultra Sun, Ultra Moon | No. They aren't the player's Pokémon. |
| Pokémon Bank, Pokémon HOME, other saves | | No. The save doesn't hold them. |

- Eggs never count, wherever they are, because they haven't hatched.
- X, Y, Omega Ruby, and Alpha Sapphire keep one more slot for a Pokémon a character holds during an event. What it holds and whether the player gets it back needs checking against real saves before it counts.
- PKHeX.Core reads every place in the table. The party, the boxes, and the Day Care come from the save itself, and the other places from its extra slots, where PKHeX.Core 26.12.2 gives each place a type of its own.

### Owned on the Pokédex screen

- Owned is extra data on the species' progress, not a fourth marker: the seen and caught markers stay as they are. An owned species is caught, so owned follows no spoiler option.
- Neither the rows nor the detail card show owned, and screen readers don't announce it there: how many the player owns and where belong to the Collection screen. A box icon on the card was tried and removed, because it didn't say what it meant and repeated the Collection screen. The rows' accessible names still include the forms seen, which the Forms tab shows.
- The Pokédex screen has no Owned filter. An **Owned** chip in the Filter menu came first and left when the Collection screen's All, Owned, and Not owned buttons replaced it. Owned isn't a state button either, because the state buttons match one marker each.
- The first version showed the box icon and count on the rows, after the name, and the form count beside them. It made the list noisy, and the alternatives each had a cost: next to the name it reads as part of the name, a slanted tag looks like a type, a badge on the sprite pulls attention from the sprite, and a quiet edge doesn't say what it means. The options are in `design-references/mockups/owned-01.html`. The rows went back to the sprite, marker, number, name, "NEW", and types, and the detail moved to the Collection screen.

### Collection screen

The navigation's **Collection** button, after Planner, shows what the player owns for the species of the current Pokédex view, in that view's order. Ctrl+3 (Cmd+3) shows it. It's there for every save, because every game has a party and boxes, so the navigation shows whenever a save is open, and the Planner button only for a save with goals to plan.

- The header says "212 of 386 species owned · 540 Pokémon", with the search box, the **All**, **Owned**, and **Not owned** buttons, and the [Shiny toggle](#shiny-pokémon). All is chosen first, so the gaps show in Pokédex order. Not owned is the living dex's checklist.
- The list has one row per species, with square corners as on the Pokédex screen, but a straight right end, because the rows read as a table, and no type badges: the sprite at 1×, clipped to the 40-pixel row, the marker, the number, and the name, then three plain-text columns: how many the player owns, where they are, and the forms owned out of those the game records, for example "2/3 forms", for species with forms. A species the player doesn't own has its sprite faded, its number in Text 3, and its columns empty; its marker and name stay, as in the mockup. The selected row is on ink, with its sprite, marker, and number on an accent block that ends in a slant, as on the Pokédex screen. Species not seen stay hidden as `?????`, as on the Pokédex screen.
- The where column names each place once, in the game's order, for example "Party · Box 3 · Day Care", with box names as the player set them, or "Box 3" for a box that keeps its default name, and ends with "+2 more" when they don't fit.
- The panel on the left, where the Pokédex screen has its detail panel, shows the selected species: its sprite at 2×, number, name, and count, for example "You have 3 · 2/3 forms", then the [Where it is](#where-it-is) list and an **Open in Pokédex** button. Enter on a row does the same. For a species the player owns none of, a note replaces the list: "You caught Kadabra, but the save doesn't hold one now: it may have been traded, evolved, or released.", "You haven't caught Kadabra.", or "Not seen yet." The panel scrolls with the keyboard, as the detail tabs' content does.
- The search box matches as the Pokédex screen's does and never matches a hidden name. The Collection keeps its own search and buttons; a new save resets them, and a reload keeps them and the selected species.
- At widths up to 1,000 pixels, the forms column is hidden and the panel narrows to 310 pixels. At the 760 × 520 minimum, the where column is trimmed and the panel keeps the full list.
- The mockup is `design-references/mockups/collection-01.html`. It shows the sprites at about 0.6×; they stay at 1× instead, because pixel art scales only by whole numbers and the smaller sprites were hard to recognize.

### Where it is

The Collection screen's panel lists each Pokémon of the selected species, so players find it without searching every box:

- "In the party", "At the Day Care", "In the Battle Box", "At Poké Pelago", or "Fused with Kyurem".
- For a box, its name as the player set it, then the slot as the game shows it: "Box 7 · row 2, column 6" for the 6-by-5 boxes of Generation III and later, and "Box 3 · 12th" for the 20-slot lists of Red, Blue, Yellow, Gold, Silver, and Crystal.
- A form or a shiny Pokémon adds it, for example "Box 2 · row 1, column 3 · Sandy Cloak". Levels, nicknames, and other details aren't shown, because the players' question is where, not which.
- The places follow the game's order: party, boxes in order, then the other places.

A Boxes screen that arranged the view's species 30 to a box was built and dropped before it was released, because it repeated the grid view with the Owned filter. The Collection screen doesn't redraw boxes, which the game's PC already shows: it lists what the Pokédex screen leaves out, across the whole save.

### Owned forms

The Collection screen shows the forms the player owns, so players can build a form living dex: its forms column counts them, and its panel names the form of each Pokémon. The Pokédex screen's Forms tab stays seen or not seen, as [Forms](#forms) describes. A Pokémon of any form makes its species owned.

- Below Where it is, or the note for a species the player doesn't own, the panel's **Forms** section lists each form the game records as a tile, as the Forms tab does: the sprite, the seen marker and the name, then how many the player has, for example "You have 2" or "You have none". A form the player doesn't own has a faded sprite, as a Collection row does, so the missing forms stand out.
- The section follows the Forms tab's rules: it shows only for a species whose name is shown and whose forms the game records, and a form that isn't seen shows as `?????` until "Show unseen Pokémon" is on. A form the player owns always shows its name and sprite, because the Where it is list already names it.
- The Collection list has no button for species missing a form; the forms column and the panel answer which forms are missing.

### Shiny Pokémon

The Collection screen's Shiny toggle lets players build a shiny living dex: one shiny Pokémon of every species.

- A **Shiny** toggle follows the All, Owned, and Not owned buttons. While it's on, the whole screen counts only shiny Pokémon, and the buttons become All, **Have shiny**, and **Need shiny**, because the player may own regular ones of a species they still need. Need shiny is the shiny living dex's checklist.
- It's a toggle and not two more buttons beside Owned and Not owned, because "Not shiny" could mean a species without a shiny or a Pokémon that isn't shiny, and five buttons take too much of the toolbar. It isn't a column either, because most rows would leave it empty.
- The header says "38 of 714 species shiny · 1 ready to evolve · 7 can't be shiny". The last two parts show only when they aren't zero. The have, where, and forms columns, the faded rows, and the accessible names count only shiny Pokémon too, so a row never mixes both counts.
- The panel follows the toggle: "You have 1 shiny", and the Where it is list and the Forms section with only the shiny ones. For a species the player owns but has no shiny of, the note says "You have 3 Kadabra, but none is shiny." The other notes stay as they are. A form tile says "1 shiny" or "No shiny", which fits its width, and a form the player owns keeps its name and sprite even when none of them is shiny.
- While the toggle is off, a gold four-pointed star in the have column marks each species the player has a shiny of, and the row's accessible name says how many. The panel adds "Shiny" to a shiny Pokémon's line.
- While the toggle is on, the rows, the panel, and the form tiles show the shiny sprites, so players can tell whether they like a color before they look for it. `ShinySpriteCache` loads them the first time the toggle is turned on, the species the player has first, and keeps them in memory for the session. `PokespriteProvider` in `src/FullDex.Infrastructure` downloads each regular and shiny sprite once and keeps its file on disk. The regular sprite stays until the shiny one arrives.
- Hidden names stay hidden: a `?????` row has no shiny sprite and no hint, and the header's count of evolutions leaves it out. The toggle doesn't change the Pokédex screen or the Planner.
- As with the search and the buttons, a new save turns the toggle off, and a reload keeps it.
- The toggle is hidden for Red, Blue, and Yellow, which don't show shiny Pokémon. All my games shows it when at least one added save is from a later game, and removing the last such save turns it off.

A species the player has no shiny of can show a hint in the where column, and the panel explains it in a sentence. The first that applies shows:

| Where column | When | In the total and Need shiny |
| --- | --- | --- |
| Can't be shiny | No game or event of the save's generation ever gave a shiny one, such as Victini in X, as `UnobtainableShinies` in `src/FullDex.Domain` lists. In All my games, this must be true of every game that has the species. | No, unless the player has a shiny one. Otherwise nobody could complete the collection. |
| Evolve a spare Pidgeotto | The player has two or more shiny Pokémon of the stage right before it. It's in the main text color, because it's the one hint the player can act on now. | Yes |
| Evolving uses your only Eevee | The player has a single shiny one of that stage, so evolving it only moves the gap. | Yes |
| Only from another game or event | The game gives the species, or an earlier stage of it, but never as shiny, such as Mewtwo in X. | Yes |

- "Ready to evolve" in the header counts the spares and not the branches, so two shiny Eevee count once, although every evolution's row shows the hint.
- A species that the game doesn't give at all has no hint, because the Planner's From other games or events goal already lists it.
- All my games shows only the "Can't be shiny" hint, as the Planner's Ready to evolve goal doesn't cover All my games either.
- The evolutions and the locks come from `SpeciesGameIndex`, which is built in the background, so those hints can appear a moment after the save opens.
- `PkhexLocations.IsShinyLocked` finds the locks from PKHeX.Core's encounters. It leaves event gifts out, and includes eggs and earlier stages, because a shiny Pokémon stays shiny when it evolves. PKHeX.Core can't tell which shiny Pokémon no event ever gave, so `UnobtainableShinies` records them by hand.
- Locks on a single form, such as Cosplay Pikachu, aren't shown.

### Where it lives in the code

`StoredPokemon` in `src/FullDex.Domain` holds each Pokémon's species, form, place, held item, and whether it's shiny, `PokedexProgress.StoredPokemon` lists them, `PokedexProgress.BoxNames` holds the box names, and `PokedexProgress.Items` holds the items of the bag and the PC. `PkhexStoredPokemon` in `src/FullDex.Infrastructure` reads them. `CollectionViewModel` and `CollectionRowViewModel` in `src/FullDex.Desktop` build the Collection screen, and `StoredPokemonPlaces` words each place. The panel's forms are a second `FormsTabViewModel`, `MainWindowViewModel.CollectionForms`, which counts the Pokémon of each form and shares the loaded form sprites with the Forms tab.

How PKHeX.Core 26.12.2 exposes the places:

- The Day Cares come from `IDaycareStorage`, or `IDaycareMulti` in Omega Ruby and Alpha Sapphire. Their slots hold raw data, which `SaveFile.GetStoredSlot` reads correctly in every generation.
- The other places come from `SaveFile.GetExtraSlots`, typed by `StorageSlotType`. Poké Pelago is returned only with `all: true`.
- The extra `Daycare` slot is the Route 5 Day Care in FireRed and LeafGreen, but the Day Care's egg in Gold, Silver, and Crystal, so only the first counts.
- Box names come from `IBoxDetailNameRead`. A box the player never renamed reads as blank, as spaces, or, in Generation IV, as U+FFFF characters, so those read as an empty name. Red, Blue, and Yellow can't name boxes, but PKHeX.Core reads them with English default names, so only saves that are also `IBoxDetailName` report names.
- A blank `PKM` that PKHeX.Core creates has a personality value and trainer ID of 0, which makes it shiny; tests call `SetUnshiny` on the Pokémon they build.
- `PKM.IsShiny` is true for a Red, Blue, or Yellow Pokémon that would be shiny once traded to Gold, Silver, or Crystal. Those games don't show shiny Pokémon, so `PkhexStoredPokemon` never reports theirs as shiny.
- The `GTS`, `Pokéwalker`, `PGL` (Pokémon Global Link), `Scripted` (the event slot of X, Y, Omega Ruby, and Alpha Sapphire), and `BattleAgency` slots don't count.

### Suggestions from owned Pokémon

[Ready to evolve](#ready-to-evolve) and [Ready to breed](#ready-to-breed) count the Pokémon in every place that counts as owned, so they say "You have Kadabra" and "Breed your Raichu" rather than "You've caught".

## All my games

Players who keep several games want one National Pokédex across them, and to know which of their games can get a species they're missing. FullDex combines the saves the player adds to **my games**. The [roadmap](roadmap.md#collection-model) builds it in steps.

### Adding a save

- The save button's menu has a **My games** section after the game choice, even before a game is added, when it says what adding games is for. It lists every added save, named as the [recent saves](#recent-saves) are, with a **Remove** button on each row. Hovering highlights the whole row, including the space around Remove. The open save is marked "Open now", and one whose file is missing or can't be read says so.
- **Add to my games** adds the open save, so it's directly below that save's path at the top of the menu, not in the My games section, where it was unclear which game it added. Only a save with a local path can be added, as only those are recent saves. **Add other games…** opens the file picker and adds the chosen files, even a single one, without leaving the open save or All my games.
- **Remove** works from any save and from All my games, and for a file that no longer opens. The status line offers **Undo** instead of asking first, because removing a game never touches its file. All my games stays shown with the games left, and keeps the search, filters, and selected species unless the change decides which game the species take their data from or how many species there are. With fewer than two games left, there's nothing to combine, so the last one opens on its own.
- Picking or dropping several files at once adds each one that reads as a save and opens All my games, with the saves added before. The status line names the files that can't be read. When only one can be read, it opens as a single save and isn't added, and when none can, the banner explains the first one. The first save added becomes the latest [recent save](#recent-saves), so a launch that can't reopen All my games opens it. The other saves aren't remembered as recent, so they don't push out the five.
- The added saves are stored in `preferences.json` as `collectionSaves`, in the order they were added, apart from the five recent saves and without a limit, so opening other saves never pushes one out. Paths are compared as the recent saves' are, so one file is added once.
- Two copies of one save, such as an emulator's save and a backup, can both be added. They do no harm, because the combined Pokédex counts each species once.

### The combined Pokédex

- Once two or more saves are added, the My games section starts with **All my games**, with the number of saves below it. Choosing All my games shows the combined collection on the Pokédex, Collection, and Planner screens, and choosing a save opens it, which leaves the combined collection. The save button then reads "All my games", with the number of saves below it, for example "4 saves", and its menu leaves out All my games and Add to my games. The recent saves leave out the added saves, so the menu lists each file once.
- The combined collection shows the navigation with the Pokédex, Collection, and Planner screens. Choosing All my games keeps the screen shown. Launching FullDex reopens the combined collection when it was shown last, with the added saves that can be read, and the status line names the others. When none can be read, it opens the latest recent save and the status line says why. `ShowAllMyGames` in the [preferences](#preferences) remembers what was shown last.
- The combined collection uses the National Pokédex, up to the highest species number of the added saves. A species is seen when any save has seen it, caught when any save has caught it, and owned when any save holds one. The progress readout counts the National Pokédex, and the "NEW" tags and the gains since the last session aren't shown, because each save keeps its own history. Reading the saves for the combined collection doesn't record them in the save history, so a save's gains compare with the last time it was opened on its own.
- The Collection screen's where column and its panel name the save's game before each place, so the player knows which game to open: "LeafGreen · Box 3" in the panel, and "LeafGreen: Box 3" in the where column, whose places are already joined with " · ". A save that doesn't record which game of its pair created it, and has no game chosen, is named for both, as "FireRed or LeafGreen". The forms column and the panel's Forms section stay empty, because each game records its own forms, and a caught species no save holds says "You caught Kadabra, but none of your games holds one now".
- The detail panel shows each species' data as the game of the most recent generation among the added saves has it, the first added among saves of that generation, because that game's data is closest to the species as it is now. The type filter and the regional forms follow that game too. Tabs that depend on one game, the Area tab and the Forms tab, show only in a single save, and so do the Pokédex rewards and the planner goals other than [In my games](#which-of-my-games-has-it).
- An added save that's missing or can't be read when the combined collection opens is left out, and the status line names it. It stays added, because it may be on a drive that isn't connected. While the combined collection is shown, FullDex watches every added save and reloads it when it changes, as it does for one save.

### Which of my games has it

- In All my games, the Planner has one goal, **In my games**, in the How to get them group. It lists the missing species of the combined collection that one of the player's games can get, with a line that names those games, for example "Catch in Platinum · Evolve in HeartGold". Each game is named once, with its best way to get the species: **Catch** for a wild encounter, **Get** for a gift, a one-time encounter, or an in-game trade, **Evolve** for an evolution, and **Breed** for breeding, in the order of [How to get a species](#how-to-get-a-species). A game counts when its species index finds the species obtainable there. A version exclusive counts only in its own game, and a save that doesn't record which game of its pair created it counts for the game the player chose, or names the game of the pair that has the species. Missing species that none of the games can get aren't listed; the Pokédex screen still shows them.
- The Planner's **From other games or events** goal becomes **In my other games** while one save is shown and others are added: it lists the species the open save can't get but another added save can, with the same line for the other saves. Species no added save can get leave the goal. The open save is left out of the other saves when it's added too.
- The species index of each added save's game is built in the background, once for each game, and kept while FullDex runs, so saves of the same game share one. Until the indexes are built, the goal shows `…` as its count. While one save is shown, FullDex reads the other added saves after the save opens, and a save that can't be read is left out quietly. It doesn't watch them, so their changes show the next time a save opens.
- The lines follow the [catch planner's spoiler rule](#catch-planner): a species the options hide is counted, not placed.

### Where it lives in the code

`SaveCollection` in `src/FullDex.Application` holds the added saves, each a `CollectedSave` with its path and its `LoadedSave`. It combines their progress into one `PokedexProgress`, and finds the saves that caught, own, or can get a species. `UserPreferences.CollectionSaves` holds the added paths, and `MyGamesViewModel` in `src/FullDex.Desktop` keeps them for the save menu. `SaveSession` reads the added saves, watches them, and adds, removes, and restores them, and `MainWindowViewModel.ShowAllMyGames` shows a `SaveCollection` without a single `LoadedSave`: the detail panel takes its game from the collection's data save, and `ReloadMyGamesSave` updates the rows when one save changes. Code that reads species reference data takes the game from `DataFamily` and `DataGame`, not from `loadedSave`, so it works in the combined collection too. `UpdateCollection` passes each added save to `CollectionViewModel.ShowCombined` as a `CollectionSave` with its game's name, which `StoredPokemonPlaces` puts before each place. `BuildGameIndex`, `FindReadyEvolutions`, and `UpdateGoals` return early or leave out their goals while `ShowsAllMyGames` is set, except In my games. `SpeciesGameIndexCache` in `src/FullDex.Application` builds and keeps the species index of each added save's game, and `SaveCollection.FindSavesThatCanGet` asks it which saves can get a species. `SaveSession` reads the other added saves after a save opens and passes them to `MainWindowViewModel.ShowMyOtherGames`, which keeps them for In my other games.

## Species reference data

This section records the design for the [species reference data](roadmap.md#species-reference-data) items so they can be built one at a time. The tabs and the "Show all species data" option are in place. Each later item adds its data and, where needed, its tab. The games don't show this data in their Pokédex. It's what players otherwise look up on wikis.

FullDex serves two kinds of players. Some want a more complete Pokédex that keeps the game's sense of mystery. Others want to complete their Pokédex and don't mind spoilers. The "Show all species data" option serves both, in the same way as "Show unseen Pokémon".

### Who sees what

| Species state | Option off (default) | Option on |
| --- | --- | --- |
| Caught | Pokédex entry and all reference data. | Same. |
| Seen | Placeholders, as today. | Pokédex entry and all reference data. |
| Not seen, shown | Placeholders. | Pokédex entry and all reference data. |
| Not seen, hidden as `?????` | Nothing. | Nothing. Turn on "Show unseen Pokémon" too. |

The option never reveals a hidden `?????` name, so the two options stay independent and each does one thing. Both are switches in the settings menu and are remembered between launches.

### Tabs

The detail panel keeps the sprite and the info card, and adds a row of underlined tabs below them: the open tab's name is in the Text color and semibold, with a slanted accent marker below it. The tabs are Info, Stats, Moves, Evolution, and Area.

- **Info**: the Pokédex entry, then abilities, gender ratio, catch rate, EV yield, base experience yield, leveling rate, base friendship, egg groups, and hatch time.
- **Stats**: base stats as labeled bars with their values and total, then type effectiveness grouped by multiplier (×4, ×2, ×½, ×¼, ×0) using the type badges.
- **Moves**: one table per learn method (level-up, TM and HM, egg, tutor). Columns are level or machine number, move name, type badge, category, and power. Power shows `—` for status moves. In Generation III games the category comes from the move's type, as in those games.
- **Evolution**: the chain from first stage to last, with each method in words, for example "Level 16" or "Use Thunder Stone". Selecting a stage selects that species in the list.
- **Area**: a schematic map of the save's region, where FullDex has one, and the save's game locations as a list of area, encounter method, encounter rate, and level range.

Each tab keeps its place when the selection changes, so you can compare species. A tab without data for the save's game, or for the current species state, isn't shown. A field the game doesn't have is left out, for example the hidden ability in Generation III and IV games. Keyboard users move between tabs as described in [Keyboard navigation](#keyboard-navigation).

`SpeciesDetailTab` lists the tabs in display order, and `MainWindowViewModel.DetailTabs` holds the tabs shown for the selected species. Info holds the Pokédex description box, followed by reference data rows. Stats holds the base stats and type effectiveness.

The tab content sits on the screen below a separator line, and scrolls when it's taller than the space left under the info card. The space above the card shares the leftover height with the tab content and keeps between 64 and 150 pixels. The sprite in it overlaps the card by 38 pixels and is drawn at the largest whole-number scale up to 3× that fits. `PixelSprite` in `src/FullDex.Desktop` chooses the scale. At heights up to 640 pixels, the sprite moves into the card instead, as described in [Small windows](#small-windows). Tabs that don't fit the panel's width, as in a small window or in Spanish, scroll sideways instead of being cut off.

The per-game reference data comes from `PkhexSpeciesGameDataProvider` in `src/FullDex.Infrastructure`. The desktop depends only on the `ISpeciesGameDataProvider` port, and each later item adds its data to that port.

### Base stats

The Stats tab shows HP, Attack, Defense, Sp. Atk, Sp. Def, and Speed as labeled segmented bars, like a game's HP bar, each with its value, and the total below them. A bar has 32 segments, and a full bar is 255, the highest base stat; any value above zero fills at least one segment. Each bar is colored by its value, the same in both themes: orange below 50, yellow below 80, green below 110, and teal from 110. `SegmentedBar` in `src/FullDex.Desktop` draws the bars, with whole-pixel segments up to 6 pixels wide. The values come from the save's game, so a Black and White save shows Generation V stats, before later games changed them. Red, Blue, and Yellow had one Special stat instead of Sp. Atk and Sp. Def, so their species show a Special bar in that place, and the total counts it once.

FireRed and LeafGreen share a game family, and so do Ruby, Sapphire, and Emerald, but their Deoxys stats differ. The save doesn't say which of those games created it, so the base stats are hidden for Deoxys in those saves rather than showing the wrong stats.

### Abilities

The Info tab lists the abilities below the Pokédex description, as label and value rows on the same box. A species with one ability shows an Ability row, and one with two shows an Abilities row with both names, for example "Static / Lightning Rod". Generation V and later games add a Hidden ability row when the species has one. Generation III and IV games had no hidden abilities, so they never show that row. The Game Boy games had no abilities at all, so Red, Blue, Yellow, Gold, Silver, and Crystal species show no ability rows.

The abilities come from the save's game, so a Gengar in a Generation V save shows Levitate, not an ability from a later game. The ability names come from PokéAPI in the app's language, with English as the fallback. While they load, each row says so, and if they can't be loaded, the rows say that instead of showing an error.

`PokeApiGameTextProvider` in `src/FullDex.Infrastructure` retrieves and caches the names. The desktop depends only on the `IGameTextProvider` port.

### Gender ratio

After the abilities, the Info tab shows the gender ratio with the male share first, for example "87.5% male, 12.5% female". A species that is always one gender shows "Male only" or "Female only", and one without gender shows "Genderless". The percentages use the app's number format. Red, Blue, and Yellow had no genders, so their species show no gender row.

### Catching and training

After the gender ratio, the Info tab shows the catch rate, the EV yield, the base experience yield, the leveling rate, and the base friendship. The EV yield lists only the stats the species gives, for example "2 Sp. Atk, 1 Sp. Def", with the same stat names as the Stats tab. The leveling rate uses the games' names: Erratic, Fast, Medium Fast, Medium Slow, Slow, and Fluctuating.

The values come from the save's game. When the games of the save's family disagree on one of them, only that row is left out. The Game Boy games had no effort values, because they used the base stats as stat experience, so their species show no EV yield row, and Red, Blue, and Yellow had no friendship, so their species show no base friendship row either.

### Breeding

The Info tab ends with the egg group, or both egg groups, for example "Monster / Grass", and the hatch time in steps. The hatch time is the species' egg cycles multiplied by the steps in one cycle in the save's generation: 256 in Generations II and III, 255 in Generation IV, and 257 from Generation V on. So Bulbasaur hatches in 5,120 steps in a Generation III save and 5,140 steps in a Generation V save. Species that can't breed show the Undiscovered group, and still show a hatch time, because some of them, such as Pichu, hatch from eggs. Red, Blue, and Yellow had no eggs, so their species show no breeding rows.

### Moves

The Moves tab has one table per learn method: Level-up, TM and HM, Egg moves, and Tutor. A method without moves isn't shown. The columns are the level or machine number, the move name, a small type badge, the category, and the power. Level-up moves keep the game's learn order, TMs come before HMs in machine order, and egg and tutor moves are sorted by name. Power shows `—` for a move without fixed power, such as a status move or Low Kick.

The moves match the save's game:

- The learnsets, machine numbers, and move types come from that game, so Pikachu learns Electro Ball only from Generation V on, Charm is a Fairy-type move only from Generation VI on, and TM24 is Thunderbolt from Generation III on, while Gold, Silver, and Crystal number their own machines, with DragonBreath as TM24.
- FireRed and LeafGreen show their own 15 tutor moves and the ultimate moves, not Emerald's longer tutor list.
- Ruby and Sapphire have no move tutors, but Emerald does, and the save doesn't say which of those games created it. A learn method that the games of the save's family disagree on is left out, so Hoenn saves have no Tutor table.
- Generation I to III games set a damaging move's category by its type, so Fire moves are special and Fighting moves are physical. Later games use each move's own category.
- Red, Blue, and Yellow number their machines TM01 to TM50 and HM01 to HM05, and have no egg moves or move tutors. Gold, Silver, and Crystal have HM01 to HM07, and only Crystal has move tutors: Flamethrower, Thunderbolt, and Ice Beam.

Move names and types come from PKHeX.Core, so the table appears at once. Power and category come from PokéAPI, using the power the save's game used: Tackle has 35 power in Generation III and IV saves and 50 in Generation V and VI saves. They load only while the Moves tab is open, a few moves at a time, and each move is downloaded at most once per machine. While they load, those columns show `…`. Moves that can't be loaded show `?`, and the status line says why.

`PkhexLearnsets` and `PokeApiMoveDataProvider` in `src/FullDex.Infrastructure` provide the data. The desktop depends only on the `ISpeciesGameDataProvider` and `IMoveDataProvider` ports.

### Evolution

The Evolution tab lists the species' family from the first stage to the last. Each stage shows the same seen or caught marker as the species list, before its name, and a screen reader announces the stage's state after its name. Each later stage is indented under the stage it evolves from, with its method in words below its name, for example "Level 16", "Use Thunder Stone", or "Trade holding Metal Coat". A branching family such as Eevee's lists every branch under its parent, in National Pokédex order, and a stage reached in two ways joins them with "or". The selected species is highlighted, and selecting another stage selects that species in the list, clearing the search and state filter when they hide it. A stage that the current Pokédex view doesn't list can't be selected. A species that doesn't evolve shows a note instead of a chain.

The family matches the save's game:

- Each generation has its own evolutions, so Eevee has no Leafeon or Glaceon in a Generation III save.
- Each species follows the form the game shows, so Alolan Meowth evolves with high friendship in Sun and Moon.
- When the save records its game, only that game's evolutions are listed, so Cosmoem evolves into Solgaleo in Sun and Ultra Sun and Lunala in Moon and Ultra Moon, and Rockruff evolves during the day in Sun and Ultra Sun and at night in Moon and Ultra Moon. Ultra Space's evolutions into regular forms, such as Marowak, are left out, because the list shows the Alolan form.
- Generation VI adds methods such as leveling up with high affection while knowing a Fairy-type move (Sylveon), with a Dark-type Pokémon in the party (Pancham), while holding the console upside down (Inkay), and while it's raining (Sliggoo).
- A method that the save's game can't perform is left out, along with the species only that method reaches. FireRed and LeafGreen have no Beauty, so Feebas doesn't evolve there, and HeartGold and SoulSilver have no Mt. Coronet, Moss Rock, or Ice Rock, so their chains leave out Magnezone, Probopass, Leafeon, and Glaceon.
- Stage names follow the list: a species shown as `?????` stays hidden in the chain.

Item and move names come from the PKHeX.Core text in the app's language, with English as the fallback. `PkhexEvolutionChains` in `src/FullDex.Infrastructure` builds the family.

### Area

The Area tab lists where the species is found in the save's game, one card per area and encounter method. Each card shows the area name, the method below it, and the level or level range on the right, for example "Lv. 3–5". When the save records its game, only that game's encounters are listed and drawn on the map. Emerald, HeartGold, and SoulSilver saves, the Generation V saves of Black, White, Black 2, and White 2, and the Nintendo 3DS saves do. The other paired games don't, so the tab shows the encounters of both games, and when only one of them has an encounter, the row names it, for example "FireRed". Red, Blue, and Yellow saves don't record their game either, but Yellow has a game family of its own, so a Yellow save lists only Yellow's encounters. Red and Blue rows name "Red" or "Blue"; Japanese Blue, whose encounters differ, isn't listed. Crystal also has a game family of its own, and Gold and Silver rows name "Gold" or "Silver". A species that can't be found in the game shows a note saying to evolve, breed, or trade for it.

The methods are walking, surfing, the Old Rod, Good Rod, and Super Rod, Rock Smash, Headbutt, swarms, honey trees, the Bug-Catching Contest, Hidden Grottoes, hordes, ambushes, the hidden Pokémon that only the DexNav finds, Generation VII wild encounters, SOS battles, the Island Scan, Ultra Wormholes, gifts and special encounters such as legendary Pokémon, and in-game trades. Generation V tables don't separate grass, caves, shaking grass, and dust clouds, so those all show as walking, and X and Y flowers and rough terrain, and Omega Ruby and Alpha Sapphire tall grass, show as walking too. An X and Y ambush is a Pokémon that drops from a tree or a cave ceiling, or leaps out of a bush, a rock, or the sky. The Friend Safari isn't listed, because its Pokémon depend on the player's friends. PokéAPI has no rates for the DexNav's hidden Pokémon, so those rows show no rate. Generation VII tables don't separate walking, surfing, and fishing, so each area has one wild encounter row, and its rate line names the method, for example "Walking 50% · Surfing 20%".

Below the method, a row shows how likely the encounter is and when, for example "20%", "Night 85%", or "Morning, Day 10% · Night 30%". Times of day with the same rate share one entry, and a rate that's the same at every time has no condition. Encounters that need a swarm, the Poké Radar, a GBA cartridge in the DS slot, the Hoenn or Sinnoh Sound on the radio, a season, a Generation V spot (dark grass, shaking grass, dust clouds, bridge shadows, or rippling water), or X and Y flowers or rough terrain follow as separate entries, for example "Poké Radar 10%". When the games of a pair, or the parts of an area, have different rates, the row shows the range, for example "5–10%". Gifts, special encounters, trades, and Hidden Grottoes have no rate. A rate that depends on the time of day or the season and applies at the computer's current time is marked, for example "Morning, Day 10% · Night 30% (now)", using the clock rules of [Catchable now](#catchable-now). Rates that don't depend on the clock, such as "20%" or "Poké Radar 10%", aren't marked. The mark follows the clock when the tab shows a species.

Red, Blue, and Yellow record no place for their gifts, one-time encounters, and in-game trades, so FullDex gives each the place the game gives it: the starters Pallet Town, the Game Corner prizes and Eevee Celadon City, the fossils Cinnabar Island, where the lab revives them, and the Magikarp salesman the Route 4 Pokémon Center. PKHeX.Core has no Yellow encounter for the Bulbasaur, Charmander, and Squirtle that Yellow gives as gifts, so a Yellow save doesn't list them.

Gold, Silver, and Crystal in-game trades list the place of the trade, and Raikou, Entei, and Gold and Silver's Suicune list Burned Tower, where the player first meets them before they roam Johto. The Qwilfish and Remoraid that a phone call brings to Routes 32 and 44 show as swarms. Headbutt trees whose rarer Pokémon depend on the player's Trainer ID aren't listed.

The rates load from PokéAPI when the Area tab opens, and `PokeApiEncounterChanceProvider` in `src/FullDex.Infrastructure` matches them to the rows by the location's game index. Until they load, or when PokéAPI can't be reached, the rows show everything else, and the status line says the rates couldn't be loaded.

Only the species' own encounters in the save's games are listed. Eggs, pre-evolutions, event distributions, the Pokéwalker, the Entree Forest, and other games such as Pokémon Colosseum are left out. Area names come from the PKHeX.Core text in the app's language. `PkhexLocations` in `src/FullDex.Infrastructure` builds the list.

#### Region map

Above the list, the Area tab shows a subway-style map of the save's region on a surface box, for the games that have one. The places where the species is found are drawn in the accent color, and the rest of the map is gray, so you can see where they are.

- Positions and connections follow the in-game town map, drawn in FullDex's own style. FullDex doesn't copy or trace the games' map artwork.
- The map has no names, like the in-game town map. The list below it names the places.
- Towns are white-ringed circles, and the other places are dots. Most places stand apart from the lines, as on the in-game map.
- A line is dotted where the in-game map draws it dotted, such as Clay Tunnel and Relic Passage in Unova and Azure Bay in Kalos, and solid elsewhere.
- Only the towns and the places with encounters are drawn. Places the in-game town map doesn't show, such as Nature Preserve and Hidden Grottos, appear only in the list.
- The map scales to the panel width and keeps its aspect ratio.

`SchematicRegionMaps` in `src/FullDex.Infrastructure` holds the layouts, and `RegionMapView` in `src/FullDex.Desktop` draws them. FireRed and LeafGreen, Ruby, Sapphire, and Emerald, Diamond and Pearl, Platinum, HeartGold and SoulSilver, Black and White, Black 2 and White 2, X and Y, Omega Ruby and Alpha Sapphire, Sun and Moon, and Ultra Sun and Ultra Moon have a map. FireRed and LeafGreen draw Kanto and the three Sevii Islands town maps as four panels of one map, with Kanto at the top left. The S.S. Anne lights up Vermilion City and Silph Co. lights up Saffron City, the seven Tanoby chambers share one dot at the end of Tanoby Ruins, and Navel Rock and Birth Island appear only in the list. Ruby, Sapphire, and Emerald share one map of Hoenn, drawn from the Ruby and Sapphire town map, so Emerald saves show it too, with the Battle Frontier as a dot south of Route 130. The underwater parts of Routes 124 and 126 light up their route, Team Magma's and Team Aqua's hideouts near Lilycove City share one dot, and Birth Island, Faraway Island, Navel Rock, Marine Cave, and Terra Cave appear only in the list. Diamond, Pearl, and Platinum share one layout of Sinnoh, with the Battle Zone in the north-east. Platinum adds Flower Paradise and Newmoon Island, and lights up Turnback Cave for Distortion World and Iron Island, Route 217, and Route 228 for the ruins of the legendary golems. The Mining Museum's fossils light up Oreburgh City, and Spear Pillar lights up Mt. Coronet. HeartGold and SoulSilver draw Johto and Kanto as one map, with Kanto to the east, joined where Route 27 passes Tohjo Falls. Places inside a town, such as Team Rocket HQ and Dragon's Den, light up their town, and Sinjoh Ruins and Embedded Tower appear only in the list. Black and White leave Liberty Garden off the map, because their town map has no square for it, and draw N's Castle on the Pokémon League stop. X and Y draw Kalos from the lower-screen town map, with its routes meeting at Lumiose City. Azure Bay is dotted, as on the town map, Tower of Mastery lights up Shalour City, Team Flare Secret HQ lights up Lumiose City, and Unknown Dungeon lights up Pokémon Village. Omega Ruby and Alpha Sapphire draw Hoenn from their own lower-screen town map, with the Pokémon League as its own stop north of Ever Grande City. Places without a square on that map light up the route or town they're entered from: Desert Ruins Route 111, Ancient Tomb and Scorched Slab Route 120, Island Cave Route 105, Sealed Chamber Route 134, Team Magma Hideout Jagged Pass, and Team Aqua Hideout Lilycove City. The Mirage spots, which move from day to day or are reached only by soaring, appear only in the list. Sun and Moon draw Alola from the whole-region town map, with the four islands where the town map has them and Aether Paradise between them. That town map is artwork with no route lines or squares, so the lines follow its roads and are all solid. Poké Pelago appears only in the list. Ultra Sun and Ultra Moon share that layout and add Mahalo Trail from Iki Town, Sandy Cave as a dot off Big Wave Beach, and Dividing Peak Tunnel between Routes 7 and 8. The Trainers' School lights up Route 1 and Team Rocket's Castle lights up Aether Paradise, and the altars of Poni Island, which have no encounters there, are left out. Ultra Space and the worlds beyond the Ultra Wormholes appear only in the list. Gold, Silver, and Crystal share the positions of the HeartGold and SoulSilver map, with their own location numbers and without the places only the remakes have, such as the Safari Zone and Routes 47 and 48. Their town map dots Routes 40, 41, 20, and 21, and gives Dragon's Den a dot of its own above Blackthorn City and the Power Plant a dot on Route 10. Red, Blue, and Yellow share the Kanto panel of the FireRed and LeafGreen map, without the Sevii Islands, because they have the same towns, places, and connections; the Magikarp salesman in the Route 4 Pokémon Center lights up Route 4. The [roadmap](roadmap.md#region-maps) tracks the other games, and the region-maps skill in [.claude/skills/region-maps](../.claude/skills/region-maps/SKILL.md) describes how to draw one.

### Type effectiveness

Below the base stats, the Stats tab shows the damage the species takes from each attacking type, grouped by multiplier: ×4, ×2, ×½, ×¼, and ×0. Each group lists its types as type badges, and types that deal regular damage aren't listed. A screen reader announces each group as the multiplier in words followed by the types, for example "Quarter damage: Grass".

The species' types and the type chart come from the save's generation. Red, Blue, and Yellow use the Generation I chart, which has no Steel or Dark types; in it Bug and Poison are super effective against each other, Ghost has no effect on Psychic, and Ice deals regular damage to Fire. Gold, Silver, and Crystal and the Game Boy Advance and Nintendo DS games use the Generation II to V chart, so there's no Fairy type, and Steel resists Ghost and Dark. The Generation VI games use the Generation VI chart, which adds the Fairy type and drops Steel's resistance to Ghost and Dark; Generation VII keeps it. The chart covers types only, not abilities such as Levitate. `TypeChart` in `src/FullDex.Domain` holds the chart.

## Redesign

This section records the approved redesign, so that the [interface redesign](roadmap.md#interface-redesign) items can be built one at a time without re-deciding it. The players' feedback that shaped it: the app should feel modern and have personality, keep a clear sense of being a Pokédex, run well on low-end PCs, and look like neither a stock Android app, a built-in Windows app, nor a generic AI-generated page.

The mockup is `design-references/mockups/redesign-01.html`. Like the rest of `design-references/`, it isn't committed, so this section is the record. The mockup's species, moves, places, and rates are illustrative.

### Principles

- **Less, until it still reads.** Each part of the interface keeps only what it needs to be recognized at its size. When a design doesn't work, remove something before adding something, such as an outline, a decoration, or detail inside a shape. Marks such as the app icon and the caught marker are simple enough to draw from memory.
- **The pixel art is the star.** Sprites are always PokéSprite pixel art, never 3D models or official artwork, scaled by whole numbers (1× in rows, 2× in grid tiles and compact cards, 3× in the detail panel) with nearest-neighbor filtering.
- **A device, not a document.** A red shell surrounds the screens: the window background, the top bar, and the gaps between panels. Content sits on calm, flat screen surfaces.
- **Diagonals instead of round shapes everywhere.** The title tab, the navigation and segmented buttons, the selected row, the type badges, the tab marker, and the grid tiles' cut corner share one slant. Corners elsewhere are square or slightly rounded, as listed in [Corners](#corners).
- **No gradients anywhere.** Every surface is a flat color.
- **Few shadows.** A slight shadow marks only what's raised above the screen: the detail card, the active navigation button, the selected grid tile, the Open save file button, and menus. List rows have none, which also keeps scrolling cheap.
- **Pixel details, used sparingly.** The seen and caught markers, the "NEW" star, and icons made of straight lines (list view, grid view, settings, more actions) are drawn on a pixel grid with square ends. An icon with curves or diagonals that would show pixel steps, such as the search magnifier, is a smooth vector icon instead. Completion, rewards, and base stats use segmented bars, like a game's HP bar.
- **The platform's default font**, with no display font. Chakra Petch and Oxanium were tried for numbers and headings; the system font fit the design better.

### Corners

Choose a part's corners by what it is, not by how it looks on its own:

| Corners | Use for | Examples |
| --- | --- | --- |
| Slanted or cut | The parts that give FullDex its look. | Title tab, navigation, segmented buttons, type badges, Pokédex rows, grid tiles, the selected row's accent block. |
| Square | Rows with a background or dividers that fill a list, table, or menu from edge to edge. | Collection rows, menu items, evolution stages. |
| 8 pixels | Large surfaces. | Screens, the detail card, the Pokédex description, map boxes, menus, save cards. |
| 6 pixels | Controls and small boxes. | Buttons, the search box, drop-downs, filter chips, messages, the places in the Area tab. |
| 2 to 4 pixels | Small parts, usually inside another box. | Buttons in messages and menus, shortcut hints, gain badges, a filter chip's remove button. |

- **The Planner's goals and places and the help topics have 6-pixel corners**, although they're lists. They work as navigation, and a row has a background only while it's selected or under the pointer, so it reads as a button.
- **A part that fills a rounded box fits inside its outline**, so its radius is smaller by the outline's width: a filter chip's drop-down has 5 pixels inside the chip's 6.
- **The focus ring follows a slanted end, a cut corner, and the Collection's square rows.** Other controls use the shared ring, which has 4-pixel corners.

### Colors and themes

The settings menu offers System, Light, and Dark, and System, which follows the operating system, is the default. Every color is a named token with a light and a dark value, defined once in the theme, so views use `DynamicResource` and switch while the app runs. Text meets a 4.5:1 contrast ratio on its surface, and white text meets it on the red accent and on every type badge. Only pictures are faded with opacity: text that should stand back, such as the name of a species not seen, uses Text 3 instead, so it stays readable.

| Token | Light | Dark | Use |
| --- | --- | --- | --- |
| Shell | `#D7363E` | `#B22B33` | Window background, top bar, gaps between panels. |
| Screen | `#EBE8E3` | `#1F2228` | Panel backgrounds. |
| Surface | `#FFFFFF` | `#2B2F36` | Cards, inputs, menus, map boxes. |
| Row | `#F7F5F2` | `#272A31` | List rows and grid tiles. |
| Hover | `#FBEEEE` | `#322B30` | Hover background. |
| Line | `#DDD8D1` | `#373C44` | Separators and input borders. |
| Track | `#D3CEC6` | `#3E434C` | Empty segments, map lines, places without species. |
| Text | `#1D1F24` | `#ECEDEF` | Main text. |
| Text 2 | `#55585F` | `#B0B4BB` | Secondary text. |
| Text 3 | `#64686F` | `#9499A1` | Labels, hints, placeholders, markers. |
| Ink | `#1B1C20` | `#0E0F12` | Title tab, selected row, active buttons. |
| Accent | `#D7363E` | `#D4373F` | Selected row's number area, tab marker, primary button, map places with 2 to 4 species. |
| Gold | `#8F6200` | `#E2B04A` | Progress and status only: the "NEW" tag, reward bars. |
| Focus | `#1D1F24` | `#FFFFFF` | Keyboard focus ring. |

Until the redesign's other items replace the current layout, a few tokens serve parts that the table doesn't cover. Each has a light and a dark value too:

| Token | Light | Dark | Use |
| --- | --- | --- | --- |
| Shell button, Shell button hover | `#33000000`, `#52000000` | `#33000000`, `#52000000` | The save and settings buttons on the shell, which darken it, and the empty segments of the progress bar. |
| On shell seen | `#B3FFFFFF` | `#B3FFFFFF` | The seen segments of the progress bar. |
| On accent | `#FFFFFF` | `#FFFFFF` | Text and icons on the shell, the accent, ink, and type badges. |
| On ink muted | `#B0B4BB` | `#B0B4BB` | Dimmed text on ink. |
| On ink gold | `#F3C44E` | `#F3C44E` | The "NEW" tag on the selected row, and the caught segments of the progress bar. |
| On gold | `#FFFFFF` | `#1B1C20` | Text on gold, such as the gain badges. |
| Map few, Map many | `#EDB0B3`, `#8C141B` | `#73343A`, `#FF8F95` | Map places with one, and with five or more, species. |
| Scrim | `#CC000000` | `#D9000000` | The overlay while a file is dragged over the window. |

The raised shadow, `PokedexRaisedShadow`, is a theme resource too, stronger in the dark theme. The detail card and the error banner use it. `PokedexRaisedEffect` is the same shadow as a `DropShadowEffect`, for the selected grid tile, whose cut corner a `BoxShadow` can't follow.

The type badges, the stat bar colors, and the caught marker's pixel ball are the same in both themes. The desktop tests check that the light and dark themes define the same tokens and that the window, the screens' views, and the theme's styles use colors only through `DynamicResource`.

Type badges keep one color per type with white text, darkened so it meets 4.5:1: Grass `#357A32`, Poison `#8E44AD`, Fire `#B84A20`, Flying `#5867B5`, Water `#3471C9`, Bug `#5F7415`, Normal `#6B6B58`, Ground `#876527`, Electric `#8F6D00`, Psychic `#B83D6B`, Fighting `#A0261F`, Rock `#7A6A3A`, Ghost `#5A4680`, Steel `#64647E`, Ice `#2A7E7E`, Dragon `#5A2AD0`, Dark `#5A4636`, and Fairy `#A84872`. Rock is grayer than Ground, so the two stay apart.

### Shell and navigation

- The top bar holds, from left to right: the "FullDex" title on a black tab with a slanted edge, the navigation, the progress readout, the save button, and the settings button. See [Top bar](#top-bar) for what's built.
- The navigation lists only the screens that exist: Pokédex, Planner, and [Collection](#collection-screen). Saves is added with the [collection model](roadmap.md#collection-model) item that builds it.
- The progress readout shows the caught count with the caught marker, the seen count with a seen marker, a segmented bar with caught and seen segments, and the completion percentage of the current Pokédex view.
- The save button shows the loaded save: the trainer name, and below it the game and trainer ID. Its menu shows the save's path, the game choice for saves that don't record their game (see [Choosing the game](#choosing-the-game)), the recent saves, and **Open another save…**.
- The settings button opens a menu with the theme, the two spoiler options as switches with a one-line explanation each, and **About FullDex and credits**, which lists the [third-party credits](legal-and-data.md#third-party-credits).

### Pokédex screen

- **Detail panel** on the left: the sprite at 3× overlaps the top edge of a raised card, with nothing drawn behind it. The card holds the number, the name, the category, the type badges, and a three-column row of height, weight, and state. The tabs below it are underlined, with a slanted accent marker under the open tab.
- **Stats tab:** each base stat as a segmented bar, colored by value, with a full bar at 255.
- **Moves tab:** one table per learn method, with the level or machine number, the move, a small type badge, the category, and the power.
- **Area tab:** a small region map with the species' places in the accent color, then one card per place with the method, the rate, the game when only one of the pair has it, and the level range on the right.
- **List** on the right, with a toolbar on top: the Pokédex view drop-down (for example National or Kanto), the search box, the All, Caught, Seen, and Not seen buttons, a **+ Filter** button that adds type, generation, move, and ability filters as removable chips, the Sort drop-down after the chips, the list and grid view switch, and a **⋯** menu with **Export missing species…**. See [List tools](#list-tools).
- **Rows** keep the angled shape: sprite, marker, number, name, and the type badges of species whose data is shown. Species not seen are dimmed: their number and name use Text 3, and their sprite is faded. The selected row is black, with its sprite, marker, and number on an accent block that ends in a slant, and no shadow.
- **Markers:** a pixel ball for caught, a filled dot for seen, and a ring for not seen, so they differ by shape, not only by color. The caught ball is split corner to corner like the app icon, red at the top left and white at the bottom right, with no band or button, so it reads as FullDex's own mark rather than a Poké Ball.
- **Grid view:** tiles with a cut corner, the sprite at 2×, the number, and the name, with the marker in the top-left corner. The selected tile is black with an accent bar at the bottom. See [Grid view](#grid-view) for what's built.
- **"NEW"** is gold text with a pixel star after the name, not a badge, so it can't be mistaken for a type. It keeps its current meaning: caught since the save was opened.
- Species not seen stay hidden as `?????` with no sprite. Silhouettes were tried and left out, because the list looks cleaner without them.
- A status line at the bottom of the list replaces the bottom bar, for example "Reloaded the save after it changed · 2 newly caught", with "Watching the save for changes" on the right.

### Planner screen

See [Planner](#planner) for what's built.

- The left column lists the goals in three groups, each with its count: **Where to catch** (Catchable now, Missing by place), **How to get them** (Ready to evolve, Obtainable in this save, From other games or events), and **Rewards** (each diploma and Shiny Charm of the save's game, with a segmented progress bar). They replace the Goal drop-down; Every species isn't a goal, because that's the Pokédex screen.
- Catchable now and Missing by place show the region map, the list of places with their counts, and the species of the chosen place. The other goals show one full-width list. Each species has a line below its name, as the goals have today.
- Selecting a species opens it in the Pokédex screen.
- When the options hide missing species, the note above the list counts them, as today, and adds a button that shows them. A player who never turned on "Show all species data" sees that note instead of placed species, which is intended.

### Welcome screen

When no save is open, the top bar shows only the title and the settings button, and the screen shows the app icon, "Open a save to see your Pokédex", an **Open save file…** button, and the hint to drop one or more saves anywhere in the window. Below it, the saves on the computer show as cards with a cartridge-shaped label for the platform (GB, GBC, GBA, NDS, or 3DS), the game, the file name, the emulator, and when the save was last written. While a file is dragged over the window, a dark overlay with a dashed frame says "Drop the save file to open it", or "Drop the save files to add them to my games" for several files.

Below the hint, **Where is my save file?** opens a card in place that says what a save file is, where emulators keep it, how to find a Nintendo 3DS save, and that FullDex never changes it. It's closed at first, so the screen stays short for players who know. The texts name an emulator only where its steps differ, and they don't assume that the player knows words such as ROM or save state.

This is built. The cards list the recent saves first, with "Opened recently" in place of the emulator, then the found saves (see [Finding saves on first launch](#finding-saves-on-first-launch)). A save that doesn't record its game shows both games of its family, for example "FireRed or LeafGreen". The cards wrap, three to a row at the default window size, and the screen scrolls when they don't fit. The overlay covers the whole window, top bar included, and doesn't take the pointer, so the drag keeps reaching the window below it; `MainWindow` shows it on DragEnter and DragOver when the drag carries a file, and hides it on DragLeave and Drop.

### Messages

Notes and errors share one style: a surface with a thin outline on all sides, the `message` class in the theme with `error` added for an error. Don't mark a message with a thick colored edge on one side: it looks generic next to the rest of the app, and in gold it makes plain information look like a warning.

- **Notes** (Line outline), such as the count of hidden species above a list, or a new version of FullDex.
- **Context** (no box): the Planner's clock note, such as "Now: Winter, by the computer's clock.", is a plain line in Text 2, the `clockNote` class. While encounter rates load, the same line counts them, for example "Loading encounter rates: 12 of 80 species." Values that are still loading show `…`.
- **Empty lists**: when a Planner goal lists no species, a centered card says why. When the options hide species, the card has the button that shows them, and the note above the list is hidden, so the screen doesn't say the same thing twice.
- **Errors** (accent outline) with a pixel "!" icon, the problem, what to do, and a **Try again** button where one helps. A file that can't be opened shows as a banner below the top bar, on every screen. See [Files that can't be opened](#files-that-cant-be-opened).

There are no status lights in the top bar: they could only be explained in a tooltip. Whether FullDex is watching the save or offline appears in the status line.

#### Files that can't be opened

The banner names the file and what's wrong in its title, says what to do below it, and offers **Choose another file**, **Where is my save file?**, which opens the [help](#help) on that topic, and **Dismiss**. While a save is open, it says that the save stays shown. It hides when a save opens.

- A file that isn't a save is named for what its extension says it is: a game, an emulator's save state, or a compressed file. Each has its own next step. `WrongFileKinds` guesses the kind only after the file failed to read, because the name is never evidence of the format.
- **Report a problem** shows only when the file might be a save, because the other cases aren't a fault in FullDex.
- A file larger than the largest save is refused before it's read, because a Nintendo 3DS game can be larger than memory holds.
- A save that's missing uses the status line instead, because it may only be on a drive that isn't connected.

### Small windows

At widths up to 1,000 pixels, the top bar hides the "caught" and "seen" labels, the progress bar, and the save button's second line; the detail panel narrows to 310 pixels; the state buttons become a drop-down; the rows hide their type badges; and the Planner puts the map above the place list and the species list. At heights up to 640 pixels, the sprite moves into the card at 2×, beside the number, name, and category, with the type badges on a full-width row below. At the 760 × 520 minimum, the toolbar takes two rows and the tab content keeps about 190 pixels.

This is built. `MainWindow` adds the `compact` class to the window at widths up to 1,000 pixels and the `short` class at heights up to 640 pixels, and the theme's `Window.compact` and `Window.short` styles apply the layout:

- The detail panel and the species list switch columns by class, as the Planner's panels do: the Pokédex grid has an `Auto` column for the 310-pixel panel and the two shared columns for the wide layout.
- The state drop-down binds the same filter as the state buttons, and only one of them is shown. The rows leave out their type badges in the Pokédex list only; the Planner's full-width list keeps them, because it has the room.
- In a short window, the card's name is smaller, so it fits beside the 2× sprite in the 310-pixel panel. A row definition can't be styled, so `MainWindow` has `PokedexView` narrow the detail panel's sprite row to a 14-pixel gap above the card.

At 760 × 520, the tab content keeps about 180 pixels.

The card's number line is the tightest part of a short window: the number and the marker share it beside the sprite. Check anything added to it at 760 × 520.

### Interface size

The settings menu offers an interface size of 100%, 125%, or 150%, for players who find the text small. It enlarges everything in the window, not only the text, so rows, columns, and sprites keep their proportions. There's no separate accessibility mode: the size is an ordinary setting that anyone can use, and the regular themes meet the contrast that text needs.

- `MainWindow` scales its content with a `LayoutTransformControl`. Menus and drop-downs open outside that content, so a style in the theme sets `InheritsTransform` on every `Popup`. A menu takes the scale its button has at the moment it opens, so a button that opens one must not shrink while it's pressed, as the Fluent theme's buttons do; the same part of the theme turns that off.
- A larger interface leaves less room for the layout. The `compact` and `short` classes count the content's own pixels, so at 150% a window 1,500 pixels wide is compact.
- The layout never gets less than its 760 × 520 minimum. When the window is too small for the chosen size, it shows the largest size that fits, and a note below the choice says so. 125% needs a window of 950 × 650, and 150% needs 1140 × 780. The chosen size stays saved, and applies as soon as the window has room.
- At 125% and 150%, sprites aren't at a whole-number scale, so some of their pixels are wider than others, as they are with the same display scaling in the operating system.
- Two shapes that together form one, such as a row and its slanted end, can meet inside a pixel and show a gap. Let one reach a pixel under the other, as `SlantedEdge` does.

### Keyboard

The focus ring is a 2-pixel outline in the Focus token, 2 pixels outside the control, and follows the slant of slanted controls. The rows, tiles, evolution stages, goals, places, and menu items can all take focus. The grid view's arrow keys are recorded in [Keyboard navigation](#keyboard-navigation). The navigation's shortcuts, Ctrl+1 for the Pokédex, Ctrl+2 for the Planner, and Ctrl+3 for the Collection, are recorded there too.

The ring shows only when focus moves with the keyboard. Code that moves focus for the user, such as opening a species in the Pokédex screen, passes `NavigationMethod.Tab` after a key and `NavigationMethod.Pointer` after a click or tap, so a click never leaves a ring behind.

### App icon

The app icon is a red rounded square split corner to corner: the top-left half is black and the bottom-right half is red. A white screen sits inside an even border, and a black bar runs from the left edge into the screen and stops at the diagonal. It reads three ways at once: the app's screen inside the red shell, the letters FD (the border's top and left sides and the bar make the F, the screen makes the D), and a bar filling up to the diagonal, like a Pokédex being completed.

- The icon is drawn on a 64-unit grid. The body runs from 4 to 60 with a corner radius of 14, the border is 12 units, the screen runs from 16 to 48 with a corner radius of 4, and the bar runs from 24 to 36, a little above the middle like the middle stroke of an F. Everything above the line from the bottom-left corner to the top-right corner is black, including the bar's end.
- It uses three colors, the same in both themes: Shell `#D7363E`, Ink `#1B1C20`, and white `#FFFFFF`. Don't add an outline: the red body is the edge on light and dark backgrounds. On a dark title bar or taskbar the black half nearly disappears, so the icon reads as a red L-shape around the white screen. That's accepted: an outline that keeps the black half visible made the icon busier, and was dropped for a simpler mark.
- The 16, 24, and 32 pixel sizes are pixel art with one sample per pixel, so the border, screen, and bar land on whole pixels: a 3-pixel border at 16, 5 at 24, and 6 at 32. At 24 pixels the body fills 22 pixels with 1 pixel of margin, because the 64-unit grid doesn't scale to 24 by a whole number. The larger sizes are smoothed.
- Keep it simple enough to draw from memory. Don't add detail inside the screen, and don't soften or shrink the slanted diagonal: it's what makes the icon FullDex's.
- The welcome screen draws the icon from the SVG master's shapes as `Path` shapes in `WelcomeView.axaml`, at 80 pixels, so it stays sharp at any display scale. Change it there too when the icon changes.
- In a lockup, "FullDex" sits to the right of the icon in the platform sans-serif at medium weight.
- The files are in [`src/FullDex.Desktop/Assets/Icon`](../src/FullDex.Desktop/Assets/Icon): `FullDex.svg`, the vector master, `FullDex.ico` for Windows, with 16, 24, 32, 48, 64, and 256 pixels, and a PNG of each size from 16 to 1024 pixels for other uses. The window and the Windows executable use `FullDex.ico`. To change the icon, change `IconShape` in [`tools/FullDex.IconTools`](../tools/FullDex.IconTools/Program.cs) and run `dotnet run --project tools/FullDex.IconTools -- src/FullDex.Desktop/Assets/Icon`, which rewrites every file.

### Rendering in Avalonia

- A shadow that follows a rectangle is a `BoxShadow` on a `Border`, which is cheap. A shadow that follows a slanted shape needs an effect, so use one only on single elements, never on every row.
- Slanted shapes are `Path` or clipped geometry, and the slanted buttons are a `SkewTransform` with the text skewed back.
- Menus and drop-downs open in Avalonia's popup layer, so a panel can't clip them.
- A `Path` with `Stretch="Fill"` asks for all the height it's offered. That's safe where the height is fixed, as in the species rows, but in a bar whose height comes from its content, such as the top bar, it makes the bar as tall as the window. Draw such a shape with a control that asks for no height and fills whatever the layout gives it, like `SlantedEdge` in `src/FullDex.Desktop`.
- Keep the species list and the grid virtualized. Avalonia 12.2 has no virtualizing grid or wrap panel, so the grid subclasses `VirtualizingPanel`. A new container goes through the item container generator in this order: `CreateContainer`, `PrepareItemContainer`, `AddInternalChild`, then `ItemContainerPrepared`. Keep the container that is the list's `KeyboardNavigation.GetTabOnceActiveElement` when it scrolls out of view, or Tab loses its place in the list.
- A style can set `Grid.Row`, `Grid.Column`, and their spans, so one grid can switch layouts by class, as the Planner's `Window.compact` and `fullWidth` styles do. A value set in the markup wins over the style, so leave those properties out of the markup of an element that a style moves. The same goes for `IsVisible`: leave it out of the markup of an element that a class style hides.
- Several list boxes can bind `SelectedItem` to one property, as the Planner's goal groups do. The lists that don't hold the chosen item send `null` back, so the property's setter must ignore `null`.
- Bind a screen inside `MainWindow` to `MainWindowViewModel` with a prefix, such as `{Binding Help.Topics}`. A `DataContext` set on the screen's element arrives after its content first binds to the inherited one, so each compiled binding logs a cast error at startup.
- A `RadioButton` that's checked already raises `Click` but changes nothing it's bound to. Handle `Click` where choosing the current option must still do something, as the navigation does to close the help.
- A `Button` has no `BoxShadow` property. Set the shadow on its template's content presenter, `/template/ ContentPresenter#PART_ContentPresenter`, as `Button.primary` does.
- A drag that moves from one control to another raises DragLeave on the first and DragEnter, not DragOver, on the next. An overlay shown while a file is dragged, like `DropOverlay`, must be shown on DragEnter as well as DragOver, or it flickers, and must set `IsHitTestVisible="False"`, so the drag keeps reaching the window below it.
- A `RowDefinition` or `ColumnDefinition` isn't a styled element, so a style can't change its size. To change a row's size by class, set it from code, as `PokedexView.ShowSpriteRow` does for the detail panel's sprite row in a short window. To swap panels between columns, give the grid every column both layouts need and move the panels with `Grid.Column` styles, as the Pokédex screen's `Auto,5*,7*` grid does.
- A `ListBox` disables horizontal scrolling by default, so a horizontal row of items that doesn't fit is cut off. Set `ScrollViewer.HorizontalScrollBarVisibility` to `Auto` where the items can outgrow the panel, as the detail tabs do, and check such rows in Spanish at the narrowest width.
- The adorner layer clips a focus ring to the bounds of the control it adorns, so a ring drawn outside the control with a negative margin shows only the parts inside it, such as the slanted end of a species row's ring. Set `AdornerLayer.IsClipEnabled="False"` on the root of such a `FocusAdornerTemplate`, as the species rows and grid tiles do.
- Until a user control is first shown, its content isn't in the window's visual tree, and a control outside the tree reports `IsEffectivelyVisible` as true. To find out whether a screen is showing, ask the screen, not a control inside it, as `PokedexView.FocusSearchBox` does. Otherwise a screen that was never opened can take a shortcut such as Ctrl+F.

## Where things live

- `src/FullDex.Desktop` has a folder per feature, all in the `FullDex.Desktop` namespace:
  - `Saves`: finding, opening, and watching saves, and the welcome screen.
  - `Species`: what the screens share about a species, such as its row, sprite, search, and data templates.
  - `Pokedex`: the Pokédex screen, with the detail tabs in `Pokedex/Details`.
  - `Planner` and `Collection`: those screens and their rules.
  - `Help`: the help screen and its topics.
  - `Controls`: drawing and focus helpers that know nothing about one screen.
  - The project's root has startup, the window and its view model, updates, and error handling.
- Colors, brushes, and control styles: [`src/FullDex.Desktop/Themes/PokedexTheme.axaml`](../src/FullDex.Desktop/Themes/PokedexTheme.axaml). Add a new color as a token with a value in both the `Light` and the `Dark` theme dictionary, and use it with `DynamicResource`, never `StaticResource` or a literal color. A color drawn in code, as `RegionMapView` does, is looked up on each render and redrawn when `ActualThemeVariant` changes. `ThemeBrushConverter` looks a brush up once, so use it only for colors that are the same in both themes, such as the type badges. An Avalonia type selector matches only that exact type, so `Panel.barGroup` doesn't style a `StackPanel` or a `CheckBox` with that class. Use `:is(Control).barGroup` for a class shared by different controls.
- A flyout's content sits in the logical tree under the button that opens it, so a descendant style such as `Border.bar TextBlock` reaches the text of the top bar's menus too. Put menu styles, such as `FlyoutPresenter.menu TextBlock`, later in the theme than the bar's styles, so they win.
- A menu's `TextBlock` style also overrides the color that a list item passes to its label through its content presenter. Give the labels of segmented buttons their own `TextBlock` color rules, including one for the selected button, as `ListBox.segmented ListBoxItem:selected TextBlock` does.
- `WrapPanel` has `ItemsAlignment="End"`, which right-aligns each wrapped row, as the top bar's groups are, and `ItemSpacing` and `LineSpacing`, which space the items without a margin on each one.
- A theme value that isn't a brush, such as a shadow, can be a token too: `PokedexRaisedShadow` is a `BoxShadows` resource in both theme dictionaries, applied with `{DynamicResource PokedexRaisedShadow}`, and `PokedexRaisedEffect` is a `DropShadowEffect`. The token test counts them like brushes, so define them in both the `Light` and the `Dark` dictionary.
- Pixel icons and markers are `Path` shapes drawn on a small grid, one unit per pixel, in a `Canvas` of the grid's size inside a `Viewbox` with `Stretch="Fill"` and a size that's a whole multiple of the grid, such as 20 × 20 for a 10-pixel grid. The whole-number scale keeps their edges square.
- Layout: [`MainWindow.axaml`](../src/FullDex.Desktop/MainWindow.axaml) has the top bar, the banners, and the drop overlay. Each screen is a user control with its own handlers: [`WelcomeView`](../src/FullDex.Desktop/Saves/WelcomeView.axaml), [`PokedexView`](../src/FullDex.Desktop/Pokedex/PokedexView.axaml), [`PlannerView`](../src/FullDex.Desktop/Planner/PlannerView.axaml), and [`CollectionView`](../src/FullDex.Desktop/Collection/CollectionView.axaml). They bind to `MainWindowViewModel`, and raise events for what the window does, such as opening a save or another screen. Data templates that more than one screen uses are in [`SpeciesTemplates.axaml`](../src/FullDex.Desktop/Species/SpeciesTemplates.axaml). The detail column needs about 400 pixels of height with the sprite above the card, more than a 520-pixel window leaves once the top bar takes its share, so short windows move the sprite into the card, and the content area clips instead of painting over the top bar. Anything that makes the top bar or the card taller leaves less room for the tab content, so check the window at its 760 × 520 minimum after changing it.
- Presentation state: `MainWindowViewModel`, `PokedexFiltersViewModel`, `PlannerViewModel`, `CollectionViewModel`, `SpeciesStateViewModel`, and `SpeciesInfoViewModel` in `src/FullDex.Desktop`.
- Detail tab state: `MainWindowViewModel` decides which tabs the selected species has and builds the Stats, Evolution, and Area content. A tab that loads its own data has its own view model: `InfoTabViewModel` holds the Info tab's reference data rows and loads the ability names, and `MovesTabViewModel` loads move power and categories while the Moves tab is open. Give a new tab its own view model when it downloads or caches data.
- Height and weight formatting: `SpeciesMeasurements` in `src/FullDex.Desktop`.
- Search, filter, and sort rules: `SpeciesSearch` in `src/FullDex.Desktop`. Ready evolutions: `ReadyEvolutions` there too. Pokédex rewards: `PokedexRewards` in `src/FullDex.Domain`.

## Reference screenshots

Reference captures of the game live in `design-references/`, which is excluded by `.gitignore`. They are copyrighted game content, so never commit them, attach them to issues, or copy assets from them. Draw shapes and colors in XAML instead.

The current set in `design-references/bw2/` covers the Unova and National lists, the Info screen for caught and seen-only species, the Area and Forms screens, and the search flow. The captures are about 2.55× scale with uneven cropping, so measurements taken from them are approximate. Recapture a screen at an exact integer scale when precise spacing matters.

The [redesign](#redesign) drew on these folders, organized by source:

- `sv/`, `ss/`, `home/`, and `go/`: the Pokédex, map, bag, and box screens of Scarlet and Violet, Sword and Shield, Pokémon HOME, and Pokémon GO.
- `apps/`: other apps whose feel the redesign aims for, such as Spotify.
- `mockups/`: the redesign's HTML mockup.

For animation work, record one short video per animation and name it after what it shows, for example `anim-list-scroll.mp4`.
