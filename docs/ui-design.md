# UI design

This page records the design direction for the FullDex desktop interface, so that work can continue across sessions without re-deciding it. Track planned work in the [roadmap](roadmap.md#pokédex-style-interface).

## Direction

The interface takes its overall look from the Pokédex in Pokémon Black 2 and White 2 and adapts it to a modern, resizable desktop app. It doesn't copy the game's screens.

Keep from the game:

- A red grid background, black bars with a yellow edge, and a short yellow accent before the title.
- Angled black list rows with a framed sprite, a seen/caught marker, the zero-padded number, and the name.
- A brown and gold highlight on the selected row.
- A large sprite of the selected species on a grey band, with a light info card.
- The Info screen's card for caught species: category, type badges, height, and weight, with the Pokédex description in a black box below.

Adapt for the desktop:

- Use a side-by-side layout instead of two stacked DS screens, with no fixed aspect ratio.
- Put the seen and caught counts, completion, options, and file selection in the top bar. Put the search box, state filters, and status messages in the bottom bar.
- Use the platform's default sans-serif font everywhere. Don't use a pixel font.
- Support mouse hover and keyboard navigation in the list.
- Show the number, name, sprite, and seen/caught state for every species, and the Pokédex entry for caught species. Don't show footprints, cries, forms, or area maps.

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
| Only caught species show their Pokédex entry. Other species show `????? Pokémon` and `?` placeholders for height and weight, with no types or description. | Matches the game, where an entry is registered when you catch the species. |
| Pokédex entries come from PokéAPI at runtime and aren't committed. | Descriptions are game text. See [Species info](#species-info). |
| Height and weight use feet, inches, and pounds where the region doesn't use the metric system, and meters and kilograms elsewhere. | Matches the English games in the United States and reads naturally in other regions. |
| Each type badge has its own color, darkened so white text stays readable. | Type colors are a quick visual cue. They're drawn in XAML, not copied from the game. |
| Animations come last. | The structure and palette matter more than motion. |

## Regional Pokédex

When the save's game is known, the top bar shows a National and region selector, for example National and Unova. National is selected after each load.

- The parser maps each save family to its regional Pokédex: FireRed and LeafGreen to Kanto, Ruby, Sapphire, and Emerald to Hoenn, Diamond and Pearl to original Sinnoh, Platinum to extended Sinnoh, HeartGold and SoulSilver to updated Johto, Black and White to original Unova, and Black 2 and White 2 to updated Unova.
- The regional view lists only that region's species, in regional order, with regional numbers. Unova numbering starts at 000 (Victini), as in the games.
- The seen and caught counts and completion in the top bar follow the selected view.
- Searching by number matches the number shown in the current view.
- While the numbering loads, the status bar says so. If it can't be loaded, the selector returns to National and the status bar explains why.

`PokeApiRegionalPokedexProvider` in `src/FullDex.Infrastructure` retrieves and caches the numbering. The desktop depends only on the `IRegionalPokedexProvider` port.

## Species info

When a caught species is selected, the info card shows its category, types, height, and weight, and the box below the card shows its Pokédex description.

- The entry matches the save's game. Types come from that game's generation, so Clefairy is Normal in Black 2, not Fairy. The description comes from that game, or from the first game of the pair when the save doesn't say which one it is, for example Ruby for Ruby, Sapphire, and Emerald saves.
- The category and description use the app's language, and fall back to English when PokéAPI has no text in that language.
- The entry downloads after the selection stays on a species for a moment, so moving through the list with the keyboard doesn't send a request per row. While it loads, the description box says so. If it can't be loaded, the card shows placeholders and the box explains why.

`PokeApiSpeciesDetailsProvider` in `src/FullDex.Infrastructure` retrieves and caches the entries. The desktop depends only on the `ISpeciesDetailsProvider` port.

## Where things live

- Colors, brushes, and control styles: [`src/FullDex.Desktop/Themes/PokedexTheme.axaml`](../src/FullDex.Desktop/Themes/PokedexTheme.axaml). Add new colors here as named resources instead of hard-coding them in views.
- Layout: [`src/FullDex.Desktop/MainWindow.axaml`](../src/FullDex.Desktop/MainWindow.axaml).
- Presentation state: `MainWindowViewModel`, `SpeciesStateViewModel`, and `SpeciesInfoViewModel` in `src/FullDex.Desktop`.
- Height and weight formatting: `SpeciesMeasurements` in `src/FullDex.Desktop`.
- Search and filter rules: `SpeciesSearch` in `src/FullDex.Desktop`.

## Reference screenshots

Reference captures of the game live in `design-references/`, which is excluded by `.gitignore`. They are copyrighted game content, so never commit them, attach them to issues, or copy assets from them. Draw shapes and colors in XAML instead.

The current set in `design-references/bw2/` covers the Unova and National lists, the Info screen for caught and seen-only species, the Area and Forms screens, and the search flow. The captures are about 2.55× scale with uneven cropping, so measurements taken from them are approximate. Recapture a screen at an exact integer scale when precise spacing matters.

For animation work, record one short video per animation and name it after what it shows, for example `anim-list-scroll.mp4`.
