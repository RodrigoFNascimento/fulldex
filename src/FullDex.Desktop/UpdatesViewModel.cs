using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Checks for newer versions of FullDex, and offers one in the settings menu and in a note below the top bar.
/// </summary>
internal sealed class UpdatesViewModel : ObservableObject
{
    private readonly IAppUpdater? updater;
    private readonly Action preferencesChanged;
    private bool checkOnStartup;
    private string? skippedVersion;
    private AppUpdate? update;
    private bool isBusy;
    private bool isDownloading;
    private string statusText;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdatesViewModel"/> class.
    /// </summary>
    /// <param name="updater">The service that finds and installs updates, or <see langword="null"/> to never find one.</param>
    /// <param name="preferences">The remembered preferences.</param>
    /// <param name="preferencesChanged">Called after a preference changes, so it can be saved.</param>
    public UpdatesViewModel(IAppUpdater? updater, UserPreferences preferences, Action preferencesChanged)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        this.updater = updater;
        this.preferencesChanged = preferencesChanged ?? throw new ArgumentNullException(nameof(preferencesChanged));
        checkOnStartup = preferences.CheckForUpdatesOnStartup;
        skippedVersion = preferences.SkippedVersion;
        statusText = updater is null ? string.Empty : Format(UiText.CurrentVersionFormat, updater.CurrentVersion);
    }

    /// <summary>
    /// Gets or sets a value indicating whether FullDex checks for updates each time it starts.
    /// </summary>
    public bool CheckOnStartup
    {
        get => checkOnStartup;
        set
        {
            if (SetProperty(ref checkOnStartup, value))
            {
                preferencesChanged();
            }
        }
    }

    /// <summary>
    /// Gets the version the player chose not to be told about, or <see langword="null"/> for none.
    /// </summary>
    public string? SkippedVersion
    {
        get => skippedVersion;
        private set
        {
            if (SetProperty(ref skippedVersion, value))
            {
                OnPropertyChanged(nameof(ShowsNote));
                preferencesChanged();
            }
        }
    }

    /// <summary>
    /// Gets the newer version found by the last check, or <see langword="null"/> for none.
    /// </summary>
    public AppUpdate? Update
    {
        get => update;
        private set
        {
            if (SetProperty(ref update, value))
            {
                OnPropertyChanged(nameof(ShowsNote));
                OnPropertyChanged(nameof(ActionText));
                OnPropertyChanged(nameof(ReleaseNotesPage));
                OnPropertyChanged(nameof(ReleaseNotesHint));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether a check or an update is running, which disables the actions.
    /// </summary>
    public bool IsBusy
    {
        get => isBusy;
        private set => SetProperty(ref isBusy, value);
    }

    /// <summary>
    /// Gets a value indicating whether <see cref="StatusText"/> counts a download, which screen readers don't announce
    /// step by step.
    /// </summary>
    public bool IsDownloading
    {
        get => isDownloading;
        private set => SetProperty(ref isDownloading, value);
    }

    /// <summary>
    /// Gets the running version, or the result of the last check or update.
    /// </summary>
    public string StatusText
    {
        get => statusText;
        private set => SetProperty(ref statusText, value);
    }

    /// <summary>
    /// Gets a value indicating whether the note that offers the newer version shows.
    /// </summary>
    public bool ShowsNote => Update is not null && Update.Version != SkippedVersion;

    /// <summary>
    /// Gets the name of the action that fits the last result: check, install, or open the download page.
    /// </summary>
    public string ActionText => Update switch
    {
        null => UiText.CheckForUpdates,
        { CanInstall: true } => UiText.UpdateAndRestart,
        _ => UiText.OpenDownloadPage
    };

    /// <summary>
    /// Gets the page that says what's new in the newer version, or in the running one when there's no newer version. It's
    /// <see langword="null"/> when there's no such page, or when <see cref="ActionText"/> already opens it.
    /// </summary>
    public Uri? ReleaseNotesPage => Update switch
    {
        null => updater?.CurrentReleasePage,
        { CanInstall: true } => Update.ReleasePage,
        _ => null
    };

    /// <summary>
    /// Gets the text that names the version <see cref="ReleaseNotesPage"/> describes.
    /// </summary>
    public string ReleaseNotesHint =>
        Format(UiText.WhatsNewHintFormat, Update?.Version ?? updater?.CurrentVersion ?? string.Empty);

    /// <summary>
    /// Checks for updates as FullDex starts, unless the player turned that off or this is a development build. A failed
    /// check says nothing, because the player didn't ask for it.
    /// </summary>
    /// <returns>A task that represents the check.</returns>
    public Task CheckAtStartupAsync() =>
        CheckOnStartup && updater is { IsDevelopmentBuild: false }
            ? CheckAsync(reportsFailure: false)
            : Task.CompletedTask;

    /// <summary>
    /// Checks for updates because the player asked, and says how it went.
    /// </summary>
    /// <returns>A task that represents the check.</returns>
    public Task CheckAsync() => CheckAsync(reportsFailure: true);

    /// <summary>
    /// Downloads and installs the newer version, and restarts FullDex. When that fails, the version stays on offer.
    /// </summary>
    /// <returns>A task that completes only when the update fails.</returns>
    public async Task InstallAsync()
    {
        if (IsBusy || updater is null || Update is not { CanInstall: true } found)
        {
            return;
        }

        IsBusy = true;
        StatusText = Format(UiText.DownloadingUpdateFormat, found.Version, 0);
        try
        {
            var progress = new Progress<int>(percent =>
            {
                // Progress is posted, so the last report can arrive after the update failed.
                if (IsBusy)
                {
                    IsDownloading = true;
                    StatusText = Format(UiText.DownloadingUpdateFormat, found.Version, percent);
                }
            });
            await updater.InstallAndRestartAsync(found, progress);
        }
        catch (AppUpdateException)
        {
            IsBusy = false;
            IsDownloading = false;
            StatusText = Format(UiText.UpdateFailedFormat, found.Version);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Hides the note about the newer version until an even newer one is released.
    /// </summary>
    public void Skip() => SkippedVersion = Update?.Version ?? SkippedVersion;

    private static string Format(string format, params object[] values) =>
        string.Format(CultureInfo.CurrentCulture, format, values);

    private async Task CheckAsync(bool reportsFailure)
    {
        if (IsBusy || updater is null)
        {
            return;
        }

        IsBusy = true;
        StatusText = UiText.CheckingForUpdates;
        try
        {
            Update = await updater.FindUpdateAsync();
            StatusText = Update is null
                ? Format(UiText.UpToDateFormat, updater.CurrentVersion)
                : Format(UiText.UpdateAvailableFormat, Update.Version);
        }
        catch (AppUpdateException)
        {
            StatusText = reportsFailure
                ? UiText.UpdateCheckFailed
                : Format(UiText.CurrentVersionFormat, updater.CurrentVersion);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
