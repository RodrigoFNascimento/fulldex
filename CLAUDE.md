# CLAUDE.md

All project instructions are shared with other agents and live in AGENTS.md. Edit that file, not this one, for anything that is not specific to Claude Code.

@AGENTS.md

## Claude Code notes

- Project skills are in `.claude/skills/` and load automatically; invoke the matching one when a task falls within its scope.
- Before editing files matched by an instruction file in `.github/instructions/`, read that file and follow it.
- A Bash heredoc that holds an edit script with apostrophes, such as C# strings or English text, can fail with "unexpected EOF while looking for matching `''". Write the script to a file in the scratchpad with the Write tool and run that file instead. Creating the file with `cat > file <<'EOF'` fails the same way.
- Line endings in the working tree are mixed: most files use LF, but some, such as `MainWindowViewModel.cs` and `SpeciesStateViewModel.cs`, use CRLF. A Python edit script should open files with `newline=''`, as in `open(path, encoding='utf-8', newline='')`, for both reading and writing, and keep the ending the file already has: match on text with CRLF turned into LF, and turn LF back into CRLF before writing a file that had it. Don't rely on which files use which ending: `git stash` and `git stash pop` rewrite the files they touch with CRLF, so check each file when the script runs.
- The Read tool puts a tab after each line number, so tab-indented XAML looks one tab deeper than it is. Check the indentation with `cat -A` before matching it in an edit script.
- Computer use can't control a FullDex build started with `dotnet run`: `request_access` doesn't find the app by "FullDex" or "FullDex.Desktop", even while its window is open. Ask the user to check UI changes in the running app.
- You can still check layout and rendering yourself before asking: a console project in the scratchpad that references FullDex.Desktop, Avalonia.Headless, and Avalonia.Skia can open `MainWindow` with `UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })`, save `CaptureRenderedFrame()` as a PNG, and print controls' `Bounds`. Give it copies of `preferences.json` and `save-history.json` from `%LOCALAPPDATA%/FullDex`, so the user's files don't change. `MainWindowViewModel` is internal, so set its properties through reflection. `CompositionRoot` is internal too, so build `MainWindow` with its public constructor from the Infrastructure types, giving the PokéAPI providers a cache folder in the scratchpad.
