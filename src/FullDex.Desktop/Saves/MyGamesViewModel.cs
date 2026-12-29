using CommunityToolkit.Mvvm.ComponentModel;

namespace FullDex.Desktop;

/// <summary>
/// Keeps the saves the player added to their games, in the order they were added.
/// </summary>
/// <remarks>
/// Paths are compared as the recent saves' are, so one file is added once. The list has no limit, so opening other saves
/// never pushes one out.
/// </remarks>
internal sealed class MyGamesViewModel : ObservableObject
{
    private readonly Action changed;
    private IReadOnlyList<RecentSaveViewModel> saves;

    /// <summary>
    /// Initializes a new instance of the <see cref="MyGamesViewModel"/> class.
    /// </summary>
    /// <param name="paths">The remembered paths, in the order they were added.</param>
    /// <param name="changed">Called after the list changes, so the paths can be saved.</param>
    public MyGamesViewModel(IEnumerable<string> paths, Action changed)
    {
        ArgumentNullException.ThrowIfNull(paths);
        this.changed = changed ?? throw new ArgumentNullException(nameof(changed));
        saves = paths
            .Select(RecentSavesViewModel.Normalize)
            .OfType<string>()
            .Distinct(RecentSavesViewModel.PathComparer)
            .Select(path => new RecentSaveViewModel(path))
            .ToArray();
    }

    /// <summary>
    /// Gets the added saves, in the order they were added.
    /// </summary>
    public IReadOnlyList<RecentSaveViewModel> Saves
    {
        get => saves;
        private set
        {
            if (SetProperty(ref saves, value))
            {
                OnPropertyChanged(nameof(Paths));
            }
        }
    }

    /// <summary>
    /// Gets the added paths, in the order they were added.
    /// </summary>
    public IReadOnlyList<string> Paths => Saves.Select(save => save.Path).ToArray();

    /// <summary>
    /// Determines whether a save is added.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <returns><see langword="true"/> when the save is added.</returns>
    public bool Contains(string path)
    {
        var normalized = RecentSavesViewModel.Normalize(path) ?? path;
        return Saves.Any(save => RecentSavesViewModel.PathComparer.Equals(save.Path, normalized));
    }

    /// <summary>
    /// Adds a save after the others, unless it's already added.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    public void Add(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (Contains(path))
        {
            return;
        }

        Saves = [.. Saves, new RecentSaveViewModel(RecentSavesViewModel.Normalize(path) ?? path)];
        changed();
    }

    /// <summary>
    /// Puts a removed save back in its place, unless it was added again.
    /// </summary>
    /// <param name="index">The place that <see cref="Remove"/> returned.</param>
    /// <param name="path">The save's local path.</param>
    public void Restore(int index, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (Contains(path))
        {
            return;
        }

        var restored = Saves.ToList();
        restored.Insert(Math.Clamp(index, 0, restored.Count), new RecentSaveViewModel(RecentSavesViewModel.Normalize(path) ?? path));
        Saves = restored;
        changed();
    }

    /// <summary>
    /// Removes a save.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <returns>The place the save had in the list, or -1 when it wasn't added.</returns>
    public int Remove(string path)
    {
        var normalized = RecentSavesViewModel.Normalize(path) ?? path;
        var remaining = Saves.ToList();
        var index = remaining.FindIndex(save => RecentSavesViewModel.PathComparer.Equals(save.Path, normalized));
        if (index >= 0)
        {
            remaining.RemoveAt(index);
            Saves = remaining;
            changed();
        }

        return index;
    }
}
