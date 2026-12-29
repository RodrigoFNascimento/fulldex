using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies that user preferences are saved to and loaded from a JSON file.
/// </summary>
public sealed class JsonUserPreferencesStoreTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "FullDexTests", Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(directory, "preferences.json");

    /// <summary>
    /// Removes the temporary directory.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Verifies that the default preferences load when no file has been saved.
    /// </summary>
    [Fact]
    public void Missing_file_loads_default_preferences()
    {
        // Arrange
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(UserPreferences.Default, preferences);
        Assert.False(preferences.ShowUnseenSpecies);
    }

    /// <summary>
    /// Verifies that saved preferences are loaded by a new store, as on the next launch.
    /// </summary>
    [Fact]
    public void Saved_preferences_load_in_a_new_store()
    {
        // Arrange
        new JsonUserPreferencesStore(FilePath).Save(new UserPreferences(ShowUnseenSpecies: true));
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.True(preferences.ShowUnseenSpecies);
    }

    /// <summary>
    /// Verifies that every option is saved and loaded.
    /// </summary>
    [Fact]
    public void All_species_data_option_loads_in_a_new_store()
    {
        // Arrange
        var saved = new UserPreferences(ShowUnseenSpecies: false, ShowAllSpeciesData: true);
        new JsonUserPreferencesStore(FilePath).Save(saved);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(saved, preferences);
    }

    /// <summary>
    /// Verifies that a file saved before an option existed loads that option's default.
    /// </summary>
    [Fact]
    public void Missing_option_loads_its_default()
    {
        // Arrange
        Directory.CreateDirectory(directory);
        File.WriteAllText(FilePath, """{ "showUnseenSpecies": true }""");
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.True(preferences.ShowUnseenSpecies);
        Assert.False(preferences.ShowAllSpeciesData);
        Assert.False(preferences.ShowSpeciesGrid);
        Assert.True(preferences.CheckForUpdatesOnStartup);
        Assert.Null(preferences.SkippedVersion);
    }

    /// <summary>
    /// Verifies that the update options are saved and loaded.
    /// </summary>
    [Fact]
    public void Update_options_load_in_a_new_store()
    {
        // Arrange
        var saved = new UserPreferences(ShowUnseenSpecies: false, CheckForUpdatesOnStartup: false, SkippedVersion: "0.2.0");
        new JsonUserPreferencesStore(FilePath).Save(saved);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(saved, preferences);
        Assert.False(preferences.CheckForUpdatesOnStartup);
        Assert.Equal("0.2.0", preferences.SkippedVersion);
    }

    /// <summary>
    /// Verifies that the grid view choice is saved and loaded.
    /// </summary>
    [Fact]
    public void Species_grid_option_loads_in_a_new_store()
    {
        // Arrange
        var saved = new UserPreferences(ShowUnseenSpecies: false, ShowSpeciesGrid: true);
        new JsonUserPreferencesStore(FilePath).Save(saved);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(saved, preferences);
        Assert.True(preferences.ShowSpeciesGrid);
    }

    /// <summary>
    /// Verifies that the recent saves are saved and loaded in order.
    /// </summary>
    [Fact]
    public void Recent_saves_load_in_a_new_store()
    {
        // Arrange
        var saved = new UserPreferences(ShowUnseenSpecies: false, RecentSaves: [@"C:\Saves\emerald.sav", "/home/player/saves/black.sav"]);
        new JsonUserPreferencesStore(FilePath).Save(saved);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(saved, preferences);
    }

    /// <summary>
    /// Verifies that the saves added to the player's games are saved and loaded in order, and that they were shown last.
    /// </summary>
    [Fact]
    public void Added_saves_load_in_a_new_store()
    {
        // Arrange
        var saved = new UserPreferences(
            ShowUnseenSpecies: false,
            RecentSaves: [@"C:\Saves\emerald.sav"],
            CollectionSaves: ["/home/player/saves/gold.sav", @"C:\Saves\emerald.sav"],
            ShowAllMyGames: true);
        new JsonUserPreferencesStore(FilePath).Save(saved);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(saved, preferences);
        Assert.Equal(["/home/player/saves/gold.sav", @"C:\Saves\emerald.sav"], preferences.CollectionSaves);
        Assert.True(preferences.ShowAllMyGames);
    }

    /// <summary>
    /// Verifies that a file saved before added saves existed, or with empty entries, loads only real paths.
    /// </summary>
    [Theory]
    [InlineData("""{ "showUnseenSpecies": true }""", new string[0])]
    [InlineData("""{ "collectionSaves": ["", null, "/saves/gold.sav"] }""", new[] { "/saves/gold.sav" })]
    public void Added_saves_skip_missing_and_empty_entries(string content, string[] expected)
    {
        // Arrange
        Directory.CreateDirectory(directory);
        File.WriteAllText(FilePath, content);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(expected, preferences.CollectionSaves);
    }

    /// <summary>
    /// Verifies that the games chosen for saves load in a new store.
    /// </summary>
    [Fact]
    public void Chosen_games_load_in_a_new_store()
    {
        // Arrange
        var saved = new UserPreferences(
            ShowUnseenSpecies: false,
            SaveGames: new Dictionary<string, SaveGame> { ["GameBoyAdvance/FireRedLeafGreen/1/RED"] = SaveGame.LeafGreen });
        new JsonUserPreferencesStore(FilePath).Save(saved);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(saved, preferences);
        Assert.Equal(SaveGame.LeafGreen, preferences.SaveGames["GameBoyAdvance/FireRedLeafGreen/1/RED"]);
    }

    /// <summary>
    /// Verifies that a chosen game that isn't a known game is left out.
    /// </summary>
    [Fact]
    public void Unknown_chosen_games_are_left_out()
    {
        // Arrange
        Directory.CreateDirectory(directory);
        File.WriteAllText(FilePath, """{ "saveGames": { "a": "Pearl", "b": "Stadium", "c": "7", "d": null } }""");
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        var entry = Assert.Single(preferences.SaveGames);
        Assert.Equal("a", entry.Key);
        Assert.Equal(SaveGame.Pearl, entry.Value);
    }

    /// <summary>
    /// Verifies that the chosen theme loads in a new store.
    /// </summary>
    [Theory]
    [InlineData(AppTheme.Light)]
    [InlineData(AppTheme.Dark)]
    public void Theme_loads_in_a_new_store(AppTheme theme)
    {
        // Arrange
        var saved = new UserPreferences(ShowUnseenSpecies: false, Theme: theme);
        new JsonUserPreferencesStore(FilePath).Save(saved);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(saved, preferences);
        Assert.Equal(theme, preferences.Theme);
    }

    /// <summary>
    /// Verifies that a missing or unknown theme loads the system theme.
    /// </summary>
    [Theory]
    [InlineData("""{ "showUnseenSpecies": true }""")]
    [InlineData("""{ "theme": "Sepia" }""")]
    [InlineData("""{ "theme": "2" }""")]
    [InlineData("""{ "theme": null }""")]
    public void Missing_or_unknown_theme_loads_the_system_theme(string content)
    {
        // Arrange
        Directory.CreateDirectory(directory);
        File.WriteAllText(FilePath, content);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(AppTheme.System, preferences.Theme);
    }

    /// <summary>
    /// Verifies that the chosen interface size loads in a new store.
    /// </summary>
    [Fact]
    public void Interface_size_loads_in_a_new_store()
    {
        // Arrange
        var saved = new UserPreferences(ShowUnseenSpecies: false, InterfaceSize: InterfaceSize.ExtraLarge);
        new JsonUserPreferencesStore(FilePath).Save(saved);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(saved, preferences);
        Assert.Equal(InterfaceSize.ExtraLarge, preferences.InterfaceSize);
    }

    /// <summary>
    /// Verifies that a missing or unknown interface size loads the normal size.
    /// </summary>
    [Theory]
    [InlineData("""{ "showUnseenSpecies": true }""")]
    [InlineData("""{ "interfaceSize": "Huge" }""")]
    [InlineData("""{ "interfaceSize": "2" }""")]
    public void Missing_or_unknown_interface_size_loads_the_normal_size(string content)
    {
        // Arrange
        Directory.CreateDirectory(directory);
        File.WriteAllText(FilePath, content);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(InterfaceSize.Normal, preferences.InterfaceSize);
    }

    /// <summary>
    /// Verifies that a file saved before recent saves existed, or with empty entries, loads only real paths.
    /// </summary>
    [Theory]
    [InlineData("""{ "showUnseenSpecies": true }""", new string[0])]
    [InlineData("""{ "recentSaves": ["", null, "/saves/red.sav"] }""", new[] { "/saves/red.sav" })]
    public void Recent_saves_skip_missing_and_empty_entries(string content, string[] expected)
    {
        // Arrange
        Directory.CreateDirectory(directory);
        File.WriteAllText(FilePath, content);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(expected, preferences.RecentSaves);
    }

    /// <summary>
    /// Verifies that saving again replaces the previous preferences and leaves no temporary files.
    /// </summary>
    [Fact]
    public void Saving_again_replaces_previous_preferences()
    {
        // Arrange
        var store = new JsonUserPreferencesStore(FilePath);
        store.Save(new UserPreferences(ShowUnseenSpecies: true));

        // Act
        store.Save(new UserPreferences(ShowUnseenSpecies: false));

        // Assert
        Assert.False(store.Load().ShowUnseenSpecies);
        Assert.Equal([FilePath], Directory.GetFiles(directory));
    }

    /// <summary>
    /// Verifies that an invalid file loads the default preferences instead of failing.
    /// </summary>
    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{ \"showUnseenSpecies\": \"yes\" }")]
    public void Invalid_file_loads_default_preferences(string content)
    {
        // Arrange
        Directory.CreateDirectory(directory);
        File.WriteAllText(FilePath, content);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var preferences = store.Load();

        // Assert
        Assert.Equal(UserPreferences.Default, preferences);
    }

    /// <summary>
    /// Verifies that a save that can't be written doesn't throw.
    /// </summary>
    [Fact]
    public void Failed_save_does_not_throw()
    {
        // Arrange
        Directory.CreateDirectory(FilePath);
        var store = new JsonUserPreferencesStore(FilePath);

        // Act
        var exception = Record.Exception(() => store.Save(new UserPreferences(ShowUnseenSpecies: true)));

        // Assert
        Assert.Null(exception);
        Assert.Equal(UserPreferences.Default, store.Load());
        Assert.Empty(Directory.GetFiles(directory));
    }
}
