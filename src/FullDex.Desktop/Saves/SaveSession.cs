using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Opens saves and shows them in the main view model, and reads them again when they change on disk.
/// </summary>
/// <remarks>
/// The session doesn't depend on the window: the window only lets the player choose a file. Call it from the UI thread.
/// </remarks>
internal sealed class SaveSession : IDisposable
{
    private const int ReloadAttempts = 4;

    private readonly MainWindowViewModel viewModel;
    private readonly SaveFileReader saveFileReader;
    private readonly Action<Action> post;
    private readonly TimeSpan settleDelay;
    private readonly TimeSpan retryDelay;
    private readonly List<WatchedSave> watchedSaves = [];
    private CancellationTokenSource? reloadCancellation;

    /// <summary>
    /// Initializes a new instance of the <see cref="SaveSession"/> class.
    /// </summary>
    /// <param name="viewModel">The view model that shows the saves.</param>
    /// <param name="saveFileReader">The service used to read save files.</param>
    /// <param name="post">Runs an action on the UI thread, because a changed save is reported on another thread.</param>
    /// <param name="settleDelay">How long a changed save must stay unchanged before it's read again, or <see langword="null"/> for half a second.</param>
    /// <param name="retryDelay">The wait before a changed save that couldn't be read is read again, or <see langword="null"/> for one second.</param>
    public SaveSession(
        MainWindowViewModel viewModel,
        SaveFileReader saveFileReader,
        Action<Action> post,
        TimeSpan? settleDelay = null,
        TimeSpan? retryDelay = null)
    {
        this.viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        this.saveFileReader = saveFileReader ?? throw new ArgumentNullException(nameof(saveFileReader));
        this.post = post ?? throw new ArgumentNullException(nameof(post));
        this.settleDelay = settleDelay ?? TimeSpan.FromMilliseconds(500);
        this.retryDelay = retryDelay ?? TimeSpan.FromSeconds(1);
    }

    /// <summary>
    /// Stops watching the shown saves.
    /// </summary>
    public void Dispose() => StopWatching();

