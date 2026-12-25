using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies adding saves to the player's games from the save menu, and the combined Pokédex of All my games.
/// </summary>
public sealed class MyGamesViewTests
{
    private static readonly SaveIdentity Red = new(SaveFileKind.GameBoyAdvance, GameFamily.FireRedLeafGreen, "Red", 11111);
    private static readonly SaveIdentity Rosa = new(SaveFileKind.NintendoDs, GameFamily.BlackWhite, "Rosa", 22222);

    /// <summary>
    /// Verifies that the open save can be added to the player's games, and that the added saves are saved.
    /// </summary>
    [Fact]
    public void Adding_the_open_save_remembers_it()
    {
        // Arrange
        var store = Substitute.For<IUserPreferencesStore>();
        store.Load().Returns(UserPreferences.Default);
        var viewModel = CreateViewModel(store);
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red));
        viewModel.SetSavePath(Rooted("red.sav"));

        // Act
        var couldAdd = viewModel.CanAddToMyGames;
        viewModel.AddToMyGames();

        // Assert
        Assert.True(couldAdd);
        Assert.False(viewModel.CanAddToMyGames);
        Assert.True(viewModel.CanRemoveFromMyGames);
        Assert.Equal([Rooted("red.sav")], viewModel.MyGames.Paths);
        store.Received(1).Save(Arg.Is<UserPreferences>(preferences => preferences.CollectionSaves.SequenceEqual(new[] { Rooted("red.sav") })));
    }

    /// <summary>
    /// Verifies that the open save can be removed from the player's games.
    /// </summary>
    [Fact]
    public void Removing_the_open_save_forgets_it()
    {
        // Arrange
        var viewModel = CreateViewModel(PreferencesWith(Rooted("red.sav"), Rooted("white.sav")));
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red));
        viewModel.SetSavePath(Rooted("red.sav"));

        // Act
        viewModel.RemoveFromMyGames();

        // Assert
        Assert.Equal([Rooted("white.sav")], viewModel.MyGames.Paths);
        Assert.True(viewModel.CanAddToMyGames);
        Assert.False(viewModel.HasAllMyGames);
    }

    /// <summary>
    /// Verifies that a save without a local path can't be added.
    /// </summary>
    [Fact]
    public void Save_without_a_path_cannot_be_added()
    {
        // Arrange
        var viewModel = CreateViewModel(PreferencesWith());

        // Act
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red));

        // Assert
        Assert.False(viewModel.CanAddToMyGames);
        Assert.False(viewModel.CanRemoveFromMyGames);
    }

    /// <summary>
    /// Verifies that the menu offers All my games with two added saves, and lists each file once.
    /// </summary>
    [Fact]
    public void Menu_offers_all_my_games_with_two_added_saves()
    {
        // Arrange
        var store = PreferencesWith(Rooted("red.sav"), Rooted("white.sav"));
        store.Load().Returns(new UserPreferences(
            false,
            RecentSaves: [Rooted("red.sav"), Rooted("white.sav"), Rooted("gold.sav")],
            CollectionSaves: [Rooted("red.sav"), Rooted("white.sav")]));
        var viewModel = CreateViewModel(store);

        // Act
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red));
        viewModel.SetSavePath(Rooted("red.sav"));

        // Assert
        Assert.True(viewModel.HasAllMyGames);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.SaveCountFormat, 2), viewModel.MyGamesCountText);
        Assert.Equal([Rooted("white.sav")], viewModel.OtherMyGames.Select(save => save.Path));
        Assert.Equal([Rooted("gold.sav")], viewModel.OtherRecentSaves.Select(save => save.Path));
    }

    /// <summary>
    /// Verifies that All my games shows one National Pokédex with the species of every save.
    /// </summary>
    [Fact]
    public void All_my_games_combines_the_saves()
    {
        // Arrange
        var viewModel = CreateViewModel(PreferencesWith(Rooted("red.sav"), Rooted("white.sav")));
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red));
        viewModel.SetSavePath(Rooted("red.sav"));

        // Act
        var shown = viewModel.ShowAllMyGames(
        [
            (Rooted("red.sav"), CreateResult(GameFamily.FireRedLeafGreen, caught: [1, 4], total: 386, Red)),
            (Rooted("white.sav"), CreateResult(GameFamily.BlackWhite, caught: [4, 495], total: 649, Rosa))
        ]);

        // Assert
        Assert.True(shown);
        Assert.True(viewModel.ShowsAllMyGames);
        Assert.Equal(649, viewModel.ViewTotal);
        Assert.Equal(3, viewModel.CaughtCount);
        Assert.Equal(UiText.AllMyGames, viewModel.SaveTitle);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.SaveCountFormat, 2), viewModel.SaveDetail);
        Assert.False(viewModel.HasSavePath);
        Assert.True(viewModel.HasNavigation);
        Assert.False(viewModel.HasRegionalPokedex);
        Assert.False(viewModel.CanAddToMyGames);
        Assert.False(viewModel.CanRemoveFromMyGames);
        Assert.Equal([Rooted("red.sav"), Rooted("white.sav")], viewModel.OtherMyGames.Select(save => save.Path));
    }

    /// <summary>
    /// Verifies that All my games shows no gains since the last session, because each save keeps its own history.
    /// </summary>
    [Fact]
    public void All_my_games_shows_no_gains_and_records_no_history()
    {
        // Arrange
        var history = Substitute.For<ISaveHistoryStore>();
        history.Load(Red).Returns(new PokedexProgress(0, 0, 386, new HashSet<int>(), new HashSet<int>()));
        var viewModel = CreateViewModel(PreferencesWith(Rooted("red.sav"), Rooted("white.sav")), history);
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red));
        history.ClearReceivedCalls();

        // Act
        viewModel.ShowAllMyGames(
        [
            (Rooted("red.sav"), CreateResult(GameFamily.FireRedLeafGreen, caught: [1, 4], total: 386, Red)),
            (Rooted("white.sav"), CreateResult(GameFamily.BlackWhite, caught: [495], total: 649, Rosa))
        ]);

        // Assert
        Assert.False(viewModel.HasCaughtChange);
        Assert.Empty(viewModel.ChangeSinceLastSession);
        history.DidNotReceiveWithAnyArgs().Save(default!, default!);
    }

    /// <summary>
    /// Verifies that the species take their data from the game of the most recent generation.
    /// </summary>
    [Fact]
    public void All_my_games_uses_the_data_of_the_latest_generation()
    {
        // Arrange
        var gameData = Substitute.For<ISpeciesGameDataProvider>();
        var viewModel = CreateViewModel(PreferencesWith(Rooted("red.sav"), Rooted("white.sav")), gameDataProvider: gameData);

        // Act
        viewModel.ShowAllMyGames(
        [
            (Rooted("red.sav"), CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red)),
            (Rooted("white.sav"), CreateResult(GameFamily.BlackWhite, caught: [495], total: 649, Rosa))
        ]);

        // Assert
        gameData.Received().GetTypes(1, GameFamily.BlackWhite);
        gameData.DidNotReceive().GetTypes(Arg.Any<int>(), GameFamily.FireRedLeafGreen);
        Assert.Equal([SpeciesGoal.InMyGames], viewModel.Planner.Goals.Select(goal => goal.Goal));
    }

    /// <summary>
    /// Verifies that no save means All my games isn't shown.
    /// </summary>
    [Fact]
    public void All_my_games_is_not_shown_without_a_save()
    {
        // Arrange
        var viewModel = CreateViewModel(PreferencesWith(Rooted("red.sav"), Rooted("white.sav")));

        // Act
        var shown = viewModel.ShowAllMyGames([]);

        // Assert
        Assert.False(shown);
        Assert.False(viewModel.ShowsAllMyGames);
    }

    /// <summary>
    /// Verifies that a save read again updates the combined species without tagging them "NEW".
    /// </summary>
    [Fact]
    public void Reloading_a_save_updates_all_my_games_without_new_tags()
    {
        // Arrange
        var viewModel = CreateViewModel(PreferencesWith(Rooted("red.sav"), Rooted("white.sav")));
        viewModel.ShowAllMyGames(
        [
            (Rooted("red.sav"), CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red)),
            (Rooted("white.sav"), CreateResult(GameFamily.BlackWhite, caught: [495], total: 649, Rosa))
        ]);
        viewModel.Filters.SearchText = "Species 7";
        var search = viewModel.Filters.SearchText;

        // Act
        viewModel.ReloadMyGamesSave(Rooted("red.sav"), CreateResult(GameFamily.FireRedLeafGreen, caught: [1, 7], total: 386, Red));

        // Assert
        Assert.Equal(3, viewModel.CaughtCount);
        Assert.Equal(search, viewModel.Filters.SearchText);
        var row = viewModel.Species.Single(species => species.SpeciesId == 7);
        Assert.True(row.IsCaught);
        Assert.False(row.IsNewlyCaught);
    }

    /// <summary>
    /// Verifies that opening a save leaves All my games.
    /// </summary>
    [Fact]
    public void Opening_a_save_leaves_all_my_games()
    {
        // Arrange
        var viewModel = CreateViewModel(PreferencesWith(Rooted("red.sav"), Rooted("white.sav")));
        viewModel.ShowAllMyGames(
        [
            (Rooted("red.sav"), CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red)),
            (Rooted("white.sav"), CreateResult(GameFamily.BlackWhite, caught: [495], total: 649, Rosa))
        ]);

        // Act
        viewModel.ShowProgress(CreateResult(GameFamily.BlackWhite, caught: [495], total: 649, Rosa));
        viewModel.SetSavePath(Rooted("white.sav"));

        // Assert
        Assert.False(viewModel.ShowsAllMyGames);
        Assert.True(viewModel.HasNavigation);
        Assert.Equal("Rosa", viewModel.SaveTitle);
        Assert.Equal(1, viewModel.CaughtCount);
        Assert.True(viewModel.CanRemoveFromMyGames);
        Assert.Equal([Rooted("red.sav")], viewModel.OtherMyGames.Select(save => save.Path));
    }

    /// <summary>
    /// Verifies that the combined Collection screen lists the Pokémon of every save, each place after its save's name.
    /// </summary>
    [Fact]
    public void All_my_games_collection_names_the_save_before_each_place()
    {
        // Arrange
        var viewModel = CreateViewModel(PreferencesWith(Rooted("red.sav"), Rooted("white.sav")));
        var red = CreateResult(GameFamily.FireRedLeafGreen, caught: [4], total: 386, Red) with { Game = SaveGame.LeafGreen };
        var white = CreateResult(GameFamily.BlackWhite, caught: [4], total: 649, Rosa) with { Game = SaveGame.White };

        // Act
        viewModel.ShowAllMyGames(
        [
            (Rooted("red.sav"), red with { Progress = red.Progress with { StoredPokemon = [new(4, 0, StoragePlace.Box, 2, 7)] } }),
            (Rooted("white.sav"), white with { Progress = white.Progress with { StoredPokemon = [new(4, 0, StoragePlace.Party)] } })
        ]);
        viewModel.ShowsCollection = true;
        var row = viewModel.Collection.Rows.Single(row => row.SpeciesId == 4);

        // Assert
        Assert.True(viewModel.ShowsCollection);
        Assert.Equal(2, row.OwnedCount);
        var culture = CultureInfo.CurrentCulture;
        var leafGreen = UiText.Get("GameLeafGreen");
        var whiteName = UiText.Get("GameWhite");
        Assert.Equal(
            string.Join(
                " · ",
                string.Format(culture, UiText.CollectionSavePlaceShortFormat, leafGreen, string.Format(culture, UiText.BoxDefaultNameFormat, 3)),
                string.Format(culture, UiText.CollectionSavePlaceShortFormat, whiteName, UiText.CollectionPlaceParty)),
            row.PlacesText);
        Assert.Equal(
            [
                string.Format(culture, UiText.CollectionSavePlaceFormat, leafGreen, string.Format(culture, UiText.BoxDefaultNameFormat, 3)),
                string.Format(culture, UiText.CollectionSavePlaceFormat, whiteName, UiText.WhereParty)
            ],
            row.Places.Select(place => place.Title));
    }

    /// <summary>
    /// Verifies that the combined Collection screen says none of the player's games holds a caught species.
    /// </summary>
    [Fact]
    public void All_my_games_collection_says_no_game_holds_a_caught_species()
    {
        // Arrange
        var viewModel = CreateViewModel(PreferencesWith(Rooted("red.sav"), Rooted("white.sav")));

        // Act
        viewModel.ShowAllMyGames(
        [
            (Rooted("red.sav"), CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red)),
            (Rooted("white.sav"), CreateResult(GameFamily.BlackWhite, caught: [495], total: 649, Rosa))
        ]);
        var row = viewModel.Collection.Rows.Single(row => row.SpeciesId == 1);

        // Assert
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiText.CollectionCaughtNotHeldInMyGamesFormat, "Species 1"),
            row.NotOwnedNote);
    }

    /// <summary>
    /// Verifies that the Collection screen stays shown when All my games opens.
    /// </summary>
    [Fact]
    public void Collection_screen_stays_shown_when_all_my_games_opens()
    {
        // Arrange
        var viewModel = CreateViewModel(PreferencesWith(Rooted("red.sav"), Rooted("white.sav")));
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red));
        viewModel.ShowsCollection = true;

        // Act
        viewModel.ShowAllMyGames(
        [
            (Rooted("red.sav"), CreateResult(GameFamily.FireRedLeafGreen, caught: [1], total: 386, Red)),
            (Rooted("white.sav"), CreateResult(GameFamily.BlackWhite, caught: [495], total: 649, Rosa))
        ]);

        // Assert
        Assert.True(viewModel.ShowsCollection);
        Assert.Equal(649, viewModel.Collection.Rows.Count);
    }

    private static MainWindowViewModel CreateViewModel(
        IUserPreferencesStore store,
        ISaveHistoryStore? history = null,
        ISpeciesGameDataProvider? gameDataProvider = null)
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        return new MainWindowViewModel(names, preferencesStore: store, saveHistoryStore: history, gameDataProvider: gameDataProvider)
        {
            SpeciesInfoDownloadDelay = TimeSpan.Zero
        };
    }

    private static IUserPreferencesStore PreferencesWith(params string[] added)
    {
        var store = Substitute.For<IUserPreferencesStore>();
        store.Load().Returns(new UserPreferences(false, CollectionSaves: added));
        return store;
    }

    private static SaveFileReadResult CreateResult(GameFamily family, int[] caught, int total, SaveIdentity identity) => new(
        identity.Kind,
        new PokedexProgress(caught.Length, caught.Length, total, caught.ToHashSet(), caught.ToHashSet()),
        family,
        Identity: identity);

    private static string Rooted(string fileName) => Path.Combine(Path.GetTempPath(), "saves", fileName);
}
