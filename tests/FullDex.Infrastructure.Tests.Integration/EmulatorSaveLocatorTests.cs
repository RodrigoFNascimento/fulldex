using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies that candidate saves are found in emulator save folders.
/// </summary>
public sealed class EmulatorSaveLocatorTests : IDisposable
{
    private const int SaveSize = 0x8000;

    private readonly string directory = Path.Combine(Path.GetTempPath(), "FullDexTests", Guid.NewGuid().ToString("N"));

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
    /// Verifies that save files are found by extension and size, and other files are skipped.
    /// </summary>
    [Fact]
    public void Finds_save_files_by_extension_and_size()
    {
        // Arrange
        var saves = Path.Combine(directory, "retroarch", "saves");
        var emerald = CreateFile(Path.Combine(saves, "Pokemon Emerald.srm"), SaveSize);
        var black = CreateFile(Path.Combine(saves, "nds", "Pokemon Black.dsv"), 0x80000);
        CreateFile(Path.Combine(saves, "notes.txt"), SaveSize);
        CreateFile(Path.Combine(saves, "tiny.sav"), 16);
        var locator = new EmulatorSaveLocator([new EmulatorSaveFolder("RetroArch", saves)]);

        // Act
        var candidates = locator.FindCandidates(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([black, emerald], candidates.Select(candidate => candidate.Path).Order());
        Assert.All(candidates, candidate => Assert.Equal("RetroArch", candidate.Emulator));
    }

    /// <summary>
    /// Verifies that a Citra save, a file named main in a game's data folder, is found.
    /// </summary>
    [Fact]
    public void Finds_nintendo_3ds_main_saves()
    {
        // Arrange
        var sdmc = Path.Combine(directory, "Citra", "sdmc", "Nintendo 3DS");
        var title = Path.Combine(sdmc, new string('0', 32), new string('0', 32), "title", "00040000", "00055d00");
        var main = CreateFile(Path.Combine(title, "data", "00000001", "main"), 0x65600);
        CreateFile(Path.Combine(title, "content", "main"), 0x65600);
        var locator = new EmulatorSaveLocator([new EmulatorSaveFolder("Citra", sdmc)]);

        // Act
        var candidate = Assert.Single(locator.FindCandidates(TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal(main, candidate.Path);
        Assert.Equal("Citra", candidate.Emulator);
    }

    /// <summary>
    /// Verifies that the most recently written saves come first and missing folders are skipped.
    /// </summary>
    [Fact]
    public void Lists_recent_saves_first_and_skips_missing_folders()
    {
        // Arrange
        var saves = Path.Combine(directory, "saves");
        var older = CreateFile(Path.Combine(saves, "older.sav"), SaveSize);
        var newer = CreateFile(Path.Combine(saves, "newer.sav"), SaveSize);
        File.SetLastWriteTimeUtc(older, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(newer, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var locator = new EmulatorSaveLocator(
        [
            new EmulatorSaveFolder("Missing", Path.Combine(directory, "missing")),
            new EmulatorSaveFolder("EmuDeck", saves)
        ]);

        // Act
        var candidates = locator.FindCandidates(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([newer, older], candidates.Select(candidate => candidate.Path));
    }

    /// <summary>
    /// Verifies the emulator save folders of each operating system.
    /// </summary>
    [Fact]
    public void Each_operating_system_has_emulator_save_folders()
    {
        // Arrange
        var home = Path.Combine(directory, "home");
        var applicationData = Path.Combine(directory, "AppData", "Roaming");

        // Act
        var windows = EmulatorSaveLocator.GetFolders(DesktopSystem.Windows, home, applicationData);
        var macOS = EmulatorSaveLocator.GetFolders(DesktopSystem.MacOS, home, applicationData);
        var linux = EmulatorSaveLocator.GetFolders(DesktopSystem.Linux, home, applicationData);

        // Assert
        Assert.Contains(new EmulatorSaveFolder("RetroArch", Path.Combine(applicationData, "RetroArch", "saves")), windows);
        Assert.Contains(macOS, folder => folder.Emulator == "OpenEmu");
        Assert.Contains(new EmulatorSaveFolder("EmuDeck", Path.Combine(home, "Emulation", "saves")), linux);
        Assert.All(macOS.Concat(linux), folder => Assert.StartsWith(home, folder.Path, StringComparison.Ordinal));
    }

    private static string CreateFile(string path, int size)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[size]);
        return new FileInfo(path).FullName;
    }
}
