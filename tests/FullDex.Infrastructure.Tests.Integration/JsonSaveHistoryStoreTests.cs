using FullDex.Application;
using FullDex.Domain;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies that each save's progress is saved to and loaded from a JSON file.
/// </summary>
public sealed class JsonSaveHistoryStoreTests : IDisposable
{
    private static readonly SaveIdentity Rosa = new(SaveFileKind.NintendoDs, GameFamily.Black2White2, "Rosa", 12345);
    private static readonly SaveIdentity Nate = new(SaveFileKind.NintendoDs, GameFamily.Black2White2, "Nate", 12345);

    private readonly string directory = Path.Combine(Path.GetTempPath(), "FullDexTests", Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(directory, "save-history.json");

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
    /// Verifies that a save that hasn't been read before has no history.
    /// </summary>
    [Fact]
    public void Missing_file_has_no_history()
    {
        // Arrange
        var store = new JsonSaveHistoryStore(FilePath);

        // Act
        var progress = store.Load(Rosa);

        // Assert
        Assert.Null(progress);
    }

    /// <summary>
    /// Verifies that saved progress loads in a new store, as on the next launch, for that save only.
    /// </summary>
    [Fact]
    public void Saved_progress_loads_in_a_new_store_for_that_save_only()
    {
        // Arrange
        new JsonSaveHistoryStore(FilePath).Save(Rosa, CreateProgress(seen: [1, 2, 4], caught: [1]));
        new JsonSaveHistoryStore(FilePath).Save(Nate, CreateProgress(seen: [7], caught: [7]));
        var store = new JsonSaveHistoryStore(FilePath);

        // Act
        var progress = store.Load(Rosa);

        // Assert
        Assert.NotNull(progress);
        Assert.Equal(649, progress.TotalSpecies);
        Assert.Equal([1, 2, 4], progress.SeenSpecies.Order());
        Assert.Equal([1], progress.CaughtSpecies);
        Assert.Equal(3, progress.SeenCount);
        Assert.Equal(1, progress.CaughtCount);
    }

    /// <summary>
    /// Verifies that saving again replaces the save's previous progress and leaves no temporary files.
    /// </summary>
    [Fact]
    public void Saving_again_replaces_previous_progress()
    {
        // Arrange
        var store = new JsonSaveHistoryStore(FilePath);
        store.Save(Rosa, CreateProgress(seen: [1], caught: []));

        // Act
        store.Save(Rosa, CreateProgress(seen: [1, 2], caught: [2]));

        // Assert
        Assert.Equal([2], store.Load(Rosa)!.CaughtSpecies);
        Assert.Equal([FilePath], Directory.GetFiles(directory));
    }

    /// <summary>
    /// Verifies that an invalid file has no history instead of failing.
    /// </summary>
    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{ "NintendoDs/Black2White2/12345/Rosa": null }""")]
    [InlineData("""{ "NintendoDs/Black2White2/12345/Rosa": { "totalSpecies": 0 } }""")]
    public void Invalid_file_has_no_history(string content)
    {
        // Arrange
        Directory.CreateDirectory(directory);
        File.WriteAllText(FilePath, content);
        var store = new JsonSaveHistoryStore(FilePath);

        // Act
        var progress = store.Load(Rosa);

        // Assert
        Assert.Null(progress);
    }

    /// <summary>
    /// Verifies that a history that can't be written doesn't throw.
    /// </summary>
    [Fact]
    public void Failed_save_does_not_throw()
    {
        // Arrange
        Directory.CreateDirectory(FilePath);
        var store = new JsonSaveHistoryStore(FilePath);

        // Act
        var exception = Record.Exception(() => store.Save(Rosa, CreateProgress(seen: [1], caught: [1])));

        // Assert
        Assert.Null(exception);
        Assert.Null(store.Load(Rosa));
    }

    private static PokedexProgress CreateProgress(int[] seen, int[] caught) =>
        new(seen.Length, caught.Length, 649, seen.ToHashSet(), caught.ToHashSet());
}
