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
    /// Reopens what was shown last: All my games, or the save opened last, which also opens when no added save can be
    /// read. When nothing opens, lists the recent saves and the saves in the save folders of common emulators on the
    /// welcome screen instead.
    /// </summary>
    /// <param name="locator">The locator of saves in the save folders of common emulators.</param>
    /// <returns>A task that completes when the saves are shown or listed.</returns>
    public async Task ResumeAsync(ISaveFileLocator locator)
    {
        ArgumentNullException.ThrowIfNull(locator);

        var reopensMyGames = viewModel.ShowedAllMyGamesLast && viewModel.HasAllMyGames;
        if (reopensMyGames)
        {
            await OpenAllMyGamesAsync();
            if (viewModel.HasProgress)
            {
                return;
            }

            // No save is open yet, so the message can't say that the open one stays shown.
            viewModel.StatusMessage = UiText.MyGamesUnreadableOnLaunch;
        }

        if (viewModel.RecentSaves.LastPath is { } path)
        {
            await OpenPathAsync(path, forgetWhenMissing: false);
            if (reopensMyGames)
            {
                viewModel.StatusMessage = $"{UiText.MyGamesUnreadableOnLaunch} {viewModel.StatusMessage}";
            }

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
            viewModel.DescribeSaveProblem(path, UiText.SaveNotFoundNote);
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
        await DescribeRecentSavesAsync();
    }

    /// <summary>
    /// Opens the files the player picked or dropped together. One file opens as a single save. Several are added to the
    /// player's games and shown combined, without the files that can't be read, which the status line names.
    /// </summary>
    /// <remarks>
    /// When fewer than two of the files can be read, there's nothing to combine, so none is added: the one save opens, or
    /// the window says why the first file doesn't. A file without a local path can't be added, so it counts as unreadable.
    /// </remarks>
    /// <param name="files">The chosen files.</param>
    /// <returns>A task that completes when the saves are shown, or the window says why they aren't.</returns>
    public async Task OpenFilesAsync(IReadOnlyList<ChosenFile> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count == 0)
        {
            return;
        }

        if (files.Count == 1)
        {
            await OpenAsync(files[0].Name, files[0].Path, files[0].OpenRead);
            return;
        }

        var readable = new List<ChosenFile>();
        var unreadable = new List<ChosenFile>();
        foreach (var file in files)
        {
            var canRead = file.Path is { } path && await ReadSaveAsync(path, CancellationToken.None) is { Succeeded: true };
            (canRead ? readable : unreadable).Add(file);
        }

        if (readable.Count < 2)
        {
            var single = readable.Count == 1 ? readable[0] : files[0];
            await OpenAsync(single.Name, single.Path, single.OpenRead);
            if (readable.Count == 1)
            {
                viewModel.StatusMessage = $"{viewModel.StatusMessage} {DescribeLeftOut(unreadable.Select(file => file.Name))}";
            }

            return;
        }

        foreach (var file in readable)
        {
            viewModel.MyGames.Add(file.Path!);
        }

        // The next launch opens a recent save when it can't reopen All my games. Only one is remembered, so the others
        // don't push out the recent saves.
        viewModel.RecentSaves.Remember(readable[0].Path!);

        // A file that was added before is named with the added saves that can't be read.
        await ShowAllMyGamesAsync(unreadable
            .Where(file => file.Path is null || !viewModel.MyGames.Contains(file.Path))
            .Select(file => file.Name));
    }

    /// <summary>
    /// Opens All my games: reads every added save and shows them combined. A save that's missing or can't be read is
    /// left out and named in the status line, and stays added.
    /// </summary>
    /// <returns>A task that completes when the saves are shown.</returns>
    public Task OpenAllMyGamesAsync() => ShowAllMyGamesAsync([]);

    /// <summary>
    /// Adds the files the player picked to their games, and keeps showing the open save or All my games, which then
    /// includes them. The status line names the files that can't be read.
    /// </summary>
    /// <param name="files">The chosen files.</param>
    /// <returns>A task that completes when the games are added.</returns>
    public async Task AddToMyGamesAsync(IReadOnlyList<ChosenFile> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count == 0)
        {
            return;
        }

        var added = new List<string>();
        var leftOut = new List<string>();
        foreach (var file in files)
        {
            if (file.Path is not { } path || await ReadSaveAsync(path, CancellationToken.None) is not { Succeeded: true, Result: { } result })
            {
                leftOut.Add(file.Name);
                continue;
            }

            if (!viewModel.MyGames.Contains(path))
            {
                viewModel.DescribeSave(path, result);
                viewModel.MyGames.Add(path);
                added.Add(path);
            }
        }

        if (added.Count > 0)
        {
            await RefreshMyGamesAsync(removedPath: null);
        }

        var messages = new List<string>();
        if (added.Count > 0)
        {
            messages.Add(added.Count == 1
                ? string.Format(UiText.AddedToMyGamesFormat, viewModel.GetSaveTitle(added[0]))
                : string.Format(UiText.AddedSeveralToMyGamesFormat, added.Count));
        }
        else if (leftOut.Count < files.Count)
        {
            messages.Add(UiText.AlreadyInMyGames);
        }

        if (leftOut.Count > 0)
        {
            messages.Add(DescribeLeftOut(leftOut));
        }

        viewModel.StatusMessage = string.Join(' ', messages);
    }

    /// <summary>
    /// Removes a save from the player's games, whether or not its file can still be read, and offers to undo it. All my
    /// games stays shown while two or more games are left. Otherwise the last one opens on its own.
    /// </summary>
    /// <param name="path">The save's local path.</param>
    /// <returns>A task that completes when the save is removed.</returns>
    public async Task RemoveFromMyGamesAsync(string path)
    {
        var index = viewModel.MyGames.Remove(path);
        if (index < 0)
        {
            return;
        }

        var wasCombined = viewModel.ShowsAllMyGames;
        await RefreshMyGamesAsync(path);
        viewModel.ShowRemovedGame(new RemovedGame(path, index, wasCombined));
    }

    /// <summary>
    /// Puts the save removed last back in the player's games, and shows All my games again when it was shown.
    /// </summary>
    /// <returns>A task that completes when the save is back.</returns>
    public async Task UndoRemoveFromMyGamesAsync()
    {
        if (viewModel.RemovedGame is not { } removed)
        {
            return;
        }

        // An empty status ends the offer, so a second press does nothing.
        viewModel.StatusMessage = string.Empty;
        viewModel.MyGames.Restore(removed.Index, removed.Path);
        if (removed.WasCombined && !viewModel.ShowsAllMyGames)
        {
            await ShowAllMyGamesAsync([]);
        }
        else
        {
            await RefreshMyGamesAsync(removedPath: null);
        }

        viewModel.StatusMessage = string.Format(UiText.RestoredToMyGamesFormat, viewModel.GetSaveTitle(removed.Path));
    }

    // Updates what is shown after the added saves change. With fewer than two, there's nothing to combine, so All my games
    // gives way to the last game, or to the removed one when no other can be read.
    private async Task RefreshMyGamesAsync(string? removedPath)
    {
        if (!viewModel.ShowsAllMyGames)
        {
            await ShowMyOtherGamesAsync(viewModel.SavePath);
            return;
        }

        var (saves, _) = await ReadMyGamesAsync();
        // A save may have opened while the added ones were read.
        if (!viewModel.ShowsAllMyGames)
        {
            return;
        }

        if (viewModel.HasAllMyGames && viewModel.UpdateAllMyGames(saves))
        {
            StartWatching(saves.Select(save => save.Path));
        }
        else if ((saves.Count > 0 ? saves[0].Path : removedPath) is { } single)
        {
            await OpenPathAsync(single, forgetWhenMissing: false);
        }
    }

    // Reads every added save, and names the ones that are missing or can't be read.
    private async Task<(List<(string Path, SaveFileReadResult Result)> Saves, List<string> LeftOut)> ReadMyGamesAsync()
    {
        var saves = new List<(string Path, SaveFileReadResult Result)>();
        var leftOut = new List<string>();
        foreach (var path in viewModel.MyGames.Paths)
        {
            if (await ReadAndDescribeAsync(path) is { } result)
            {
                saves.Add((path, result));
            }
            else
            {
                leftOut.Add(Path.GetFileName(path));
            }
        }

        return (saves, leftOut);
    }

    // The menu names the recent saves by their game and trainer, so the ones not read yet are read once.
    private async Task DescribeRecentSavesAsync()
    {
        foreach (var path in viewModel.OtherRecentSaves.Select(save => save.Path).Where(path => !viewModel.IsSaveDescribed(path)).ToArray())
        {
            await ReadAndDescribeAsync(path);
        }
    }

    private async Task<SaveFileReadResult?> ReadAndDescribeAsync(string path)
    {
        if (await ReadSaveAsync(path, CancellationToken.None) is { Succeeded: true, Result: { } result })
        {
            viewModel.DescribeSave(path, result);
            return result;
        }

        viewModel.DescribeSaveProblem(path, File.Exists(path) ? UiText.SaveUnreadableNote : UiText.SaveNotFoundNote);
        return null;
    }

    private static string DescribeLeftOut(IEnumerable<string> names) =>
        string.Format(UiText.MyGamesLeftOutFormat, string.Join(UiText.ListSeparator, names));

    // Shows the added saves combined. The status line names the given files too, which were chosen but not added.
    private async Task ShowAllMyGamesAsync(IEnumerable<string> notAdded)
    {
        var (saves, unreadable) = await ReadMyGamesAsync();
        List<string> leftOut = [.. notAdded, .. unreadable];
        if (!viewModel.ShowAllMyGames(saves))
        {
            viewModel.StatusMessage = UiText.MyGamesUnreadable;
            return;
        }

        StartWatching(saves.Select(save => save.Path));
        var shown = string.Format(UiText.ShowingAllMyGamesFormat, saves.Count);
        viewModel.StatusMessage = leftOut.Count > 0
            ? $"{shown} {DescribeLeftOut(leftOut)}"
            : shown;
        await DescribeRecentSavesAsync();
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
        var saves = new List<(string Path, SaveFileReadResult Result)>();
        foreach (var added in paths)
        {
            if (await ReadAndDescribeAsync(added) is { } result)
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
