using Avalonia.Controls;
using Avalonia.VisualTree;
using FullDex.Application;
using FullDex.UiCheck;
using Xunit;

namespace FullDex.Desktop.Tests.Integration;

/// <summary>
/// Verifies the main window as a user meets it: where keys and clicks move the focus, and that everything fits.
/// </summary>
public sealed class MainWindowTests
{
    private const int MostTabStops = 40;

    /// <summary>Verifies that Ctrl+F focuses the search box of the screen that is open.</summary>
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

    /// <summary>Verifies that a search can be typed, followed to its result, and cleared without the mouse.</summary>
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

    /// <summary>Verifies that Tab reaches the parts of the Pokédex screen in the order they are read, and Shift+Tab goes back.</summary>
    [Fact]
    public async Task Tab_moves_from_the_search_box_to_the_list_the_detail_tabs_and_the_tab_content()
    {
        // Arrange
        string[] parts = ["SearchBox", "SpeciesList", "DetailTabList", "tabContent"];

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

    /// <summary>Verifies that each screen's shortcut shows it and moves focus into it, with a focus ring.</summary>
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

    /// <summary>Verifies that Enter on a species of another screen opens it in the Pokédex screen, with focus on it.</summary>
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

    /// <summary>Verifies that Escape closes a top bar menu and returns focus to the button that opened it.</summary>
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

    /// <summary>Verifies that the welcome screen explains where a save file is when asked, with every text in reach, in Spanish.</summary>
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

    /// <summary>Verifies that F1 shows the help with focus on its topics, and Escape returns to what had focus.</summary>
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

    /// <summary>Verifies that Tab stays out of the screen that the help covers.</summary>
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

    /// <summary>Verifies that no part of a help topic is cut off at any supported size, in Spanish.</summary>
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

    /// <summary>Verifies that no control or text is cut off at the normal, compact, and smallest window sizes, in Spanish, whose texts are longer.</summary>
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

    /// <summary>Verifies that no control or text is cut off when a larger interface leaves the layout its least room, in Spanish.</summary>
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

    /// <summary>Verifies that an open menu grows with the interface and keeps its focus.</summary>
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

    private static int? GetFocusedSpecies(CheckSession session) => session.FocusedControl?.DataContext switch
    {
        SpeciesStateViewModel species => species.SpeciesId,
        CollectionRowViewModel row => row.SpeciesId,
        _ => null
    };
}
