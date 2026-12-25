using FullDex.Application;

namespace FullDex.Infrastructure;

/// <summary>
/// Identifies the desktop operating systems whose emulator save folders FullDex knows.
/// </summary>
public enum DesktopSystem
{
    /// <summary>
    /// Microsoft Windows.
    /// </summary>
    Windows,

    /// <summary>
    /// Apple macOS.
    /// </summary>
    MacOS,

    /// <summary>
    /// Linux, including SteamOS on the Steam Deck.
    /// </summary>
    Linux
}

/// <summary>
/// Describes a folder where an emulator keeps its saves.
/// </summary>
/// <param name="Emulator">The emulator's name, such as "RetroArch".</param>
/// <param name="Path">The folder's local path.</param>
public sealed record EmulatorSaveFolder(string Emulator, string Path);

/// <summary>
/// Finds candidate saves in the save folders of common emulators.
/// </summary>
/// <remarks>
/// <para>
/// Only emulators that keep saves in a fixed folder are covered: RetroArch, Citra and its successors Lime3DS and
/// Azahar, OpenEmu on macOS, and EmuDeck on Linux and the Steam Deck. mGBA, VisualBoyAdvance-M, melonDS, and DeSmuME
/// write saves next to the game by default, so their saves can't be found without knowing where the games are.
/// </para>
/// <para>
/// A candidate is a <c>.sav</c>, <c>.srm</c>, or <c>.dsv</c> file, or a Nintendo 3DS <c>main</c> save file, between 8
/// KiB and 2 MiB. The files aren't read here, so the caller still checks each one is a supported save.
/// </para>
/// </remarks>
public sealed class EmulatorSaveLocator : ISaveFileLocator
{
    private const long MinimumSize = 8 * 1024;
    private const long MaximumSize = 2 * 1024 * 1024;
    private const int MaximumCandidates = 200;
    private const string NintendoDsFolder = "Nintendo 3DS";

    private static readonly HashSet<string> SaveExtensions = new(StringComparer.OrdinalIgnoreCase) { ".sav", ".srm", ".dsv" };

    private readonly IReadOnlyList<EmulatorSaveFolder> folders;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmulatorSaveLocator"/> class.
    /// </summary>
    /// <param name="folders">The folders to search. Folders that don't exist are skipped.</param>
    public EmulatorSaveLocator(IEnumerable<EmulatorSaveFolder> folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        this.folders = folders.ToArray();
    }

    /// <summary>
    /// Creates a locator for the emulator save folders of the computer FullDex runs on.
    /// </summary>
    /// <returns>The locator.</returns>
    public static EmulatorSaveLocator ForCurrentSystem()
    {
        var system = OperatingSystem.IsWindows() ? DesktopSystem.Windows
            : OperatingSystem.IsMacOS() ? DesktopSystem.MacOS
            : DesktopSystem.Linux;
        return new EmulatorSaveLocator(GetFolders(
            system,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)));
    }

    /// <summary>
    /// Gets the save folders of common emulators on an operating system.
    /// </summary>
    /// <param name="system">The operating system.</param>
    /// <param name="home">The user's home folder.</param>
    /// <param name="applicationData">The user's roaming application data folder, which Windows uses.</param>
    /// <returns>The folders, which may not exist.</returns>
    public static IReadOnlyList<EmulatorSaveFolder> GetFolders(DesktopSystem system, string home, string applicationData)
    {
        ArgumentNullException.ThrowIfNull(home);
        ArgumentNullException.ThrowIfNull(applicationData);

        return system switch
        {
            DesktopSystem.Windows =>
            [
                new("RetroArch", Path.Combine(applicationData, "RetroArch", "saves")),
                new("RetroArch", Path.Combine(Path.GetPathRoot(applicationData) ?? @"C:\", "RetroArch-Win64", "saves")),
                new("Citra", Path.Combine(applicationData, "Citra", "sdmc", NintendoDsFolder)),
                new("Lime3DS", Path.Combine(applicationData, "Lime3DS", "sdmc", NintendoDsFolder)),
                new("Azahar", Path.Combine(applicationData, "Azahar", "sdmc", NintendoDsFolder))
            ],
            DesktopSystem.MacOS =>
            [
                new("RetroArch", Path.Combine(home, "Library", "Application Support", "RetroArch", "saves")),
                new("RetroArch", Path.Combine(home, "Documents", "RetroArch", "saves")),
                new("OpenEmu", Path.Combine(home, "Library", "Application Support", "OpenEmu")),
                new("Citra", Path.Combine(home, "Library", "Application Support", "Citra", "sdmc", NintendoDsFolder)),
                new("Lime3DS", Path.Combine(home, "Library", "Application Support", "Lime3DS", "sdmc", NintendoDsFolder)),
                new("Azahar", Path.Combine(home, "Library", "Application Support", "Azahar", "sdmc", NintendoDsFolder))
            ],
            DesktopSystem.Linux =>
            [
                new("RetroArch", Path.Combine(home, ".config", "retroarch", "saves")),
                new("RetroArch", Path.Combine(home, ".var", "app", "org.libretro.RetroArch", "config", "retroarch", "saves")),
                new("Citra", Path.Combine(home, ".local", "share", "citra-emu", "sdmc", NintendoDsFolder)),
                new("Citra", Path.Combine(home, ".var", "app", "org.citra_emu.citra", "data", "citra-emu", "sdmc", NintendoDsFolder)),
                new("Lime3DS", Path.Combine(home, ".local", "share", "lime3ds-emu", "sdmc", NintendoDsFolder)),
                new("Azahar", Path.Combine(home, ".local", "share", "azahar-emu", "sdmc", NintendoDsFolder)),
                new("Azahar", Path.Combine(home, ".var", "app", "org.azahar_emu.Azahar", "data", "azahar-emu", "sdmc", NintendoDsFolder)),
                new("EmuDeck", Path.Combine(home, "Emulation", "saves"))
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(system), system, "The operating system is not supported.")
        };
    }

    /// <inheritdoc />
    public IReadOnlyList<SaveFileCandidate> FindCandidates(CancellationToken cancellationToken = default)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            MaxRecursionDepth = 10,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint
        };
        var candidates = new Dictionary<string, SaveFileCandidate>(
            OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
        foreach (var folder in folders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!Directory.Exists(folder.Path))
            {
                continue;
            }

            try
            {
                foreach (var file in new DirectoryInfo(folder.Path).EnumerateFiles("*", options))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (IsCandidate(file) && !candidates.ContainsKey(file.FullName))
                    {
                        candidates[file.FullName] = new SaveFileCandidate(file.FullName, folder.Emulator, file.LastWriteTimeUtc);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                // A folder that can't be read only hides its saves.
            }
        }

        return candidates.Values
            .OrderByDescending(candidate => candidate.LastWriteTimeUtc)
            .Take(MaximumCandidates)
            .ToArray();
    }

    private static bool IsCandidate(FileInfo file)
    {
        // Citra keeps each game's save as a "main" file in the game's data folder.
        var isSave = SaveExtensions.Contains(file.Extension)
            || (file.Name == "main" && file.Directory?.Parent?.Name == "data");
        return isSave && file.Length is >= MinimumSize and <= MaximumSize;
    }
}
