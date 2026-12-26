using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Integration;

/// <summary>
/// Verifies opening saves from disk, and reading them again when they change, without a window. The saves are text files
/// that list the caught species, for example "1,4", and any other text reads as a malformed save.
/// </summary>
public sealed class SaveSessionTests : IDisposable
{
    private static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(20);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly string directory = Path.Combine(Path.GetTempPath(), "FullDexTests", Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Creates the temporary directory.
    /// </summary>
    public SaveSessionTests() => Directory.CreateDirectory(directory);

    /// <summary>
    /// Removes the temporary directory.
    /// </summary>
    public void Dispose() => Directory.Delete(directory, recursive: true);

    /// <summary>
    /// Verifies that opening a save shows it, remembers it, and watches it.
    /// </summary>
    [Fact]
    public async Task Opening_a_save_shows_remembers_and_watches_it()
    {
        // Arrange
        var path = WriteSave("red.sav", "1,4");
        var viewModel = CreateViewModel();
        using var session = CreateSession(viewModel);

        // Act
        await session.OpenPathAsync(path, forgetWhenMissing: false);

        // Assert
        Assert.Equal(2, viewModel.CaughtCount);
        Assert.Equal(path, viewModel.SavePath);
        Assert.Equal([path], viewModel.RecentSaves.Paths);
        Assert.True(viewModel.IsWatchingSave);
        Assert.Equal(Format(UiText.LoadedSaveFormat, PlatformDisplayNames.Get(SaveFileKind.GameBoyAdvance)), viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies that a file without a local path is shown but neither remembered nor watched.
    /// </summary>
    [Fact]
    public async Task Save_without_a_local_path_is_shown_only()
    {
        // Arrange
        var path = WriteSave("red.sav", "1,4");
        var viewModel = CreateViewModel();
        using var session = CreateSession(viewModel);

        // Act
        await session.OpenAsync("red.sav", null, () => Task.FromResult<Stream>(File.OpenRead(path)));

        // Assert
        Assert.Equal(2, viewModel.CaughtCount);
        Assert.False(viewModel.HasSavePath);
        Assert.Empty(viewModel.RecentSaves.Paths);
        Assert.False(viewModel.IsWatchingSave);
    }

    /// <summary>
    /// Verifies that a missing save leaves the recent saves only when it was chosen from them.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Missing_save_is_forgotten_only_when_asked(bool forgetWhenMissing)
    {
        // Arrange
        var path = Path.Combine(directory, "gone.sav");
        var viewModel = CreateViewModel(recent: [path]);
        using var session = CreateSession(viewModel);

        // Act
        await session.OpenPathAsync(path, forgetWhenMissing);

        // Assert
        Assert.False(viewModel.HasProgress);
        Assert.Equal(forgetWhenMissing ? [] : [path], viewModel.RecentSaves.Paths);
        Assert.Equal(
            Format(forgetWhenMissing ? UiText.RecentSaveRemovedFormat : UiText.SaveFileNotFoundFormat, "gone.sav"),
            viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies that a file that isn't a save shows the diagnostic and keeps the open save.
    /// </summary>
    [Fact]
    public async Task Malformed_file_keeps_the_open_save()
    {
        // Arrange
        var path = WriteSave("red.sav", "1,4");
        var broken = WriteSave("broken.sav", "broken");
        var viewModel = CreateViewModel();
        using var session = CreateSession(viewModel);
        await session.OpenPathAsync(path, forgetWhenMissing: false);

        // Act
        await session.OpenPathAsync(broken, forgetWhenMissing: false);

        // Assert
        Assert.True(viewModel.HasDiagnostic);
        Assert.Equal(path, viewModel.SavePath);
        Assert.Equal(2, viewModel.CaughtCount);
        Assert.Equal([path], viewModel.RecentSaves.Paths);
        Assert.True(viewModel.IsWatchingSave);
    }

    /// <summary>
    /// Verifies that a file another program keeps locked says what to do, and keeps the open save.
    /// </summary>
    [Fact]
    public async Task File_that_cannot_be_opened_says_what_to_do()
    {
        // Arrange
        var path = WriteSave("red.sav", "1,4");
        var viewModel = CreateViewModel();
        using var session = CreateSession(viewModel);
        await session.OpenPathAsync(path, forgetWhenMissing: false);

        // Act
        await session.OpenAsync("locked.sav", null, () => Task.FromException<Stream>(new IOException("The file is locked.")));

        // Assert
        Assert.Equal(Format(UiText.DiagnosticOpenFailedTitleFormat, "locked.sav"), viewModel.DiagnosticTitle);
        Assert.Equal($"{UiText.DiagnosticReadText} {UiText.DiagnosticKeepsSave}", viewModel.DiagnosticText);
        Assert.Equal(path, viewModel.SavePath);
    }

    /// <summary>
    /// Verifies that a save written while it's open is read again, with its new catches.
    /// </summary>
    [Fact]
    public async Task Changed_save_is_reloaded()
    {
        // Arrange
        var path = WriteSave("red.sav", "1,4");
        var viewModel = CreateViewModel();
        using var session = CreateSession(viewModel);
        await session.OpenPathAsync(path, forgetWhenMissing: false);
        var reloaded = WaitForStatusAsync(viewModel, Format(UiText.SaveReloadedWithCatchesFormat, "red.sav", 1));

        // Act
        WriteSave("red.sav", "1,4,7");
        await reloaded;

        // Assert
        Assert.Equal(3, viewModel.CaughtCount);
        Assert.True(viewModel.Species.Single(row => row.SpeciesId == 7).IsNewlyCaught);
    }

    /// <summary>
    /// Verifies that a change that never reads as a save keeps the last version that could be read.
    /// </summary>
    [Fact]
    public async Task Change_that_cannot_be_read_keeps_the_last_version()
    {
        // Arrange
        var path = WriteSave("red.sav", "1,4");
        var viewModel = CreateViewModel();
        using var session = CreateSession(viewModel);
        await session.OpenPathAsync(path, forgetWhenMissing: false);
        var failed = WaitForStatusAsync(viewModel, Format(UiText.SaveReloadFailedFormat, "red.sav"));

        // Act
        WriteSave("red.sav", "broken");
        await failed;

        // Assert
        Assert.Equal(2, viewModel.CaughtCount);
        Assert.False(viewModel.HasDiagnostic);
    }

    /// <summary>
    /// Verifies that All my games combines the saves that can be read and names the others.
    /// </summary>
    [Fact]
    public async Task All_my_games_names_the_saves_left_out()
    {
        // Arrange
        var red = WriteSave("red.sav", "1,4");
        var blue = WriteSave("blue.sav", "4,7");
        var broken = WriteSave("broken.sav", "broken");
        var viewModel = CreateViewModel(added: [red, blue, broken]);
        using var session = CreateSession(viewModel);

        // Act
        await session.OpenAllMyGamesAsync();

        // Assert
        Assert.True(viewModel.ShowsAllMyGames);
        Assert.Equal(3, viewModel.CaughtCount);
        Assert.True(viewModel.IsWatchingSave);
        Assert.Equal(
            $"{Format(UiText.ShowingAllMyGamesFormat, 2)} {Format(UiText.MyGamesLeftOutFormat, "broken.sav")}",
            viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies that several files chosen together join the saves added before, and that only the first is remembered as
    /// recent.
    /// </summary>
    [Fact]
    public async Task Several_files_are_added_to_my_games_and_shown_combined()
    {
        // Arrange
        var green = WriteSave("green.sav", "9");
        var red = WriteSave("red.sav", "1,4");
        var blue = WriteSave("blue.sav", "4,7");
        var viewModel = CreateViewModel(recent: [green], added: [green]);
        using var session = CreateSession(viewModel);

        // Act
        await session.OpenFilesAsync([Choose(red), Choose(blue)]);

        // Assert
        Assert.True(viewModel.ShowsAllMyGames);
        Assert.Equal(4, viewModel.CaughtCount);
        Assert.Equal([green, red, blue], viewModel.MyGames.Paths);
        Assert.Equal([red, green], viewModel.RecentSaves.Paths);
        Assert.True(viewModel.IsWatchingSave);
        Assert.Equal(Format(UiText.ShowingAllMyGamesFormat, 3), viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies that files that can't be added are named once and the others are shown, whether the file is malformed, has
    /// no local path, or was added before.
    /// </summary>
    [Fact]
    public async Task Several_files_name_the_ones_left_out()
    {
        // Arrange
        var red = WriteSave("red.sav", "1,4");
        var blue = WriteSave("blue.sav", "4,7");
        var broken = WriteSave("broken.sav", "broken");
        var addedBefore = WriteSave("before.sav", "broken");
        var viewModel = CreateViewModel(added: [addedBefore]);
        using var session = CreateSession(viewModel);

        // Act
        await session.OpenFilesAsync(
            [Choose(broken), Choose(red), Choose(addedBefore), Choose(blue), Choose(red) with { Name = "remote.sav", Path = null }]);

        // Assert
        Assert.Equal([addedBefore, red, blue], viewModel.MyGames.Paths);
        Assert.Equal(3, viewModel.CaughtCount);
        var leftOut = string.Join(UiText.ListSeparator, "broken.sav", "remote.sav", "before.sav");
        Assert.Equal(
            $"{Format(UiText.ShowingAllMyGamesFormat, 2)} {Format(UiText.MyGamesLeftOutFormat, leftOut)}",
            viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies that the only readable save among several files opens on its own.
    /// </summary>
    [Fact]
    public async Task Several_files_open_a_single_save_when_only_one_can_be_read()
    {
        // Arrange
        var broken = WriteSave("broken.sav", "broken");
        var red = WriteSave("red.sav", "1,4");
        var viewModel = CreateViewModel();
        using var session = CreateSession(viewModel);

        // Act
        await session.OpenFilesAsync([Choose(broken), Choose(red)]);

        // Assert
        Assert.False(viewModel.ShowsAllMyGames);
        Assert.Equal(red, viewModel.SavePath);
        Assert.Empty(viewModel.MyGames.Paths);
        Assert.False(viewModel.HasDiagnostic);
        Assert.EndsWith(Format(UiText.MyGamesLeftOutFormat, "broken.sav"), viewModel.StatusMessage, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the window explains the first file, and keeps the open save, when none of several files can be read.
    /// </summary>
    [Fact]
    public async Task Several_files_explain_the_first_when_none_can_be_read()
    {
        // Arrange
        var red = WriteSave("red.sav", "1,4");
        var first = WriteSave("first.sav", "broken");
        var second = WriteSave("second.sav", "broken");
        var viewModel = CreateViewModel();
        using var session = CreateSession(viewModel);
        await session.OpenPathAsync(red, forgetWhenMissing: false);

        // Act
        await session.OpenFilesAsync([Choose(first), Choose(second)]);

        // Assert
        Assert.True(viewModel.HasDiagnostic);
        Assert.Contains("first.sav", viewModel.DiagnosticTitle, StringComparison.Ordinal);
        Assert.Equal(red, viewModel.SavePath);
        Assert.Empty(viewModel.MyGames.Paths);
    }

    /// <summary>
    /// Verifies that one chosen file opens as a single save and isn't added.
    /// </summary>
    [Fact]
    public async Task One_file_opens_as_a_single_save()
    {
        // Arrange
        var red = WriteSave("red.sav", "1,4");
        var viewModel = CreateViewModel();
        using var session = CreateSession(viewModel);

        // Act
        await session.OpenFilesAsync([Choose(red)]);

        // Assert
        Assert.Equal(red, viewModel.SavePath);
        Assert.Empty(viewModel.MyGames.Paths);
    }

    /// <summary>
    /// Verifies that the welcome screen lists the found saves when the last save is gone.
    /// </summary>
    [Fact]
    public async Task Resuming_lists_found_saves_when_the_last_save_is_missing()
    {
        // Arrange
        var found = WriteSave("found.sav", "1");
        var viewModel = CreateViewModel(recent: [Path.Combine(directory, "gone.sav")]);
        var locator = Substitute.For<ISaveFileLocator>();
        locator.FindCandidates(Arg.Any<CancellationToken>()).Returns([new SaveFileCandidate(found, "mGBA", DateTime.UtcNow)]);
        using var session = CreateSession(viewModel);

        // Act
        await session.ResumeAsync(locator);

        // Assert
        Assert.False(viewModel.HasProgress);
        Assert.Equal([found], viewModel.FoundSaves.Saves.Select(save => save.Path));
    }

    /// <summary>
    /// Verifies that the last save is reopened without searching for others.
    /// </summary>
    [Fact]
    public async Task Resuming_reopens_the_last_save()
    {
        // Arrange
        var path = WriteSave("red.sav", "1,4");
        var viewModel = CreateViewModel(recent: [path]);
        var locator = Substitute.For<ISaveFileLocator>();
        using var session = CreateSession(viewModel);

        // Act
        await session.ResumeAsync(locator);

        // Assert
        Assert.Equal(path, viewModel.SavePath);
        locator.DidNotReceive().FindCandidates(Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// Verifies that disposing the session, as closing the window does, stops watching.
    /// </summary>
    [Fact]
    public async Task Disposing_stops_watching()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var session = CreateSession(viewModel);
        await session.OpenPathAsync(WriteSave("red.sav", "1,4"), forgetWhenMissing: false);

        // Act
        session.Dispose();

        // Assert
        Assert.False(viewModel.IsWatchingSave);
    }

    private static ChosenFile Choose(string path) =>
        new(Path.GetFileName(path), path, () => Task.FromResult<Stream>(File.OpenRead(path)));

    private static string Format(string format, params object[] values) => string.Format(CultureInfo.CurrentCulture, format, values);

    private static async Task WaitForStatusAsync(MainWindowViewModel viewModel, string expected)
    {
        var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.StatusMessage) && viewModel.StatusMessage == expected)
            {
                shown.TrySetResult();
            }
        };
        await shown.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }

    private static SaveSession CreateSession(MainWindowViewModel viewModel)
    {
        var parser = Substitute.For<ISaveFileParser>();
        parser.ParseAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>()).Returns(callInfo => ParseAsync(callInfo.Arg<Stream>()));
        return new SaveSession(viewModel, new SaveFileReader(parser), action => action(), SettleDelay, RetryDelay);
    }

    private static async ValueTask<SaveFileReadResult> ParseAsync(Stream stream)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);
        var ids = (await reader.ReadToEndAsync()).Split(',').Select(text => int.TryParse(text, out var id) ? id : throw new InvalidDataException()).ToHashSet();
        return new(SaveFileKind.GameBoyAdvance, new PokedexProgress(ids.Count, ids.Count, 151, ids, ids), GameFamily.FireRedLeafGreen);
    }

    private static MainWindowViewModel CreateViewModel(string[]? recent = null, string[]? added = null)
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        var store = Substitute.For<IUserPreferencesStore>();
        store.Load().Returns(new UserPreferences(false, RecentSaves: recent, CollectionSaves: added));
        return new MainWindowViewModel(names, preferencesStore: store) { SpeciesInfoDownloadDelay = TimeSpan.Zero };
    }

    private string WriteSave(string name, string content)
    {
        var path = Path.Combine(directory, name);
        File.WriteAllText(path, content);
        return path;
    }
}
