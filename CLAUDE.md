# CLAUDE.md

All project instructions are shared with other agents and live in AGENTS.md. Edit that file, not this one, for anything that is not specific to Claude Code.

@AGENTS.md

## Claude Code notes

- `.claude/settings.json` allows the build, test, and format commands without a prompt, only as written there. Keep personal permissions in `.claude/settings.local.json`, which Git ignores.
- Project skills are in `.claude/skills/` and load automatically; invoke the matching one when a task falls within its scope.
- A Bash heredoc that holds an edit script with apostrophes, such as C# strings or English text, can fail with "unexpected EOF while looking for matching `''". Write the script to a file in the scratchpad with the Write tool and run that file instead. Creating the file with `cat > file <<'EOF'` fails the same way.
- Every text file uses LF, in the repository and in the working tree, as `.gitattributes` sets. A Python edit script should open files with `newline=''`, as in `open(path, encoding='utf-8', newline='')`, for both reading and writing, because Python on Windows otherwise writes CRLF.
- The Read tool puts a tab after each line number, so tab-indented XAML looks one tab deeper than it is. Check the indentation with `cat -A` before matching it in an edit script.
- To check a UI change yourself before asking the user to look at the running app, use the `desktop-ui-check` skill.
