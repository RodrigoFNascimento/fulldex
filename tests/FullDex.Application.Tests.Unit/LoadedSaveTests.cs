using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Application.Tests.Unit;

/// <summary>
/// Tests the opened save's game choice, save history, and reload rules.
/// </summary>
public sealed class LoadedSaveTests
{
    private static readonly SaveIdentity Trainer = new(SaveFileKind.GameBoyAdvance, GameFamily.FireRedLeafGreen, "Red", 31415);

    /// <summary>
    /// Verifies that a save that doesn't record its game uses the game the player chose for it earlier.
    /// </summary>
    [Fact]
    public void Open_uses_the_remembered_game_when_the_save_does_not_record_its_game()
    {
        // Arrange
        var result = CreateResult(GameFamily.FireRedLeafGreen, game: null, Trainer, caught: []);
        var chosenGames = new Dictionary<string, SaveGame> { [Trainer.Key] = SaveGame.LeafGreen };

        // Act
        var save = LoadedSave.Open(result, chosenGames, historyStore: null);

        // Assert
        Assert.Equal([SaveGame.FireRed, SaveGame.LeafGreen], save.GameChoices);
        Assert.Equal(SaveGame.LeafGreen, save.ChosenGame);
        Assert.Equal(SaveGame.LeafGreen, save.Game);
    }

    /// <summary>
    /// Verifies that a remembered game that isn't one of the save's choices is ignored.
    /// </summary>
    [Fact]
    public void Open_ignores_a_remembered_game_of_another_family()
    {
        // Arrange
        var result = CreateResult(GameFamily.FireRedLeafGreen, game: null, Trainer, caught: []);
        var chosenGames = new Dictionary<string, SaveGame> { [Trainer.Key] = SaveGame.Ruby };

        // Act
        var save = LoadedSave.Open(result, chosenGames, historyStore: null);

        // Assert
        Assert.Null(save.ChosenGame);
        Assert.Null(save.Game);
    }

    /// <summary>
    /// Verifies that a save that records its game offers no choice and ignores a remembered one.
    /// </summary>
    [Fact]
    public void Open_ignores_a_remembered_game_when_the_save_records_its_game()
    {
        // Arrange
        var identity = Trainer with { Family = GameFamily.BlackWhite, Kind = SaveFileKind.NintendoDs };
        var result = CreateResult(GameFamily.BlackWhite, SaveGame.White, identity, caught: []);
        var chosenGames = new Dictionary<string, SaveGame> { [identity.Key] = SaveGame.Black };

        // Act
        var save = LoadedSave.Open(result, chosenGames, historyStore: null);

        // Assert
        Assert.Empty(save.GameChoices);
        Assert.Null(save.ChosenGame);
        Assert.Equal(SaveGame.White, save.Game);
    }

    /// <summary>
    /// Verifies that opening a save loads the earlier session's progress and records the new one.
    /// </summary>
    [Fact]
    public void Open_loads_the_last_session_and_records_the_read()
    {
        // Arrange
        var earlier = CreateProgress(caught: [1]);
        var history = Substitute.For<ISaveHistoryStore>();
        history.Load(Trainer).Returns(earlier);
        var result = CreateResult(GameFamily.FireRedLeafGreen, game: null, Trainer, caught: [1, 4]);

        // Act
        var save = LoadedSave.Open(result, new Dictionary<string, SaveGame>(), history);

        // Assert
        Assert.Same(earlier, save.LastSessionProgress);
        history.Received(1).Save(Trainer, result.Progress);
    }

    /// <summary>
    /// Verifies that opening the same save again keeps the earlier session's progress instead of the read just
    /// recorded.
    /// </summary>
    [Fact]
    public void Open_keeps_the_last_session_of_the_same_save()
    {
        // Arrange
        var earlier = CreateProgress(caught: [1]);
        var history = Substitute.For<ISaveHistoryStore>();
        history.Load(Trainer).Returns(earlier, CreateProgress(caught: [1, 4]));
        var chosenGames = new Dictionary<string, SaveGame>();
        var first = LoadedSave.Open(CreateResult(GameFamily.FireRedLeafGreen, null, Trainer, caught: [1, 4]), chosenGames, history);

        // Act
        var second = LoadedSave.Open(CreateResult(GameFamily.FireRedLeafGreen, null, Trainer, caught: [1, 4, 7]), chosenGames, history, first);

        // Assert
        Assert.Same(earlier, second.LastSessionProgress);
        history.Received(1).Load(Trainer);
    }

