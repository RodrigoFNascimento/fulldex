using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies the log of unexpected errors.
/// </summary>
public sealed class ErrorLogTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), $"fulldex-{Guid.NewGuid():N}");

    private string LogPath => Path.Combine(directory, "data", "error-log.txt");

    /// <summary>
    /// Removes the test's folder.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Verifies that each error is added with the version, and without the home folder's path.
    /// </summary>
    [Fact]
    public void Adds_errors_without_the_home_folder()
    {
        // Arrange
        var log = new ErrorLog(LogPath, "1.2.3", directory);

        // Act
        log.Write(new InvalidOperationException("first"), closesApp: false);
        log.Write(new IOException($"No file {Path.Combine(directory, "a.sav")}"), closesApp: false);

        // Assert
        var text = File.ReadAllText(LogPath);
        Assert.Contains("FullDex 1.2.3", text);
        Assert.Contains("first", text);
        Assert.Contains($"No file ~{Path.DirectorySeparatorChar}a.sav", text);
        Assert.DoesNotContain(directory, text);
    }

    /// <summary>
    /// Verifies that only an error that closes the app is reported as a crash, and only once.
    /// </summary>
    [Fact]
    public void Reports_a_crash_once()
    {
        // Arrange
        var log = new ErrorLog(LogPath, "1.2.3", directory);

        // Act
        log.Write(new InvalidOperationException(), closesApp: false);
        var afterError = log.TakeCrash();
        log.Write(new InvalidOperationException(), closesApp: true);
        var afterCrash = log.TakeCrash();
        var afterwards = log.TakeCrash();

        // Assert
        Assert.False(afterError);
        Assert.True(afterCrash);
        Assert.False(afterwards);
    }

    /// <summary>
    /// Verifies that a full log starts over.
    /// </summary>
    [Fact]
    public void Starts_over_when_full()
    {
        // Arrange
        var log = new ErrorLog(LogPath, "1.2.3", directory);
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
        File.WriteAllText(LogPath, new string('x', (int)ErrorLog.MaximumLength));

        // Act
        log.Write(new InvalidOperationException("latest"), closesApp: false);

        // Assert
        var text = File.ReadAllText(LogPath);
        Assert.Contains("latest", text);
        Assert.DoesNotContain("xxx", text);
    }

    /// <summary>
    /// Verifies that a log that can't be written doesn't raise another error.
    /// </summary>
    [Fact]
    public void Ignores_a_log_that_cannot_be_written()
    {
        // Arrange
        Directory.CreateDirectory(LogPath);
        var log = new ErrorLog(LogPath, "1.2.3", directory);

        // Act
        var failure = Record.Exception(() => log.Write(new InvalidOperationException(), closesApp: true));

        // Assert
        Assert.Null(failure);
    }
}
