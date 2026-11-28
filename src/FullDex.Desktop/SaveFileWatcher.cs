namespace FullDex.Desktop;

/// <summary>
/// Reports when a save file changes on disk, once its writes have settled.
/// </summary>
/// <remarks>
/// Emulators may write a save in several chunks, or write a temporary file and rename it over the save, so the watcher
/// waits until no change has arrived for the settle delay before it reports one change. The callback runs on a
/// thread-pool thread.
/// </remarks>
internal sealed class SaveFileWatcher : IDisposable
{
    private readonly FileSystemWatcher watcher;
    private readonly Timer settleTimer;
    private readonly TimeSpan settleDelay;
    private readonly string fileName;

    /// <summary>
    /// Initializes a new instance of the <see cref="SaveFileWatcher"/> class and starts watching.
    /// </summary>
    /// <param name="path">The local path of the save file.</param>
    /// <param name="settleDelay">How long the file must stay unchanged before the change is reported.</param>
    /// <param name="changed">Called once the file has changed and its writes have settled.</param>
    public SaveFileWatcher(string path, TimeSpan settleDelay, Action changed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(changed);

        var fullPath = System.IO.Path.GetFullPath(path);
        Path = fullPath;
        fileName = System.IO.Path.GetFileName(fullPath);
        this.settleDelay = settleDelay;
        settleTimer = new Timer(_ => changed(), null, Timeout.Infinite, Timeout.Infinite);
        watcher = new FileSystemWatcher(System.IO.Path.GetDirectoryName(fullPath)!, fileName)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.CreationTime
        };
        watcher.Changed += OnChanged;
        watcher.Created += OnChanged;
        watcher.Renamed += OnRenamed;
        watcher.EnableRaisingEvents = true;
    }

    /// <summary>
    /// Gets the full path of the watched save file.
    /// </summary>
    public string Path { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        watcher.Dispose();
        settleTimer.Dispose();
    }

    private void OnChanged(object sender, FileSystemEventArgs e) => Restart();

    private void OnRenamed(object sender, RenamedEventArgs e)
    {
        // A temporary file renamed over the save arrives as a rename whose new name is the save's.
        if (string.Equals(e.Name, fileName, StringComparison.OrdinalIgnoreCase))
        {
            Restart();
        }
    }

    private void Restart()
    {
        try
        {
            settleTimer.Change(settleDelay, Timeout.InfiniteTimeSpan);
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
