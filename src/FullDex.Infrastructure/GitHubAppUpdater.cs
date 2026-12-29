using System.Text.Json;
using FullDex.Application;
using Velopack;
using Velopack.Locators;
using Velopack.Sources;

namespace FullDex.Infrastructure;

/// <summary>
/// Finds updates in the releases of FullDex's GitHub repository, and installs them with Velopack.
/// </summary>
/// <remarks>
/// Only a copy packaged by Velopack can replace itself: the Windows installer and portable packages, and the Linux
/// AppImage. Any other copy, such as the macOS package, only learns that a newer version exists.
/// </remarks>
public sealed class GitHubAppUpdater : IAppUpdater
{
    private const string DevelopmentVersion = "0.0.0-dev";

    private readonly HttpClient httpClient;
    private readonly Uri repository;
    private readonly UpdateManager? updateManager;
    private UpdateInfo? foundUpdate;

    /// <summary>
    /// Initializes a new instance of the <see cref="GitHubAppUpdater"/> class.
    /// </summary>
    /// <param name="httpClient">The client used to call the GitHub API. Set its timeout and user agent before passing it.</param>
    /// <param name="repository">The address of the GitHub repository.</param>
    /// <param name="currentVersion">The running version. Build metadata after a plus sign is ignored.</param>
    public GitHubAppUpdater(HttpClient httpClient, Uri repository, string currentVersion)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentException.ThrowIfNullOrWhiteSpace(currentVersion);
        this.httpClient = httpClient;
        this.repository = repository;
        CurrentVersion = currentVersion.Split('+')[0];

        // Velopack sets its locator when Program starts it, so there is none in the tests and tools.
        if (VelopackLocator.IsCurrentSet)
        {
            var manager = new UpdateManager(new GithubSource(repository.AbsoluteUri, accessToken: null, prerelease: false));
            updateManager = manager.IsInstalled ? manager : null;
        }
    }

    /// <inheritdoc />
    public string CurrentVersion { get; }

    /// <inheritdoc />
    public bool IsDevelopmentBuild => CurrentVersion == DevelopmentVersion;

    /// <inheritdoc />
    public Uri? CurrentReleasePage => IsDevelopmentBuild ? null : GetReleasePage(CurrentVersion);

    /// <inheritdoc />
    public async Task<AppUpdate?> FindUpdateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (updateManager is null)
            {
                return await FindLatestReleaseAsync(cancellationToken).ConfigureAwait(false);
            }

            foundUpdate = await updateManager.CheckForUpdatesAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
            return foundUpdate is null
                ? null
                : CreateUpdate(foundUpdate.TargetFullRelease.Version.ToString(), canInstall: true);
        }
        catch (Exception exception) when (IsFailure(exception, cancellationToken))
        {
            throw new AppUpdateException("The latest version could not be read from GitHub.", exception);
        }
    }

    /// <inheritdoc />
    public async Task InstallAndRestartAsync(AppUpdate update, IProgress<int> progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        ArgumentNullException.ThrowIfNull(progress);
        if (updateManager is null || foundUpdate is null || foundUpdate.TargetFullRelease.Version.ToString() != update.Version)
        {
            throw new AppUpdateException("This copy of FullDex can't install the update.");
        }

        try
        {
            await updateManager.DownloadUpdatesAsync(foundUpdate, progress.Report, cancellationToken).ConfigureAwait(false);
            updateManager.ApplyUpdatesAndRestart(foundUpdate.TargetFullRelease);
        }
        catch (Exception exception) when (IsFailure(exception, cancellationToken))
        {
            throw new AppUpdateException("The update could not be installed.", exception);
        }
    }

    // Velopack documents no common base type for its failures, so everything except the caller's own cancellation counts.
    private static bool IsFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested;

    private async Task<AppUpdate?> FindLatestReleaseAsync(CancellationToken cancellationToken)
    {
        // GitHub leaves drafts and prereleases out of the latest release.
        var address = new Uri($"https://api.github.com/repos{repository.AbsolutePath.TrimEnd('/')}/releases/latest");
        using var release = JsonDocument.Parse(await httpClient.GetStringAsync(address, cancellationToken).ConfigureAwait(false));
        var latest = SemanticVersion.Parse(release.RootElement.GetProperty("tag_name").GetString()!.TrimStart('v'));
        return latest > SemanticVersion.Parse(CurrentVersion)
            ? CreateUpdate(latest.ToString(), canInstall: false)
            : null;
    }

    private AppUpdate CreateUpdate(string version, bool canInstall) =>
        new(version, GetReleasePage(version), canInstall);

    private Uri GetReleasePage(string version) => new($"{repository.AbsoluteUri.TrimEnd('/')}/releases/tag/v{version}");
}
