namespace FullDex.Desktop;

/// <summary>
/// Reports when a save file changes on disk, once its writes have settled.
/// </summary>
/// <remarks>
/// Emulators may write a save in several chunks, or write a temporary file and rename it over the save, so the watcher
/// waits until no change has arrived for the settle delay before it reports one change. It reports the change only
/// when the save's size or last write time differs from the last one it saw, because some platforms, such as macOS,
/// can raise events for writes made just before watching started. The callback runs on a thread-pool thread.
/// </remarks>
internal sealed class SaveFileWatcher : IDisposable
{
    private readonly FileSystemWatcher watcher;
    private readonly Timer settleTimer;
    private readonly TimeSpan settleDelay;
    private readonly string fileName;
    private readonly Action changed;
    private readonly Lock stampLock = new();
    private FileStamp? lastStamp;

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
        this.changed = changed;
        lastStamp = FileStamp.Read(fullPath);
        settleTimer = new Timer(_ => OnSettled(), null, Timeout.Infinite, Timeout.Infinite);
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

    private void OnSettled()
    {
        lock (stampLock)
        {
            var stamp = FileStamp.Read(Path);
            if (stamp == lastStamp)
            {
                return;
            }

            lastStamp = stamp;
        }

        changed();
    }

    /// <summary>
    /// The size and last write time of the save, used to tell a real change from a stale event.
    /// </summary>
    /// <param name="Length">The size of the file in bytes.</param>
    /// <param name="LastWriteTimeUtc">When the file was last written.</param>
    private readonly record struct FileStamp(long Length, DateTime LastWriteTimeUtc)
    {
        /// <summary>
        /// Reads the stamp of a file.
        /// </summary>
        /// <param name="path">The full path of the file.</param>
        /// <returns>The stamp, or <see langword="null"/> when the file doesn't exist or can't be read.</returns>
        public static FileStamp? Read(string path)
        {
            try
            {
                var info = new FileInfo(path);
                return info.Exists ? new FileStamp(info.Length, info.LastWriteTimeUtc) : null;
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
