using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.VisualTree;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.UiCheck;
using Xunit;

namespace FullDex.Desktop.Tests.Integration;

/// <summary>
/// Verifies the main window as a user meets it: where keys and clicks move the focus, and that everything fits.
/// </summary>
public sealed class MainWindowTests
{
    private const int MostTabStops = 40;

    /// <summary>
    /// Verifies that Ctrl+F focuses the search box of the screen that is open.
    /// </summary>
    /// <param name="state">The screen.</param>
    /// <param name="searchBox">The name of its search box.</param>
    [Theory]
    [InlineData("Pokedex", "SearchBox")]
    [InlineData("Grid", "SearchBox")]
    [InlineData("Collection", "CollectionSearchBox")]
    public async Task Ctrl_f_focuses_the_search_box_of_the_open_screen(string state, string searchBox)
    {
        // Arrange
        var options = $"--state {state}";

        // Act
        var focused = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", "Ctrl+F");
            return session.FocusedControl?.Name;
        });

        // Assert
        Assert.Equal(searchBox, focused);
    }

    /// <summary>
    /// Verifies that a search can be typed, followed to its result, and cleared without the mouse.
    /// </summary>
    [Fact]
    public async Task Enter_moves_from_the_search_box_to_the_match_and_escape_clears_the_search()
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var (match, matchCount, clearedText) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", "Ctrl+F");
            session.Do("type", "ivysaur");
            session.Do("key", "Enter");
            var found = (GetFocusedSpecies(session), session.ViewModel.VisibleSpecies.Count);
            session.Do("key", "Ctrl+F");
            session.Do("key", "Escape");
            return (found.Item1, found.Count, (session.FocusedControl as TextBox)?.Text ?? string.Empty);
        });

        // Assert
        Assert.Equal(2, match);
        Assert.Equal(1, matchCount);
        Assert.Empty(clearedText);
    }

    /// <summary>
    /// Verifies that Tab reaches the parts of the Pokédex screen in the order they are read, and Shift+Tab goes back.
    /// </summary>
    [Fact]
    public async Task Tab_moves_from_the_search_box_to_the_list_the_detail_tabs_and_the_tab_content()
    {
        // Arrange
        string[] parts = ["SearchBox", "SpeciesList", "DetailCard", "DetailTabList", "tabContent"];

        // Act
        var (forward, back) = await WindowThread.ShowAsync("--state Pokedex", session =>
        {
            session.Do("key", "Ctrl+F");
            var reached = Walk(session, "Tab", "tabContent");
            return (reached, Walk(session, "Shift+Tab", "SearchBox"));
        });

        // Assert
        Assert.Equal(parts, forward.Where(parts.Contains));
        Assert.Equal(parts.Reverse(), back.Where(parts.Contains));
    }

    /// <summary>
    /// Verifies that each screen's shortcut shows it and moves focus into it, with a focus ring.
    /// </summary>
    /// <param name="keys">The shortcut.</param>
    /// <param name="part">The part of the screen that gets the focus, or <see langword="null"/> for a group of goals.</param>
    /// <param name="screen">The type of the screen's view.</param>
    [Theory]
    [InlineData("Ctrl+1", "SpeciesList", nameof(PokedexView))]
    [InlineData("Ctrl+2", null, nameof(PlannerView))]
    [InlineData("Ctrl+3", "CollectionList", nameof(CollectionView))]
    public async Task Screen_shortcut_moves_focus_into_the_screen(string keys, string? part, string screen)
    {
        // Arrange
        var state = keys == "Ctrl+1" ? "Planner" : "Pokedex";

        // Act
        var (focusedPart, focusedScreen, hasRing) = await WindowThread.ShowAsync($"--state {state}", session =>
        {
            session.Do("key", keys);
            return (
                GetFocusedPart(session),
                session.FocusedControl?.GetVisualAncestors().OfType<UserControl>().FirstOrDefault()?.GetType().Name,
                session.FocusedControl?.Classes.Contains(":focus-visible"));
        });

        // Assert
        Assert.Equal(part, focusedPart);
        Assert.Equal(screen, focusedScreen);
        Assert.True(hasRing);
    }

    /// <summary>
    /// Verifies that Enter on a species of another screen opens it in the Pokédex screen, with focus on it.
    /// </summary>
    /// <param name="state">The screen.</param>
    /// <param name="list">The name of its species list.</param>
    [Theory]
    [InlineData("Planner", "PlannerList")]
    [InlineData("Collection", "CollectionList")]
    public async Task Enter_on_a_species_opens_it_in_the_pokedex_screen(string state, string list)
    {
        // Arrange
        var options = $"--state {state}";

        // Act
        var (chosen, focused, part, showsPokedex) = await WindowThread.ShowAsync(options, session =>
        {
            if (state == "Planner")
            {
                session.Do("click", "Ready to evolve");
            }

            if (GetFocusedPart(session) != list)
            {
                Walk(session, "Tab", list);
            }

            // The first species is selected in the Pokédex screen already, so choose the third.
            session.Do("key", "Down");
            session.Do("key", "Down");
            var species = GetFocusedSpecies(session);
            session.Do("key", "Enter");
            return (species, GetFocusedSpecies(session), GetFocusedPart(session), session.ViewModel.ShowsPokedex);
        });

        // Assert
        Assert.NotNull(chosen);
        Assert.NotEqual(1, chosen);
        Assert.Equal(chosen, focused);
        Assert.Equal("SpeciesList", part);
        Assert.True(showsPokedex);
    }

    /// <summary>
    /// Verifies that Enter on a species of the Pokédex screen moves focus on to the detail tabs.
    /// </summary>
    /// <param name="state">The view of the Pokédex screen.</param>
    /// <param name="list">The name of the view's list.</param>
    [Theory]
    [InlineData("Pokedex", "SpeciesList")]
    [InlineData("Grid", "SpeciesGrid")]
    public async Task Enter_on_a_species_of_the_pokedex_screen_moves_to_the_detail_tabs(string state, string list)
    {
        // Arrange
        var options = $"--state {state}";

        // Act
        var part = await WindowThread.ShowAsync(options, session =>
        {
            Walk(session, "Tab", list);
            session.Do("key", "Enter");
            return GetFocusedPart(session);
        });

        // Assert
        Assert.Equal("DetailTabList", part);
    }

    /// <summary>
    /// Verifies that Escape closes a top bar menu and returns focus to the button that opened it.
    /// </summary>
    /// <param name="button">The name of the button.</param>
    [Theory]
    [InlineData("SaveButton")]
    [InlineData("SettingsButton")]
    public async Task Escape_closes_a_menu_and_returns_focus_to_its_button(string button)
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var (opened, focused, isOpen) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("click", button);
            var focusedInMenu = session.FocusedControl is { } control && control.Name != button;
            session.Do("key", "Escape");
            return (focusedInMenu, session.FocusedControl?.Name, (session.FocusedControl as Button)?.Flyout?.IsOpen);
        });

        // Assert
        Assert.True(opened);
        Assert.Equal(button, focused);
        Assert.False(isOpen);
    }

    /// <summary>
    /// Verifies that a top bar menu shows the focus ring when a key opens it and when a key closes it.
    /// </summary>
    /// <param name="button">The name of the button that opens the menu.</param>
    [Theory]
    [InlineData("SaveButton")]
    [InlineData("SettingsButton")]
    public async Task Menu_shows_the_focus_ring_when_opened_and_closed_with_a_key(string button)
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var (focusedInMenu, ringInMenu, ringOnButton) = await WindowThread.ShowAsync(options, session =>
        {
            Walk(session, "Tab", button);
            session.Do("key", "Enter");
            var inMenu = session.FocusedControl is { } control && control.Name != button;
            var ring = HasFocusRing(session);
            session.Do("key", "Escape");
            return (inMenu, ring, session.FocusedControl?.Name == button && HasFocusRing(session));
        });

        // Assert
        Assert.True(focusedInMenu);
        Assert.True(ringInMenu);
        Assert.True(ringOnButton);
    }

    /// <summary>
    /// Verifies that a top bar menu opened with a click doesn't show the focus ring.
    /// </summary>
    /// <param name="button">The name of the button that opens the menu.</param>
    [Theory]
    [InlineData("SaveButton")]
    [InlineData("SettingsButton")]
    public async Task Menu_shows_no_focus_ring_when_opened_with_a_click(string button)
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var (focusedInMenu, hasRing) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("click", button);
            return (session.FocusedControl is { } control && control.Name != button, HasFocusRing(session));
        });

        // Assert
        Assert.True(focusedInMenu);
        Assert.False(hasRing);
    }

    /// <summary>
    /// Verifies that Page Down moves the selection with the list, so that the next arrow key goes on from there, and that
    /// Page Up moves it back.
    /// </summary>
    /// <param name="state">The state to open.</param>
    /// <param name="keys">The keys that move focus to the list.</param>
    [Theory]
    [InlineData("Pokedex", "Ctrl+1")]
    [InlineData("Grid", "Ctrl+1")]
    [InlineData("Collection", "Ctrl+3")]
    public async Task Page_keys_move_the_selection_with_the_list(string state, string keys)
    {
        // Arrange
        var options = $"--state {state}";

        // Act
        var (first, paged, next, back) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", keys);
            var start = GetFocusedSpecies(session);
            session.Do("key", "PageDown");
            var afterPage = GetFocusedSpecies(session);
            session.Do("key", "Down");
            var afterArrow = GetFocusedSpecies(session);
            session.Do("key", "Up");
            session.Do("key", "PageUp");
            return (start, afterPage, afterArrow, GetFocusedSpecies(session));
        });

        // Assert
        Assert.Equal(1, first);
        Assert.True(paged > 2, $"Page Down moved to {paged}.");
        Assert.True(next > paged, $"Down moved from {paged} to {next}.");
        Assert.Equal(first, back);
    }

    /// <summary>
    /// Verifies that Page Down moves through the Planner's places.
    /// </summary>
    [Fact]
    public async Task Page_down_moves_the_selection_through_the_places()
    {
        // Arrange
        const string options = "--state Planner --all";

        // Act
        var (first, paged) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("click", "Missing by place");
            Walk(session, "Tab", "PlaceList");
            session.Do("key", "Home");
            var start = GetFocusedIndex(session);
            session.Do("key", "PageDown");
            return (start, GetFocusedIndex(session));
        });

        // Assert
        Assert.Equal(0, first);
        Assert.True(paged > 1, $"Page Down moved to {paged}.");
    }

    /// <summary>
    /// Verifies that the welcome screen explains where a save file is when asked, with every text in reach, in Spanish.
    /// </summary>
    [Fact]
    public async Task Welcome_screen_shows_and_hides_the_help_on_finding_a_save()
    {
        // Arrange
        const string options = "--state Welcome --lang es --size 760x520";

        // Act
        var (before, shown, cutOff, after) = await WindowThread.ShowAsync(options, session =>
        {
            // The window starts without focus, and the texts are found through the focused control's window.
            session.Do("key", "Tab");
            var first = IsShown(session);
            session.Do("click", "SaveHelpButton");
            var second = IsShown(session);
            var problems = session.FindProblems().Where(problem => problem.Kind == WindowProblemKind.CutOff).ToArray();
            session.Do("key", "Space");
            return (first, second, problems, IsShown(session));
        });

        // Assert
        Assert.False(before);
        Assert.True(shown);
        Assert.Empty(cutOff);
        Assert.False(after);

        static bool IsShown(CheckSession session) => TopLevel.GetTopLevel(session.FocusedControl ?? throw new InvalidOperationException("Nothing has focus."))!
            .GetVisualDescendants().OfType<TextBlock>().Any(text => text.IsEffectivelyVisible && text.Classes.Contains("helpText"));
    }

    /// <summary>
    /// Verifies that F1 shows the help with focus on its topics, and Escape returns to what had focus.
    /// </summary>
    /// <param name="state">The screen the help is opened from.</param>
    [Theory]
    [InlineData("Pokedex")]
    [InlineData("Planner")]
    public async Task F1_shows_the_help_and_escape_returns_to_the_same_place(string state)
    {
        // Arrange
        var options = $"--state {state}";

        // Act
        var (before, inHelp, shown, after, stillShown) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", state == "Planner" ? "Ctrl+2" : "Ctrl+F");
            var first = session.FocusedControl;
            session.Do("key", "F1");
            var help = (GetFocusedPart(session), session.ViewModel.Help.IsShown);
            session.Do("key", "Escape");
            return (first, help.Item1, help.IsShown, session.FocusedControl, session.ViewModel.Help.IsShown);
        });

        // Assert
        Assert.NotNull(before);
        Assert.Equal("HelpTopicList", inHelp);
        Assert.True(shown);
        Assert.Same(before, after);
        Assert.False(stillShown);
    }

    /// <summary>
    /// Verifies that Tab stays out of the screen that the help covers.
    /// </summary>
    [Fact]
    public async Task Tab_does_not_reach_the_screen_behind_the_help()
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var parts = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", "F1");
            return Walk(session, "Tab", "SearchBox");
        });

        // Assert
        Assert.Contains("tabContent", parts);
        Assert.DoesNotContain("SearchBox", parts);
        Assert.DoesNotContain("SpeciesList", parts);
    }

    /// <summary>
    /// Verifies that no part of a help topic is cut off at any supported size, in Spanish.
    /// </summary>
    [Fact]
    public async Task No_help_topic_is_cut_off()
    {
        // Arrange
        string[] sizes = ["1280x800", "760x520"];

        // Act
        var cutOff = await WindowThread.ShowAsync("--state Pokedex --lang es", session =>
        {
            session.Do("key", "F1");
            var problems = new List<string>();
            foreach (var size in sizes)
            {
                foreach (var topic in session.ViewModel.Help.Topics)
                {
                    session.ViewModel.Help.SelectedTopic = topic;
                    // A step waits for the topic's layout.
                    session.Do("size", size);
                    problems.AddRange(session.FindProblems()
                        .Where(problem => problem.Kind == WindowProblemKind.CutOff)
                        .Select(problem => $"{size}, {topic.Title}: {problem.Description}"));
                }
            }

            return problems;
        });

        // Assert
        Assert.True(cutOff.Count == 0, string.Join(Environment.NewLine, cutOff));
    }

    /// <summary>
    /// Verifies that no control or text is cut off at the normal, compact, and smallest window sizes, in Spanish, whose
    /// texts are longer.
    /// </summary>
    /// <param name="state">The screen.</param>
    [Theory]
    [InlineData("Welcome")]
    [InlineData("Saves")]
    [InlineData("Pokedex")]
    [InlineData("Grid")]
    [InlineData("Planner")]
    [InlineData("Collection")]
    [InlineData("AllGames")]
    public async Task Nothing_is_cut_off_at_any_supported_size(string state)
    {
        // Arrange
        string[] sizes = ["1280x800", "1000x700", "760x520"];

        // Act
        var cutOff = await WindowThread.ShowAsync($"--state {state} --lang es", session => sizes
            .SelectMany(size =>
            {
                session.Do("size", size);
                return session.FindProblems()
                    .Where(problem => problem.Kind == WindowProblemKind.CutOff)
                    .Select(problem => $"{size}: {problem.Description}");
            })
            .ToArray());

        // Assert
        // Assert.Empty would shorten the descriptions, which say what to fix.
        Assert.True(cutOff.Length == 0, string.Join(Environment.NewLine, cutOff));
    }

    /// <summary>
    /// Verifies that no control or text is cut off when a larger interface leaves the layout its least room, in
    /// Spanish.
    /// </summary>
    /// <param name="state">The screen.</param>
    [Theory]
    [InlineData("Saves")]
    [InlineData("Pokedex")]
    [InlineData("Grid")]
    [InlineData("Planner")]
    [InlineData("Collection")]
    public async Task Nothing_is_cut_off_when_the_interface_is_larger(string state)
    {
        // Arrange
        (string Size, string Interface)[] steps = [("950x650", "Large"), ("1140x780", "ExtraLarge")];

        // Act
        var (shown, cutOff) = await WindowThread.ShowAsync($"--state {state} --lang es", session =>
        {
            var sizes = new List<InterfaceSize>();
            var problems = new List<string>();
            foreach (var (size, interfaceSize) in steps)
            {
                session.Do("size", size);
                session.Do("interface", interfaceSize);
                sizes.Add(session.ViewModel.ShownInterfaceSize);
                problems.AddRange(session.FindProblems()
                    .Where(problem => problem.Kind == WindowProblemKind.CutOff)
                    .Select(problem => $"{interfaceSize}: {problem.Description}"));
            }

            return (sizes, problems);
        });

        // Assert
        Assert.Equal([InterfaceSize.Large, InterfaceSize.ExtraLarge], shown);
        Assert.True(cutOff.Count == 0, string.Join(Environment.NewLine, cutOff));
    }

    /// <summary>
    /// Verifies that the note about a newer version, with its release notes, fits in the smallest window, in Spanish.
    /// </summary>
    [Fact]
    public async Task Update_note_with_release_notes_fits_in_the_smallest_window()
    {
        // Arrange
        const string options = "--state Pokedex --lang es --size 760x520 --update 1.1.0";

        // Act
        var (names, cutOff) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", "Ctrl+F");
            var buttons = TopLevel.GetTopLevel(session.FocusedControl)!.GetVisualDescendants()
                .OfType<Button>()
                .Where(button => button.IsEffectivelyVisible)
                .Select(GetSpokenName)
                .ToArray();
            var problems = session.FindProblems()
                .Where(problem => problem.Kind == WindowProblemKind.CutOff)
                .Select(problem => problem.Description)
                .ToArray();
            return (buttons, problems);
        });

        // Assert
        Assert.Contains("Novedades, en inglés. Se abre GitHub en el navegador.", names);
        Assert.True(cutOff.Length == 0, string.Join(Environment.NewLine, cutOff));
    }

    /// <summary>
    /// Verifies that an open menu grows with the interface and keeps its focus.
    /// </summary>
    /// <param name="button">The name of the button that opens the menu.</param>
    [Theory]
    [InlineData("SaveButton")]
    [InlineData("SettingsButton")]
    public async Task Open_menu_grows_with_the_interface(string button)
    {
        // Arrange
        const string options = "--state Pokedex --size 1400x900";

        // Act
        var (normal, large, keepsFocus) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("click", button);
            var focused = session.FocusedControl!;
            var before = GetWidth(focused);
            session.Do("interface", "ExtraLarge");
            return (before, GetWidth(focused), session.FocusedControl == focused);
        });

        // Assert
        Assert.Equal(normal * 1.5, large, tolerance: 1);
        Assert.True(keepsFocus);

        static double GetWidth(Control control) => WindowReport.GetArea(control, TopLevel.GetTopLevel(control)!).Width;
    }

    /// <summary>
    /// Verifies that every row and choice has a name for screen readers, which read a row's object when it has none.
    /// </summary>
    /// <param name="state">The screen.</param>
    /// <param name="button">The name of a button whose menu is opened first, or an empty string.</param>
    [Theory]
    [InlineData("Pokedex", "")]
    [InlineData("Pokedex", "SaveButton")]
    [InlineData("Pokedex", "SettingsButton")]
    [InlineData("AllGames", "SaveButton")]
    [InlineData("Grid", "")]
    [InlineData("Planner", "")]
    [InlineData("Collection", "")]
    [InlineData("AllGames", "")]
    public async Task Screen_readers_get_a_name_for_every_row(string state, string button)
    {
        // Arrange
        var options = $"--state {state}";

        // Act
        var names = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", "Tab");
            if (button.Length > 0)
            {
                session.Do("click", button);
            }

            return TopLevel.GetTopLevel(session.FocusedControl)!.GetVisualDescendants()
                .OfType<ItemsControl>()
                .Where(list => list is ListBox or ComboBox && list.IsEffectivelyVisible)
                .SelectMany(list => list.GetRealizedContainers().Select(GetSpokenName)
                    .Concat(list is ComboBox ? list.Items.Select(item => item?.ToString() ?? string.Empty) : []))
                .ToArray();
        });

        // Assert
        Assert.NotEmpty(names);
        Assert.DoesNotContain(names, name => string.IsNullOrWhiteSpace(name) || name.Contains("FullDex.", StringComparison.Ordinal) || name.Contains(" { ", StringComparison.Ordinal));
    }

    /// <summary>
    /// Verifies that a species' row is announced with its number, name, and state.
    /// </summary>
    /// <param name="state">The screen.</param>
    [Theory]
    [InlineData("Pokedex")]
    [InlineData("Grid")]
    [InlineData("Collection")]
    public async Task Screen_readers_announce_the_focused_species(string state)
    {
        // Arrange
        var options = $"--state {state}";

        // Act
        var (spoken, expected) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", "Ctrl+F");
            session.Do("type", "ivysaur");
            session.Do("key", "Enter");
            var row = session.FocusedControl!;
            return (GetSpokenName(row), row.DataContext switch
            {
                SpeciesStateViewModel species => species.AccessibleName,
                CollectionRowViewModel owned => owned.AccessibleName,
                _ => null
            });
        });

        // Assert
        Assert.Contains("Ivysaur", spoken, StringComparison.Ordinal);
        Assert.Equal(expected, spoken);
    }

    /// <summary>
    /// Verifies that moving to a help topic's content reads all of its text.
    /// </summary>
    [Fact]
    public async Task Screen_readers_read_the_text_of_a_help_topic()
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var (spoken, topic) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", "F1");
            session.Do("key", "Down");
            Walk(session, "Tab", "tabContent");
            return (GetSpokenName(session.FocusedControl!), session.ViewModel.Help.SelectedTopic!);
        });

        // Assert
        Assert.All(topic.Entries, entry =>
        {
            // The title ends as a sentence, so that it isn't read together with the text.
            Assert.Matches($"{Regex.Escape(entry.Title)}[.?]\n{Regex.Escape(entry.Text)}", spoken);
        });
    }

    /// <summary>
    /// Verifies that the welcome screen's help on finding a save can be reached with Tab and is read whole.
    /// </summary>
    [Fact]
    public async Task Screen_readers_read_the_help_on_finding_a_save()
    {
        // Arrange
        const string options = "--state Welcome";

        // Act
        var (spoken, entries) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("click", "SaveHelpButton");
            session.Do("key", "Tab");
            return (GetSpokenName(session.FocusedControl!), session.ViewModel.SaveHelp);
        });

        // Assert
        Assert.All(entries, entry => Assert.Contains(entry.Text, spoken, StringComparison.Ordinal));
    }

    /// <summary>
    /// Verifies that moving to a detail tab's content reads its data, not only the tab's name.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="expected">A part of Bulbasaur's data in the tab.</param>
    [Theory]
    [InlineData("Info", "Catch rate: 45.")]
    [InlineData("Info", "Effort value yield: 1 Special Attack.")]
    [InlineData("Stats", "HP: 45.")]
    [InlineData("Stats", "Special Attack: 65.\nSpecial Defense: 65.")]
    [InlineData("Stats", "Ice.\nHalf damage")]
    [InlineData("Moves", "Level.\nMove.\nType.\nCategory.\nPower.\n1, Tackle")]
    [InlineData("Evolution", "Ivysaur")]
    [InlineData("Area", "Pallet Town, Gift or special encounter, Level 5.")]
    public async Task Screen_readers_read_the_content_of_a_detail_tab(string tab, string expected)
    {
        // Arrange
        const string options = "--state Pokedex --all";

        // Act
        var spoken = await WindowThread.ShowAsync(options, session =>
        {
            // The open tab's content has the same name, and comes after the tab.
            session.Do("click", $"{tab}#1");
            Walk(session, "Tab", "tabContent");
            return GetSpokenName(session.FocusedControl!);
        });

        // Assert
        Assert.StartsWith($"{tab}.\n", spoken, StringComparison.Ordinal);
        Assert.Contains(expected, spoken, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a species' row and its card are read with its types, which are only badges on the screen.
    /// </summary>
    [Fact]
    public async Task Screen_readers_read_the_types_on_the_row_and_the_card()
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var (row, card) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", "Ctrl+F");
            session.Do("type", "ivysaur");
            session.Do("key", "Enter");
            var spokenRow = GetSpokenName(session.FocusedControl!);
            Walk(session, "Tab", "DetailCard");
            return (spokenRow, GetSpokenName(session.FocusedControl!));
        });

        // Assert
        Assert.EndsWith("Ivysaur, Caught, Grass, Poison", row, StringComparison.Ordinal);
        Assert.StartsWith(row, card, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the arrow keys read the Planner's species one by one without leaving the Planner.
    /// </summary>
    [Fact]
    public async Task Arrow_keys_move_through_the_planner_species_without_opening_them()
    {
        // Arrange
        const string options = "--state Planner";

        // Act
        var (spoken, expected, showsPlanner) = await WindowThread.ShowAsync(options, session =>
        {
            session.ViewModel.Planner.SelectedGoal = session.ViewModel.Planner.Goals.Single(option => option.Goal == SpeciesGoal.ReadyToEvolve);
            Walk(session, "Tab", "PlannerList");
            var names = new List<string> { GetSpokenName(session.FocusedControl!) };
            for (var i = 0; i < 2; i++)
            {
                session.Do("key", "Down");
                names.Add(GetSpokenName(session.FocusedControl!));
            }

            return (names, session.ViewModel.Planner.Species.Take(3).Select(species => species.AccessibleName).ToArray(), session.ViewModel.ShowsPlanner);
        });

        // Assert
        Assert.Equal(expected, spoken);
        Assert.True(showsPlanner);
    }

    /// <summary>
    /// Verifies that the Collection panel reads where each Pokémon of the selected species is.
    /// </summary>
    [Fact]
    public async Task Screen_readers_read_where_each_owned_pokemon_is()
    {
        // Arrange
        const string options = "--state Collection";

        // Act
        var (spoken, places) = await WindowThread.ShowAsync(options, session =>
        {
            session.ViewModel.Collection.SelectedRow = session.ViewModel.Collection.Rows.First(row => row.IsOwned);
            Walk(session, "Tab", "tabContent");
            return (GetSpokenName(session.FocusedControl!), session.ViewModel.Collection.SelectedRow.Places.Select(place => place.AccessibleName).ToArray());
        });

        // Assert
        Assert.NotEmpty(places);
        Assert.All(places, place => Assert.Contains(place, spoken, StringComparison.Ordinal));
    }

    /// <summary>
    /// Verifies that Tab reaches the Collection's Shiny toggle, which is announced by name, and that Space turns it on.
    /// </summary>
    [Fact]
    public async Task Space_turns_on_the_shiny_toggle_of_the_collection()
    {
        // Arrange
        const string options = "--state Collection";

        // Act
        var (spoken, before, after) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", "Ctrl+F");
            Walk(session, "Tab", "CollectionShinyToggle");
            var name = GetSpokenName(session.FocusedControl!);
            var ownedBefore = session.ViewModel.Collection.Rows.Count(row => row.IsOwned);
            session.Do("key", "Space");
            return (name, ownedBefore, session.ViewModel.Collection.Rows.Count(row => row.IsOwned));
        });

        // Assert
        Assert.Equal(UiText.CollectionShiny, spoken);
        Assert.InRange(after, 1, before - 1);
    }

    /// <summary>
    /// Verifies that Tab reaches the Planner's notes about hidden species and the time of day, and they're read.
    /// </summary>
    [Fact]
    public async Task Screen_readers_read_the_notes_of_the_planner()
    {
        // Arrange
        const string options = "--state Planner --game Crystal";

        // Act
        var (spoken, hidden, clock) = await WindowThread.ShowAsync(options, session =>
        {
            var planner = session.ViewModel.Planner;
            planner.SelectedGoal = planner.Goals.Single(option => option.Goal == SpeciesGoal.CatchableNow);
            var names = new List<string>();
            for (var i = 0; i < MostTabStops; i++)
            {
                session.Do("key", "Tab");
                names.Add(GetSpokenName(session.FocusedControl!));
            }

            return (names, planner.HiddenNote, planner.ClockNote);
        });

        // Assert
        Assert.NotEmpty(hidden);
        Assert.NotEmpty(clock);
        Assert.Contains(spoken, name => name.StartsWith(hidden, StringComparison.Ordinal));
        Assert.Contains(clock, spoken);
    }

    /// <summary>
    /// Verifies that a new status message, such as the result of an export, is announced without moving the focus.
    /// </summary>
    /// <param name="state">The screen that is open.</param>
    [Theory]
    [InlineData("Pokedex")]
    [InlineData("Planner")]
    [InlineData("Collection")]
    public async Task Screen_readers_announce_a_new_status_message(string state)
    {
        // Arrange
        const string message = "Exported 3 species.";

        // Act
        var (spoken, setting, heard) = await WindowThread.ShowAsync($"--state {state}", session =>
        {
            session.Do("key", "Tab");
            var status = TopLevel.GetTopLevel(session.FocusedControl)!.GetVisualDescendants().OfType<TextBlock>()
                .Single(text => text.Name == "StatusText" && text.IsEffectivelyVisible);
            var announced = Listen(session, () => session.ViewModel.StatusMessage = message);
            return (GetSpokenName(status), ControlAutomationPeer.CreatePeerForElement(status).GetLiveSetting(), announced);
        });

        // Assert
        Assert.Equal(message, spoken);
        Assert.Equal([message], heard);
        // On Windows, FullDex announces the message itself, so a live region would announce it twice.
        Assert.Equal(OperatingSystem.IsWindows() ? AutomationLiveSetting.Off : AutomationLiveSetting.Polite, setting);
    }

    /// <summary>
    /// Verifies that the items of the list's menus have a name.
    /// </summary>
    /// <param name="button">The label of the button that opens the menu.</param>
    /// <param name="expected">The name of an item.</param>
    [Theory]
    [InlineData("More actions", "Export missing species…")]
    [InlineData("Add a filter", "Type")]
    public async Task Screen_readers_get_a_name_for_every_menu_item(string button, string expected)
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var names = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("click", button);
            return TopLevel.GetTopLevel(session.FocusedControl)!.GetVisualDescendants().OfType<MenuItem>().Select(GetSpokenName).ToArray();
        });

        // Assert
        Assert.Contains(expected, names);
        Assert.DoesNotContain(names, name => name.Contains("Avalonia.", StringComparison.Ordinal));
    }

    /// <summary>
    /// Verifies that everyday tasks take no more clicks than they should, from the screen where the player needs them.
    /// </summary>
    /// <remarks>
    /// When a change adds a step to a task, this test fails. Raise a limit only when the extra click is worth it.
    /// </remarks>
    /// <param name="state">The screen where the task starts.</param>
    /// <param name="clicks">What to click, in order, separated by semicolons.</param>
    /// <param name="limit">The most clicks the task may take.</param>
    /// <param name="expected">What the window shows once the task is done.</param>
    [Theory]
    [InlineData("AllGames", "SaveButton; Remove#1", 2, "games:1 undo:True")]
    [InlineData("AllGames", "SaveButton; Remove#1; Undo", 3, "games:2 undo:False combined:True")]
    [InlineData("Pokedex", "SaveButton; Add to my games", 2, "games:1")]
    [InlineData("Planner", "SaveButton; Add to my games", 2, "games:1")]
    [InlineData("AllGames", "SaveButton; firered.sav", 2, "combined:False")]
    [InlineData("AllGames", "SaveButton; firered.sav; SaveButton; AllMyGamesButton", 4, "combined:True")]
    [InlineData("Saves", "firered.sav", 1, "open:True")]
    [InlineData("Pokedex", "Planner", 1, "planner:True")]
    [InlineData("Collection", "Open in Pokédex", 1, "pokedex:True")]
    [InlineData("Pokedex", "SettingsButton; Dark", 2, "theme:Dark")]
    [InlineData("Pokedex", "SettingsButton; 125%", 2, "size:Large")]
    public async Task Everyday_task_stays_within_its_clicks(string state, string clicks, int limit, string expected)
    {
        // Arrange
        var steps = clicks.Split("; ");

        // Act
        var shown = await WindowThread.ShowAsync($"--state {state}", session =>
        {
            foreach (var step in steps)
            {
                session.Do("click", step);
            }

            var viewModel = session.ViewModel;
            return $"games:{viewModel.MyGames.Paths.Count} undo:{viewModel.CanUndoRemove} combined:{viewModel.ShowsAllMyGames} "
                + $"open:{viewModel.HasProgress} planner:{viewModel.ShowsPlanner} pokedex:{viewModel.ShowsPokedex} "
                + $"theme:{viewModel.Theme} size:{viewModel.InterfaceSize}";
        });

        // Assert
        Assert.InRange(steps.Length, 1, limit);
        Assert.Contains(expected, shown, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the save menu never opens with focus on a button that removes a game.
    /// </summary>
    [Fact]
    public async Task Save_menu_does_not_open_on_a_remove_button()
    {
        // Arrange
        const string options = "--state AllGames";

        // Act
        var (added, focusedSave) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("click", "SaveButton");
            var focused = session.FocusedControl;
            session.Do("key", "Enter");
            return (session.ViewModel.MyGames.Paths.Count, focused!.Classes.Contains("menuItem"));
        });

        // Assert
        Assert.True(focusedSave);
        Assert.Equal(2, added);
    }

    /// <summary>
    /// Verifies that Ctrl+Z puts a removed game back.
    /// </summary>
    [Fact]
    public async Task Ctrl_z_puts_a_removed_game_back()
    {
        // Arrange
        const string options = "--state AllGames";

        // Act
        var (removed, restored) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("click", "SaveButton");
            session.Do("click", "Remove#1");
            var left = session.ViewModel.MyGames.Paths.Count;
            session.Do("key", "Ctrl+Z");
            return (left, session.ViewModel.MyGames.Paths.Count);
        });

        // Assert
        Assert.Equal(1, removed);
        Assert.Equal(2, restored);
    }

    /// <summary>
    /// Verifies that a file that can't be opened is announced with its title and text, and announced again when the player
    /// tries the same file again.
    /// </summary>
    [Fact]
    public async Task Screen_readers_announce_a_file_that_cannot_be_opened()
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var (first, second, title, text) = await WindowThread.ShowAsync(options, session =>
        {
            var viewModel = session.ViewModel;
            var firstTry = Listen(session, () => viewModel.ShowDiagnostic(SaveFileDiagnosticKind.MalformedFile, "notes.sav"));
            var secondTry = Listen(session, () => viewModel.ShowDiagnostic(SaveFileDiagnosticKind.MalformedFile, "notes.sav"));
            return (firstTry, secondTry, viewModel.DiagnosticTitle, viewModel.DiagnosticText);
        });

        // Assert
        Assert.Equal([title, text], first);
        Assert.Contains(text, second);
    }

    /// <summary>
    /// Verifies that showing the seen species from an empty list's message moves the focus to the button above the list,
    /// which shows the unseen ones.
    /// </summary>
    [Fact]
    public async Task Focus_moves_to_the_note_button_when_the_empty_list_gets_species()
    {
        // Arrange
        const string options = "--state Planner";

        // Act
        var (before, after, focused) = await WindowThread.ShowAsync(options, session =>
        {
            var planner = session.ViewModel.Planner;
            planner.SelectedGoal = planner.Goals.Single(option => option.Goal == SpeciesGoal.Place);
            for (var i = 0; i < MostTabStops && session.FocusedControl is not Button { Name: null }; i++)
            {
                session.Do("key", "Tab");
            }

            var showsNoteBefore = planner.ShowsHiddenNote;
            session.Do("key", "Enter");
            return (showsNoteBefore, planner.ShowsHiddenNote, session.FocusedControl?.Name);
        });

        // Assert
        Assert.False(before);
        Assert.True(after);
        Assert.Equal("ShowHiddenButton", focused);
    }

    /// <summary>
    /// Verifies that an unexpected error, the result of an update check, and the Planner's note about hidden species are
    /// each announced once.
    /// </summary>
    [Fact]
    public async Task Screen_readers_announce_banners_and_notes_once()
    {
        // Arrange
        const string options = "--state Planner --game Crystal --update 9.9.9";

        // Act
        var (error, update, note, updateText, noteText) = await WindowThread.ShowAsync(options, session =>
        {
            var viewModel = session.ViewModel;
            var planner = viewModel.Planner;
            var errorHeard = Listen(session, () => viewModel.UnexpectedErrorMessage = UiText.UnexpectedError);
            session.Do("click", "SettingsButton");
            var updateHeard = Listen(session, () => BackgroundTask.Observe(viewModel.Updates.CheckAsync()));
            session.Do("key", "Escape");
            planner.SelectedGoal = planner.Goals.Single(option => option.Goal == SpeciesGoal.ReadyToEvolve);
            var noteHeard = Listen(session, () => planner.SelectedGoal = planner.Goals.Single(option => option.Goal == SpeciesGoal.CatchableNow));
            return (errorHeard, updateHeard, noteHeard, viewModel.Updates.StatusText, planner.HiddenNote);
        });

        // Assert
        Assert.Equal([UiText.UnexpectedError], error);
        Assert.Single(update, updateText);
        Assert.Single(note, noteText);
    }

    /// <summary>
    /// Verifies that the status line's Undo button and Ctrl+Z bring back a search that opening a Pokémon from the
    /// Collection cleared.
    /// </summary>
    /// <param name="step">The step that undoes it.</param>
    /// <param name="argument">What to click or press.</param>
    [Theory]
    [InlineData("click", "Undo")]
    [InlineData("key", "Ctrl+Z")]
    public async Task Undo_brings_back_a_search_cleared_from_another_screen(string step, string argument)
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var (cleared, restored, focused) = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("key", "Ctrl+F");
            session.Do("type", "char");
            session.Do("click", "Collection");
            session.Do("click", "Open in Pokédex");
            var text = session.ViewModel.Filters.SearchText;
            session.Do(step, argument);
            return (text, session.ViewModel.Filters.SearchText, session.FocusedControl is ListBoxItem);
        });

        // Assert
        Assert.Empty(cleared);
        Assert.Equal("char", restored);
        Assert.True(focused);
    }

    /// <summary>
    /// Verifies that a click in the middle of a switch, between its label and its knob, changes it.
    /// </summary>
    /// <param name="name">The name of the switch.</param>
    /// <param name="expected">Whether the switch is on after the click.</param>
    [Theory]
    [InlineData("Show unseen Pokémon", true)]
    [InlineData("Show all species data", true)]
    [InlineData("Check for updates on startup", false)]
    public async Task Click_between_the_label_and_the_knob_changes_a_switch(string name, bool expected)
    {
        // Arrange
        const string options = "--state Pokedex";

        // Act
        var isOn = await WindowThread.ShowAsync(options, session =>
        {
            session.Do("click", "SettingsButton");
            session.Do("click", name);
            return ((ToggleSwitch)session.FocusedControl!).IsChecked;
        });

        // Assert
        Assert.Equal(expected, isOn);
    }

    // Does something in the window and returns what is announced within the time that announcements wait.
    private static string[] Listen(CheckSession session, Action act)
    {
        var heard = new List<string>();
        ScreenReader.Announced += heard.Add;
        try
        {
            act();
            session.Do("wait", (ScreenReader.Delay * 4).TotalMilliseconds.ToString(CultureInfo.InvariantCulture));
        }
        finally
        {
            ScreenReader.Announced -= heard.Add;
        }

        return [.. heard];
    }

    // The name that the operating system gives a screen reader for a control.
    private static string GetSpokenName(Control control) => ControlAutomationPeer.CreatePeerForElement(control).GetName();

    // Presses a key until a part of the window has focus, and returns each part on the way once.
    private static IReadOnlyList<string?> Walk(CheckSession session, string keys, string part)
    {
        var parts = new List<string?> { GetFocusedPart(session) };
        for (var i = 0; i < MostTabStops && parts[^1] != part; i++)
        {
            session.Do("key", keys);
            if (GetFocusedPart(session) is var next && next != parts[^1])
            {
                parts.Add(next);
            }
        }

        return parts;
    }

    // The name of the focused control or its list, or the class that marks the content of a detail tab.
    private static string? GetFocusedPart(CheckSession session) => session.FocusedControl switch
    {
        ScrollViewer viewer when viewer.Classes.Contains("tabContent") => "tabContent",
        ListBoxItem item => item.FindAncestorOfType<ListBox>()?.Name,
        var control => control?.Name
    };

    private static bool HasFocusRing(CheckSession session) => session.FocusedControl?.Classes.Contains(":focus-visible") == true;

    // The place of the focused item in its list.
    private static int? GetFocusedIndex(CheckSession session) =>
        session.FocusedControl is ListBoxItem item ? item.FindAncestorOfType<ListBox>()?.IndexFromContainer(item) : null;

    private static int? GetFocusedSpecies(CheckSession session) => session.FocusedControl?.DataContext switch
    {
        SpeciesStateViewModel species => species.SpeciesId,
        CollectionRowViewModel row => row.SpeciesId,
        _ => null
    };
}