    /// <summary>
    /// Verifies that a save without an identity keeps no history.
    /// </summary>
    [Fact]
    public void Open_keeps_no_history_without_an_identity()
    {
        // Arrange
        var history = Substitute.For<ISaveHistoryStore>();
        var result = CreateResult(GameFamily.FireRedLeafGreen, game: null, identity: null, caught: [1]);

        // Act
        var save = LoadedSave.Open(result, new Dictionary<string, SaveGame>(), history);

        // Assert
        Assert.Null(save.LastSessionProgress);
        history.DidNotReceiveWithAnyArgs().Save(default!, default!);
    }

    /// <summary>
    /// Verifies that a new read of the same save replaces the latest read and is recorded.
    /// </summary>
    [Fact]
    public void Reload_replaces_the_read_of_the_same_save()
    {
        // Arrange
        var history = Substitute.For<ISaveHistoryStore>();
        var save = LoadedSave.Open(CreateResult(GameFamily.FireRedLeafGreen, null, Trainer, caught: [1]), new Dictionary<string, SaveGame>(), history);
        var reread = CreateResult(GameFamily.FireRedLeafGreen, null, Trainer, caught: [1, 4]);

        // Act
        var isSame = save.IsSameSave(reread);
        save.Reload(reread);

        // Assert
        Assert.True(isSame);
        Assert.Same(reread, save.Result);
        history.Received(1).Save(Trainer, reread.Progress);
    }

    /// <summary>
    /// Verifies that a read of another trainer's save isn't treated as the same save.
    /// </summary>
    [Fact]
    public void Reload_rejects_another_save()
    {
        // Arrange
        var save = LoadedSave.Open(CreateResult(GameFamily.FireRedLeafGreen, null, Trainer, caught: [1]), new Dictionary<string, SaveGame>(), historyStore: null);
        var other = CreateResult(GameFamily.FireRedLeafGreen, null, Trainer with { TrainerId = 27182 }, caught: [1]);

        // Act
        var isSame = save.IsSameSave(other);
        var exception = Record.Exception(() => save.Reload(other));

        // Assert
        Assert.False(isSame);
        Assert.IsType<ArgumentException>(exception);
    }

    /// <summary>
    /// Verifies that choosing a game changes the save's game only when the choice changes.
    /// </summary>
    [Fact]
    public void ChooseGame_reports_whether_the_choice_changed()
    {
        // Arrange
        var save = LoadedSave.Open(CreateResult(GameFamily.FireRedLeafGreen, null, Trainer, caught: []), new Dictionary<string, SaveGame>(), historyStore: null);

        // Act
        var first = save.ChooseGame(SaveGame.FireRed);
        var again = save.ChooseGame(SaveGame.FireRed);

        // Assert
        Assert.True(first);
        Assert.False(again);
        Assert.Equal(SaveGame.FireRed, save.Game);
    }

    /// <summary>
    /// Verifies that a game outside the save's choices is rejected.
    /// </summary>
    [Fact]
    public void ChooseGame_rejects_a_game_outside_the_choices()
    {
        // Arrange
        var save = LoadedSave.Open(CreateResult(GameFamily.FireRedLeafGreen, null, Trainer, caught: []), new Dictionary<string, SaveGame>(), historyStore: null);

        // Act
        var exception = Record.Exception(() => save.ChooseGame(SaveGame.Emerald));

        // Assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
    }

    /// <summary>
    /// Verifies that the changes since the last session count newly seen and newly caught species among those asked
    /// for.
    /// </summary>
    [Fact]
    public void CountChangesSinceLastSession_counts_the_new_species()
    {
        // Arrange
        var history = Substitute.For<ISaveHistoryStore>();
        history.Load(Trainer).Returns(CreateProgress(caught: [1], seen: [4]));
        var result = CreateResult(GameFamily.FireRedLeafGreen, null, Trainer, caught: [1, 4, 7], seen: [10, 25]);
        var save = LoadedSave.Open(result, new Dictionary<string, SaveGame>(), history);

        // Act
        var change = save.CountChangesSinceLastSession([1, 4, 7, 10]);

        // Assert
        Assert.Equal(new SessionProgressChange(Seen: 2, Caught: 2), change);
    }

    private static SaveFileReadResult CreateResult(
        GameFamily family,
        SaveGame? game,
        SaveIdentity? identity,
        IReadOnlyCollection<int> caught,
        IReadOnlyCollection<int>? seen = null) =>
        new(SaveFileKind.GameBoyAdvance, CreateProgress(caught, seen), family, game, identity);

    // As in the saves, every caught species is also seen.
    private static PokedexProgress CreateProgress(IReadOnlyCollection<int> caught, IReadOnlyCollection<int>? seen = null)
    {
        var seenSet = caught.Concat(seen ?? []).ToHashSet();
        return new PokedexProgress(seenSet.Count, caught.Count, 386, seenSet, caught.ToHashSet());
    }
}
