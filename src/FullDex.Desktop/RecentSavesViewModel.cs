using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Describes one recently opened save in the recent saves menu of the select button.
/// </summary>
/// <param name="Path">The save's local path.</param>
internal sealed record RecentSaveViewModel(string Path)
{
    /// <summary>
    /// Gets the save's file name, the first line of its menu item.
    /// </summary>
    public string FileName => System.IO.Path.GetFileName(Path);

    /// <summary>
    /// Gets the folder that holds the save, the second line of its menu item.
    /// </summary>
    public string Folder => System.IO.Path.GetDirectoryName(Path) ?? string.Empty;

    /// <summary>
    /// Gets the name a screen reader announces for the menu item: the file name, followed by the folder that holds it.
    /// </summary>
    public string Label => string.Format(
        CultureInfo.CurrentCulture,
        UiText.RecentSaveFormat,
        System.IO.Path.GetFileName(Path),
        System.IO.Path.GetDirectoryName(Path));
}

/// <summary>
/// Keeps the list of recently opened saves, the latest first.
/// </summary>
internal sealed class RecentSavesViewModel : ObservableObject
{
    /// <summary>
    /// The number of saves the list remembers.
    /// </summary>
    public const int Capacity = 5;

    /// <summary>
    /// Compares save paths as the file system does: case-sensitively on Linux, and case-insensitively elsewhere.
    /// </summary>
    internal static readonly StringComparer PathComparer =
        OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    private readonly Action changed;
    private IReadOnlyList<RecentSaveViewModel> saves;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecentSavesViewModel"/> class.
    /// </summary>
    /// <param name="paths">The remembered paths, the latest first.</param>
    /// <param name="changed">Called after the list changes, so the paths can be saved.</param>
    public RecentSavesViewModel(IEnumerable<string> paths, Action changed)
    {
        ArgumentNullException.ThrowIfNull(paths);
        this.changed = changed ?? throw new ArgumentNullException(nameof(changed));
        saves = paths
            .Select(Normalize)
            .OfType<string>()
            .Distinct(PathComparer)
            .Take(Capacity)
            .Select(path => new RecentSaveViewModel(path))
            .ToArray();
    }

    /// <summary>
    /// Gets the recent saves, the latest first.
    /// </summary>
    public IReadOnlyList<RecentSaveViewModel> Saves
    {
        get => saves;
        private set
        {
            if (SetProperty(ref saves, value))
            {
                OnPropertyChanged(nameof(HasSaves));
                OnPropertyChanged(nameof(Paths));
                OnPropertyChanged(nameof(LastPath));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether any save is remembered.
    /// </summary>
    public bool HasSaves => Saves.Count > 0;

    /// <summary>
    /// Gets the remembered paths, the latest first.
    /// </summary>
    public IReadOnlyList<string> Paths => Saves.Select(save => save.Path).ToArray();

    /// <summary>
    /// Gets the path of the save opened last, or <see langword="null"/> when none is remembered.
    /// </summary>
    public string? LastPath => Saves.Count > 0 ? Saves[0].Path : null;

    /// <summary>
    /// Moves a save to the top of the list, adding it when it isn't there, and forgets the oldest beyond <see cref="Capacity"/>.
    /// </summary>
    /// <param name="path">The local path of the opened save.</param>
    public void Remember(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        path = Normalize(path) ?? path;
        if (Saves.Count > 0 && Saves[0].Path == path)
        {
            return;
        }

        Saves = Saves
            .Where(save => !PathComparer.Equals(save.Path, path))
            .Prepend(new RecentSaveViewModel(path))
            .Take(Capacity)
            .ToArray();
        changed();
    }

    /// <summary>
    /// Removes a save from the list, for example when its file no longer exists.
    /// </summary>
    /// <param name="path">The local path of the save.</param>
    public void Forget(string path)
    {
        path = Normalize(path) ?? path;
        var remaining = Saves.Where(save => !PathComparer.Equals(save.Path, path)).ToArray();
        if (remaining.Length != Saves.Count)
        {
            Saves = remaining;
            changed();
        }
    }

    /// <summary>
    /// Spells a path as <see cref="Path.GetFullPath(string)"/> does, because a picked file and a remembered path may spell
    /// the same file differently, for example with / and \ on Windows.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The full path, or <see langword="null"/> when the path isn't valid.</returns>
    internal static string? Normalize(string path)
    {
        try
        {
            return Path.GetFullPath(path);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }
}
