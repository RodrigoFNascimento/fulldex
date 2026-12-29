namespace FullDex.Application;

/// <summary>
/// Describes a published version of FullDex that is newer than the running one.
/// </summary>
/// <param name="Version">The version number, without a leading "v".</param>
/// <param name="ReleasePage">The page that describes the version and offers its downloads.</param>
/// <param name="CanInstall">
/// A value indicating whether <see cref="IAppUpdater"/> can install the version itself. When it can't, the player
/// downloads it from <paramref name="ReleasePage"/>.
/// </param>
public sealed record AppUpdate(string Version, Uri ReleasePage, bool CanInstall);

/// <summary>
/// Finds and installs newer versions of FullDex.
/// </summary>
public interface IAppUpdater
{
    /// <summary>
    /// Gets the version that is running.
    /// </summary>
    string CurrentVersion { get; }

    /// <summary>
    /// Gets a value indicating whether the running version was built from source instead of released, so that there's no
    /// point in offering it updates unasked.
    /// </summary>
    bool IsDevelopmentBuild { get; }

    /// <summary>
    /// Gets the page that describes the running version, or <see langword="null"/> for a development build, which has none.
    /// </summary>
    Uri? CurrentReleasePage { get; }

    /// <summary>
    /// Finds the newest version that is newer than the running one, leaving out prereleases.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the check.</param>
    /// <returns>The newer version, or <see langword="null"/> when the running version is the newest.</returns>
    /// <exception cref="AppUpdateException">Thrown when the check fails, for example without a network connection.</exception>
    Task<AppUpdate?> FindUpdateAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads an update, closes FullDex, installs the update, and opens the new version.
    /// </summary>
    /// <param name="update">An update from <see cref="FindUpdateAsync"/> that can be installed.</param>
    /// <param name="progress">Receives the percentage downloaded, from 0 to 100.</param>
    /// <param name="cancellationToken">The token used to cancel the download.</param>
    /// <returns>A task that only completes when the update fails, because FullDex closes when it succeeds.</returns>
    /// <exception cref="AppUpdateException">Thrown when the update can't be downloaded or installed.</exception>
    Task InstallAndRestartAsync(AppUpdate update, IProgress<int> progress, CancellationToken cancellationToken = default);
}

/// <summary>
/// The exception thrown when FullDex can't find or install an update.
/// </summary>
public sealed class AppUpdateException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppUpdateException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The cause, or <see langword="null"/> for none.</param>
    public AppUpdateException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
