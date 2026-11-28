using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Describes one save found in an emulator's save folder.
/// </summary>
/// <param name="Path">The save's local path.</param>
/// <param name="Emulator">The name of the emulator whose folder holds the save.</param>
internal sealed record FoundSaveViewModel(string Path, string Emulator)
{
    /// <summary>
    /// Gets the button text: the file name, followed by the emulator.
    /// </summary>
    public string Label => string.Format(
        CultureInfo.CurrentCulture,
        UiText.FoundSaveFormat,
        System.IO.Path.GetFileName(Path),
        Emulator);

    /// <summary>
    /// Gets the name, emulator, and folder that assistive technologies announce for the save.
    /// </summary>
    public string AccessibleName => string.Format(
        CultureInfo.CurrentCulture,
        UiText.FoundSaveAccessibleNameFormat,
        System.IO.Path.GetFileName(Path),
        Emulator,
        System.IO.Path.GetDirectoryName(Path));
}

/// <summary>
/// Finds the saves that common emulators keep in their save folders, for players who haven't opened a save yet.
/// </summary>
internal sealed class FoundSavesViewModel : ObservableObject
{
    /// <summary>
    /// The number of saves the welcome card lists.
    /// </summary>
    public const int Capacity = 6;

    // Reading is cheap, but a folder of other games' saves shouldn't keep the disk busy, so only the newest are read.
    private const int CandidatesToRead = 24;

    private IReadOnlyList<FoundSaveViewModel> saves = [];

    /// <summary>
    /// Gets the supported saves found, the most recently written first.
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
    /// Gets a value indicating whether any supported save was found.
    /// </summary>
    public bool HasSaves => Saves.Count > 0;

    /// <summary>
    /// Searches the emulator save folders and keeps the candidates that read as supported saves.
    /// </summary>
    /// <param name="locator">The locator of candidate files.</param>
    /// <param name="isSupportedSave">Reads a candidate and returns whether it's a supported save.</param>
    /// <param name="cancellationToken">The token used to cancel the search.</param>
    /// <returns>A task that completes when the saves are listed.</returns>
    public async Task FindAsync(
        ISaveFileLocator locator,
        Func<string, CancellationToken, Task<bool>> isSupportedSave,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(locator);
        ArgumentNullException.ThrowIfNull(isSupportedSave);

        var candidates = await Task.Run(() => locator.FindCandidates(cancellationToken), cancellationToken);
        var found = new List<FoundSaveViewModel>();
        foreach (var candidate in candidates.Take(CandidatesToRead))
        {
            if (await isSupportedSave(candidate.Path, cancellationToken))
            {
                found.Add(new FoundSaveViewModel(candidate.Path, candidate.Emulator));
                if (found.Count == Capacity)
                {
                    break;
                }
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        Saves = found;
    }
}
