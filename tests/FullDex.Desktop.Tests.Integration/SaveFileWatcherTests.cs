using Xunit;

namespace FullDex.Desktop.Tests.Integration;

/// <summary>
/// Verifies that the save watcher reports a change once the writes to the save have settled.
/// </summary>
public sealed class SaveFileWatcherTests : IDisposable
{
    private static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly string directory = Path.Combine(Path.GetTempPath(), "FullDexTests", Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Creates the temporary directory.
    /// </summary>
    public SaveFileWatcherTests()
    {
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(SavePath, [0]);
    }

    private string SavePath => Path.Combine(directory, "game.sav");

    /// <summary>
    /// Removes the temporary directory.
    /// </summary>
    public void Dispose() => Directory.Delete(directory, recursive: true);

    /// <summary>
    /// Verifies that several quick writes, as an emulator writing in chunks makes, are reported once.
    /// </summary>
    [Fact]
    public async Task Writes_in_chunks_are_reported_once()
    {
        // Arrange
        var changes = 0;
        var reported = new TaskCompletionSource();
        using var watcher = new SaveFileWatcher(SavePath, SettleDelay, () =>
        {
            Interlocked.Increment(ref changes);
            reported.TrySetResult();
        });

        // Act
        for (var chunk = 0; chunk < 5; chunk++)
        {
            await File.AppendAllTextAsync(SavePath, "chunk", TestContext.Current.CancellationToken);
        }

        await reported.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        await Task.Delay(SettleDelay * 3, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(1, Volatile.Read(ref changes));
    }

    /// <summary>
    /// Verifies that a temporary file renamed over the save is reported.
    /// </summary>
    [Fact]
    public async Task Temporary_file_renamed_over_the_save_is_reported()
    {
        // Arrange
        var reported = new TaskCompletionSource();
        using var watcher = new SaveFileWatcher(SavePath, SettleDelay, () => reported.TrySetResult());
        var temporaryPath = Path.Combine(directory, "game.sav.tmp");
        await File.WriteAllBytesAsync(temporaryPath, [1, 2, 3], TestContext.Current.CancellationToken);

        // Act
        File.Move(temporaryPath, SavePath, overwrite: true);

        // Assert
        await reported.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Verifies that an event that leaves the save's size and last write time as they were isn't reported.
    /// </summary>
    [Fact]
    public async Task Unchanged_save_is_not_reported()
    {
        // Arrange
        var changes = 0;
        var temporaryPath = Path.Combine(directory, "game.sav.tmp");
        await File.WriteAllBytesAsync(temporaryPath, [0], TestContext.Current.CancellationToken);
        File.SetLastWriteTimeUtc(temporaryPath, File.GetLastWriteTimeUtc(SavePath));
        using var watcher = new SaveFileWatcher(SavePath, SettleDelay, () => Interlocked.Increment(ref changes));

        // Act
        // The rename raises an event in one step, so the watcher never sees a stamp that differs from the original.
        File.Move(temporaryPath, SavePath, overwrite: true);
        await Task.Delay(SettleDelay * 3, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, Volatile.Read(ref changes));
    }

    /// <summary>
    /// Verifies that changes to other files in the folder aren't reported.
    /// </summary>
    [Fact]
    public async Task Other_files_are_ignored()
    {
        // Arrange
        var changes = 0;
        using var watcher = new SaveFileWatcher(SavePath, SettleDelay, () => Interlocked.Increment(ref changes));

        // Act
        await File.WriteAllTextAsync(Path.Combine(directory, "other.sav"), "other", TestContext.Current.CancellationToken);
        await Task.Delay(SettleDelay * 3, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, Volatile.Read(ref changes));
    }
}
