using FullDex.Application;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the list of recently opened saves that the recent saves menu shows and the next launch reopens.
/// </summary>
public sealed class RecentSavesViewTests
{
    /// <summary>
    /// Verifies that the remembered saves load from the preferences, the latest first.
    /// </summary>
    [Fact]
    public void Saved_recent_saves_load_from_preferences()
    {
        // Arrange
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(false, RecentSaves: [Rooted("b.sav"), Rooted("a.sav")]));

        // Act
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), preferencesStore: preferencesStore);

        // Assert
        Assert.True(viewModel.RecentSaves.HasSaves);
        Assert.Equal(Rooted("b.sav"), viewModel.RecentSaves.LastPath);
        Assert.Equal([Rooted("b.sav"), Rooted("a.sav")], viewModel.RecentSaves.Paths);
    }

    /// <summary>
    /// Verifies that opening a save moves it to the top and saves the list with the display options.
    /// </summary>
    [Fact]
    public void Remembering_a_save_moves_it_to_the_top_and_saves_it()
    {
        // Arrange
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(true, RecentSaves: [Rooted("b.sav"), Rooted("a.sav")]));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), preferencesStore: preferencesStore);

        // Act
        viewModel.RecentSaves.Remember(Rooted("a.sav"));

        // Assert
        Assert.Equal([Rooted("a.sav"), Rooted("b.sav")], viewModel.RecentSaves.Paths);
        preferencesStore.Received(1).Save(new UserPreferences(true, RecentSaves: [Rooted("a.sav"), Rooted("b.sav")]));
    }

    /// <summary>
    /// Verifies that saving the recent saves keeps the saves added to the player's games.
    /// </summary>
    [Fact]
    public void Remembering_a_save_keeps_the_added_saves()
    {
        // Arrange
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(false, CollectionSaves: [Rooted("red.sav"), Rooted("gold.sav")]));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), preferencesStore: preferencesStore);

        // Act
        viewModel.RecentSaves.Remember(Rooted("a.sav"));

        // Assert
        preferencesStore.Received(1).Save(new UserPreferences(
            false,
            RecentSaves: [Rooted("a.sav")],
            CollectionSaves: [Rooted("red.sav"), Rooted("gold.sav")]));
    }

    /// <summary>
    /// Verifies that reopening the save already at the top doesn't save the preferences again.
    /// </summary>
    [Fact]
    public void Remembering_the_latest_save_again_changes_nothing()
    {
        // Arrange
        var changes = 0;
        var recentSaves = new RecentSavesViewModel([Rooted("a.sav")], () => changes++);

        // Act
        recentSaves.Remember(Rooted("a.sav"));

        // Assert
        Assert.Equal([Rooted("a.sav")], recentSaves.Paths);
        Assert.Equal(0, changes);
    }

    /// <summary>
    /// Verifies that the same file spelled with the other directory separator isn't listed twice.
    /// </summary>
    [Fact]
    public void Same_file_with_other_separators_is_listed_once()
    {
        // Arrange
        var path = Rooted("a.sav");
        var otherSpelling = path.Replace(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var recentSaves = new RecentSavesViewModel([otherSpelling, Rooted("b.sav")], () => { });

        // Act
        recentSaves.Remember(Rooted("b.sav"));
        recentSaves.Remember(path);

        // Assert
        Assert.Equal([path, Rooted("b.sav")], recentSaves.Paths);
    }

    /// <summary>
    /// Verifies that the list keeps only the latest saves.
    /// </summary>
    [Fact]
    public void List_forgets_the_oldest_save_beyond_its_capacity()
    {
        // Arrange
        var paths = Enumerable.Range(1, RecentSavesViewModel.Capacity).Select(number => Rooted($"{number}.sav")).ToArray();
        var recentSaves = new RecentSavesViewModel(paths, () => { });

        // Act
        recentSaves.Remember(Rooted("new.sav"));

        // Assert
        Assert.Equal(RecentSavesViewModel.Capacity, recentSaves.Saves.Count);
        Assert.Equal(Rooted("new.sav"), recentSaves.LastPath);
        Assert.DoesNotContain(paths[^1], recentSaves.Paths);
    }

    /// <summary>
    /// Verifies that a forgotten save leaves the list.
    /// </summary>
    [Fact]
    public void Forgetting_a_save_removes_it()
    {
        // Arrange
        var changes = 0;
        var recentSaves = new RecentSavesViewModel([Rooted("a.sav"), Rooted("b.sav")], () => changes++);

        // Act
        recentSaves.Forget(Rooted("a.sav"));
        recentSaves.Forget(Rooted("missing.sav"));

        // Assert
        Assert.Equal([Rooted("b.sav")], recentSaves.Paths);
        Assert.Equal(1, changes);
    }

    /// <summary>
    /// Verifies that a menu item shows the file name once, without its folder, until the save is read.
    /// </summary>
    [Fact]
    public void Menu_item_shows_only_the_file_name_until_the_save_is_read()
    {
        // Arrange
        var path = Rooted("emerald.sav");

        // Act
        var save = new RecentSaveViewModel(path);

        // Assert
        Assert.Equal("emerald.sav", save.Title);
        Assert.Empty(save.Detail);
        Assert.Equal("emerald.sav", save.AccessibleName);
    }

    private static string Rooted(string fileName) => Path.Combine(Path.GetTempPath(), "saves", fileName);
}