    /// <summary>
    /// Reopens the save opened last, if any. When none opens, lists the recent saves and the saves in the save folders
    /// of common emulators on the welcome screen instead.
    /// </summary>
    /// <param name="locator">The locator of saves in the save folders of common emulators.</param>
    /// <returns>A task that completes when the save is shown or the saves are listed.</returns>
    public async Task ResumeAsync(ISaveFileLocator locator)
    {
        ArgumentNullException.ThrowIfNull(locator);

        if (viewModel.RecentSaves.LastPath is { } path)
        {
            await OpenPathAsync(path, forgetWhenMissing: false);
            if (viewModel.HasProgress)
            {
                return;
            }
        }

        try
        {
            await viewModel.FoundSaves.FindAsync(
                viewModel.RecentSaves.Paths,
                locator,
                async (candidate, token) => await ReadSaveAsync(candidate, token) is { Succeeded: true } outcome
                    ? outcome.Result
                    : null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            // Finding saves is a convenience, so a failure only leaves the list empty.
        }
    }

    /// <summary>
    /// Opens a save by its local path, such as a recent or an added save.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <param name="forgetWhenMissing">Whether a missing save is removed from the recent saves.</param>
    /// <returns>A task that completes when the save is shown, or the status line says why it isn't.</returns>
    public async Task OpenPathAsync(string path, bool forgetWhenMissing)
    {
        var name = Path.GetFileName(path);
        if (File.Exists(path))
        {
            await OpenAsync(name, path, () => Task.FromResult<Stream>(File.OpenRead(path)));
        }
        else if (forgetWhenMissing)
        {
            viewModel.RecentSaves.Forget(path);
            viewModel.StatusMessage = string.Format(UiText.RecentSaveRemovedFormat, name);
        }
        else
        {
            viewModel.StatusMessage = string.Format(UiText.SaveFileNotFoundFormat, name);
        }
    }

    /// <summary>
    /// Opens a save the player chose, shows it, and watches it for changes. A file that can't be read leaves the shown
    /// save as it is.
    /// </summary>
    /// <param name="name">The file name to show.</param>
    /// <param name="path">The save's local path, or <see langword="null"/> when the platform gave none, so it can't be reopened or watched.</param>
    /// <param name="openRead">Opens the file for reading.</param>
    /// <returns>A task that completes when the save is shown, or the window says why it isn't.</returns>
    public async Task OpenAsync(string name, string? path, Func<Task<Stream>> openRead)
    {
        ArgumentNullException.ThrowIfNull(openRead);

        viewModel.StatusMessage = string.Format(UiText.ReadingFileFormat, name);
        bool shown;
        try
        {
            await using var saveFile = await openRead();
            shown = Show(await saveFileReader.ReadAsync(saveFile), name);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (exception is FileNotFoundException or DirectoryNotFoundException)
            {
                viewModel.StatusMessage = string.Format(UiText.SaveFileNotFoundFormat, name);
            }
            else
            {
                viewModel.ShowDiagnostic(
                    exception is UnauthorizedAccessException ? SaveFileDiagnosticKind.AccessDenied : SaveFileDiagnosticKind.ReadFailure,
                    name);
            }

            return;
        }

        if (!shown)
        {
            return;
        }

        viewModel.SetSavePath(path);
        StartWatching(path is null ? [] : [path]);
        if (path is not null)
        {
            viewModel.RecentSaves.Remember(path);
        }

        await ShowMyOtherGamesAsync(path);
    }

    /// <summary>
    /// Opens All my games: reads every added save and shows them combined. A save that's missing or can't be read is
    /// left out and named in the status line, and stays added.
    /// </summary>
    /// <returns>A task that completes when the saves are shown.</returns>
    public async Task OpenAllMyGamesAsync()
    {
        var saves = new List<(string Path, SaveFileReadResult Result)>();
        var leftOut = new List<string>();
        foreach (var path in viewModel.MyGames.Paths)
        {
            if (await ReadSaveAsync(path, CancellationToken.None) is { Succeeded: true, Result: { } result })
            {
                saves.Add((path, result));
            }
            else
            {
                leftOut.Add(Path.GetFileName(path));
            }
        }

        if (!viewModel.ShowAllMyGames(saves))
        {
            viewModel.StatusMessage = UiText.MyGamesUnreadable;
            return;
        }

        StartWatching(saves.Select(save => save.Path));
        var shown = string.Format(UiText.ShowingAllMyGamesFormat, saves.Count);
        viewModel.StatusMessage = leftOut.Count > 0
            ? $"{shown} {string.Format(UiText.MyGamesLeftOutFormat, string.Join(UiText.ListSeparator, leftOut))}"
            : shown;
    }

    private bool Show(SaveFileReadOutcome outcome, string name)
    {
        if (outcome.Result is not { } result)
        {
            viewModel.ShowDiagnostic(outcome.DiagnosticKind ?? SaveFileDiagnosticKind.ReadFailure, name);
            return false;
        }

        viewModel.ShowProgress(result);
        var loaded = string.Format(UiText.LoadedSaveFormat, PlatformDisplayNames.Get(result.Kind));
        viewModel.StatusMessage = viewModel.ChangeSinceLastSession is { Length: > 0 } change
            ? $"{loaded} {change}"
            : loaded;
        return true;
    }

    // Reads the other added saves, so the Planner can say which of them can get the species the open save can't. A save
    // that can't be read is left out quietly, because the open save is what's shown.
    private async Task ShowMyOtherGamesAsync(string? openPath)
    {
        var comparer = RecentSavesViewModel.PathComparer;
        var paths = viewModel.MyGames.Paths.Where(added => openPath is null || !comparer.Equals(added, openPath)).ToArray();
        if (paths.Length == 0)
        {
            return;
        }

        var saves = new List<(string Path, SaveFileReadResult Result)>();
        foreach (var added in paths)
        {
            if (await ReadSaveAsync(added, CancellationToken.None) is { Succeeded: true, Result: { } result })
            {
                saves.Add((added, result));
            }
        }

        // Another save or All my games may have opened while the saves were read.
        if (!viewModel.ShowsAllMyGames && comparer.Equals(viewModel.SavePath ?? string.Empty, openPath ?? string.Empty))
        {
            viewModel.ShowMyOtherGames(saves);
        }
    }

    // Watches the shown saves: the open save, or every save of All my games.
    private void StartWatching(IEnumerable<string> paths)
    {
        StopWatching();
        reloadCancellation = new CancellationTokenSource();
        foreach (var path in paths)
        {
            try
            {
                WatchedSave? watched = null;
                var watcher = new SaveFileWatcher(
                    path,
                    settleDelay,
                    () => post(() =>
                    {
                        if (watched is not null)
                        {
                            BackgroundTask.Observe(ReloadWatchedSaveAsync(watched));
                        }
                    }));
                watched = new WatchedSave(watcher);
                watchedSaves.Add(watched);
            }
            catch (Exception exception) when (exception is IOException
                or ArgumentException
                or UnauthorizedAccessException
                or PlatformNotSupportedException)
            {
                // Reloading is a convenience, so a folder that can't be watched only leaves it off for that save.
            }
        }

        viewModel.IsWatchingSave = watchedSaves.Count > 0;
    }

    private void StopWatching()
    {
        foreach (var watched in watchedSaves)
        {
            watched.Watcher.Dispose();
        }

        watchedSaves.Clear();
        viewModel.IsWatchingSave = false;
        reloadCancellation?.Cancel();
        reloadCancellation?.Dispose();
        reloadCancellation = null;
    }

    private async Task ReloadWatchedSaveAsync(WatchedSave watched)
    {
        if (watched.IsReloading)
        {
            watched.IsReloadPending = true;
            return;
        }

        watched.IsReloading = true;
        try
        {
            do
            {
                watched.IsReloadPending = false;
                if (!watchedSaves.Contains(watched) || reloadCancellation is not { } cancellation)
                {
                    return;
                }

                var path = watched.Watcher.Path;
                var reloader = new SaveFileReloader(token => ReadSaveAsync(path, token), ReloadAttempts, retryDelay);
                SaveFileReadResult? result;
                try
                {
                    result = await reloader.ReloadAsync(cancellation.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                if (!watchedSaves.Contains(watched))
                {
                    return;
                }

                var name = Path.GetFileName(path);
                if (result is null)
                {
                    viewModel.StatusMessage = string.Format(UiText.SaveReloadFailedFormat, name);
                    continue;
                }

                if (viewModel.ShowsAllMyGames)
                {
                    viewModel.ReloadMyGamesSave(path, result);
                    viewModel.StatusMessage = string.Format(UiText.SaveReloadedFormat, name);
                    continue;
                }

                var newlyCaught = viewModel.ReloadProgress(result);
                viewModel.StatusMessage = newlyCaught > 0
                    ? string.Format(UiText.SaveReloadedWithCatchesFormat, name, newlyCaught)
                    : string.Format(UiText.SaveReloadedFormat, name);
            }
            while (watched.IsReloadPending);
        }
        finally
        {
            watched.IsReloading = false;
        }
    }

    private async Task<SaveFileReadOutcome?> ReadSaveAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            // Share writes and deletes so the emulator can keep saving while FullDex reads.
            await using var saveFile = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return await saveFileReader.ReadAsync(saveFile, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // A watched save, with whether a reload is running and whether another change arrived meanwhile.
    private sealed class WatchedSave(SaveFileWatcher watcher)
    {
        /// <summary>
        /// Gets the watcher of the save's file.
        /// </summary>
        public SaveFileWatcher Watcher { get; } = watcher;

        /// <summary>
        /// Gets or sets a value indicating whether the save is being read again.
        /// </summary>
        public bool IsReloading { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the file changed again while it was being read.
        /// </summary>
        public bool IsReloadPending { get; set; }
    }
}
