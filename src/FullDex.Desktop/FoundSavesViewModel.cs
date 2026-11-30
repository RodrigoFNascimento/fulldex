using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Describes one save card on the welcome screen: a recent save, or a save found in an emulator's save folder.
/// </summary>
/// <param name="Path">The save's local path.</param>
/// <param name="Emulator">The name of the emulator whose folder holds the save, or <see langword="null"/> for a recent save.</param>
/// <param name="Kind">The save's platform.</param>
/// <param name="Game">The save's game, for example "FireRed or LeafGreen".</param>
/// <param name="LastWriteTimeUtc">When the save was last written, in UTC.</param>
internal sealed record FoundSaveViewModel(string Path, string? Emulator, SaveFileKind Kind, string Game, DateTime LastWriteTimeUtc)
{
    /// <summary>
    /// Gets the platform's short name on the card's cartridge label, for example "GBA".
    /// </summary>
    public string PlatformLabel => PlatformDisplayNames.GetShort(Kind);

    /// <summary>
    /// Gets the save's file name.
    /// </summary>
    public string FileName => System.IO.Path.GetFileName(Path);

    /// <summary>
    /// Gets where the save comes from: the emulator, or that it was opened recently.
    /// </summary>
    public string Source => Emulator ?? UiText.RecentSaveSource;

    /// <summary>
    /// Gets when the save was last written, for example "Saved 30/11/2026 10:54".
    /// </summary>
    public string WrittenText => string.Format(
        CultureInfo.CurrentCulture,
        UiText.FoundSaveWrittenFormat,
        LastWriteTimeUtc.ToLocalTime());

    /// <summary>
    /// Gets what assistive technologies announce for the card: the file, game, source, date, and folder.
    /// </summary>
    public string AccessibleName => string.Format(
        CultureInfo.CurrentCulture,
        UiText.FoundSaveAccessibleNameFormat,
        FileName,
        Game,
        Source,
        WrittenText,
        System.IO.Path.GetDirectoryName(Path));
}

/// <summary>
/// Lists the saves the welcome screen offers as cards: the recent saves that still read, then the saves that common
/// emulators keep in their save folders.
/// </summary>
internal sealed class FoundSavesViewModel : ObservableObject
{
    /// <summary>
    /// The number of saves the welcome screen lists.
    /// </summary>
    public const int Capacity = 6;

    // Reading is cheap, but a folder of other games' saves shouldn't keep the disk busy, so only the newest are read.
    private const int CandidatesToRead = 24;

    private IReadOnlyList<FoundSaveViewModel> saves = [];

    /// <summary>
    /// Gets the saves listed, the recent saves first and then the found saves, the most recently written first.
    /// </summary>
    public IReadOnlyList<FoundSaveViewModel> Saves
    {
        get => saves;
        private set
        {
            if (SetProperty(ref saves, value))
            {
                OnPropertyChanged(nameof(HasSaves));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether any save is listed.
    /// </summary>
    public bool HasSaves => Saves.Count > 0;

    /// <summary>
    /// Reads the recent saves, searches the emulator save folders, and keeps the files that read as supported saves.
    /// </summary>
    /// <param name="recentPaths">The recent saves' paths, the latest first.</param>
    /// <param name="locator">The locator of candidate files.</param>
    /// <param name="readSave">Reads a file and returns the save, or <see langword="null"/> when it isn't a supported save.</param>
    /// <param name="cancellationToken">The token used to cancel the search.</param>
    /// <returns>A task that completes when the saves are listed.</returns>
    public async Task FindAsync(
        IReadOnlyList<string> recentPaths,
        ISaveFileLocator locator,
        Func<string, CancellationToken, Task<SaveFileReadResult?>> readSave,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recentPaths);
        ArgumentNullException.ThrowIfNull(locator);
        ArgumentNullException.ThrowIfNull(readSave);

        var candidates = await Task.Run(
            () =>
            {
                var recent = recentPaths
                    .Where(File.Exists)
                    .Select(path => (Path: path, Emulator: (string?)null, Written: File.GetLastWriteTimeUtc(path)));
                var found = locator.FindCandidates(cancellationToken)
                    .Take(CandidatesToRead)
                    .Select(candidate => (candidate.Path, Emulator: (string?)candidate.Emulator, Written: candidate.LastWriteTimeUtc));
                return recent.Concat(found).DistinctBy(candidate => candidate.Path, RecentSavesViewModel.PathComparer).ToArray();
            },
            cancellationToken);

        var culture = CultureInfo.CurrentCulture;
        var listed = new List<FoundSaveViewModel>();
        foreach (var (path, emulator, written) in candidates)
        {
            if (await readSave(path, cancellationToken) is { } save)
            {
                var game = GameDisplayNames.Describe(save.Kind, save.Family, save.Game, culture);
                listed.Add(new FoundSaveViewModel(path, emulator, save.Kind, game, written));
                if (listed.Count == Capacity)
                {
                    break;
                }
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        Saves = listed;
    }
}
